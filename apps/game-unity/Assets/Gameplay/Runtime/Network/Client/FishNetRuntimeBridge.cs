using System;
using System.Linq;
using System.Collections.Generic;
using FishNet.Managing;
using FishNet.Transporting;
using HuyenLo.Probes.Online;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge : MonoBehaviour, IOnlineRuntimeBridge
    {
        NetworkManager network;
        OnlineTicketResponse pending;
        OnlineZone zone;
        Camera view;
        ArenaAudioPresenter cues;
        ArenaFeedbackFxPresenter effectTemplate, effects;
        InteractablePresenter.QuestArt questArt;
        UI.ArenaHudView hudTemplate, sharedHud;
        int epoch;
        uint lastTick;
        float nextExit;
        readonly Dictionary<uint, NetworkPlayerAvatar> peers = new();
        OwnerPrediction prediction;
        InputAction move, jump, descend;
        OnlinePlayerHud hud;
        SimulationMode2D previousMode;
        string guardedExit;
        bool entered;
        // Presentation and opt-in requests belong to the current login. Reuse
        // across admissions and reconnect, never across different accounts.
        OnlinePreferences preferences;
        float previousVolume;
        public bool IsConnected => entered && network != null && network.IsClientStarted;
        public bool IsDedicatedServer => OnlineConfig.IsDedicatedServerBuild;
        public bool IsConnectionActive => network != null &&
            network.TransportManager.Transport.GetConnectionState(false) != LocalConnectionState.Stopped;

        void Awake() => OnlineRuntimeRegistry.RegisterBridge(this);
        void OnDestroy()
        {
            if (entered)
            {
                AudioListener.volume = previousVolume;
                Physics2D.simulationMode = previousMode;
            }
            questArt?.Dispose();
            OnlineRuntimeRegistry.UnregisterBridge(this);
        }

        public bool TryStartConnection(OnlineTicketResponse ticket, OnlineCharacterSummary character, out string error)
        {
            error = "Không thể bắt đầu kết nối. Vui lòng thử lại.";
            if (ticket == null || character == null || !ticket.IsValidFor(character.characterId, DateTimeOffset.UtcNow, out _) ||
                IsConnectionActive || IsDedicatedServer) return false;
            if (!network)
            {
                network = NetworkBootstrap.Create(false);
                network.ClientManager.OnClientConnectionState += State;
                RegisterRecovery();
                RegisterCombat();
                RegisterEconomy();
                network.ClientManager.RegisterBroadcast<MapLine>((s, _) => { if (s.epoch == epoch) economy?.ChatLine(s); });
                network.ClientManager.RegisterBroadcast<DuelView>((s, _) =>
                {
                    if (!zone || s.epoch != epoch) return;
                    reconnectBlocked = zone.id == ArenaMockZoneManager.LuanVoDaiZoneId || s.phase >= DuelPhase.Holding;
                    economy?.DuelState(s);
                });
                network.ClientManager.RegisterBroadcast<WorldAdmission>(Admit);
                network.ClientManager.RegisterBroadcast<AuthoritativeMotorState>(Snapshot);
                network.ClientManager.RegisterBroadcast<PlayerPresence>(Presence);
                network.ClientManager.RegisterBroadcast<NetworkPlayerSnapshot>(PeerSnapshot);
                network.ClientManager.RegisterBroadcast<InspectResult>(Inspected);
            }
            host = ticket.gameServerHost;
            port = (ushort)ticket.gameServerPort;
            pending = ticket;
            ConnectionLabel("Đang kết nối…");
            if (!network.ClientManager.StartConnection(ticket.gameServerHost, (ushort)ticket.gameServerPort))
            {
                pending = null;
                HideConnection();
                return false;
            }
            error = null;
            return true;
        }

        void State(ClientConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started)
            {
                if (recovering) network.ClientManager.Broadcast(resume);
                else if (pending != null)
                {
                    network.ClientManager.Broadcast(new TicketProof { ticketId = pending.ticketId, characterId = pending.characterId });
                    pending = null;
                }
                return;
            }
            if (args.ConnectionState != LocalConnectionState.Stopped) return;
            pending = null;
            if (entered && !leaving && !reconnectBlocked && !string.IsNullOrEmpty(resume.token))
            {
                BeginRecovery("transport");
                DropView();
                retryAt = Time.realtimeSinceStartup + .35f;
            }
            else ReturnToMenu();
        }

        void Admit(WorldAdmission message, Channel channel)
        {
            var scene = SceneManager.GetSceneByName(message.map);
            if (!scene.isLoaded || message.epoch <= epoch) { Disconnect(); return; }
            if (leaving) return;
            HideConnection();
            recovering = false;
            lastReply = Time.realtimeSinceStartup;
            nextPulse = 0;
            reconnectBlocked = message.map == ArenaMockZoneManager.LuanVoDaiZoneId;
            zone = scene.GetRootGameObjects().Select(root => root.GetComponent<OnlineZone>()).Single(z => z);
            SceneManager.SetActiveScene(scene);
            if (waitingRoom.IsValid() && waitingRoom.isLoaded) SceneManager.UnloadSceneAsync(waitingRoom);
            waitingRoom = default;
            OnlineRuntimeRegistry.ActiveSession.activeTicket = null;
            if (!entered)
            {
                // Use the project's active bindings without retaining the Offline player.
                var movement = InputSystem.actions.FindActionMap("BambooProbe", true);
                move = movement.FindAction("Move", true);
                jump = movement.FindAction("Jump", true);
                descend = movement.FindAction("Descend", true);
                previousVolume = AudioListener.volume;
                preferences = new OnlinePreferences();
                previousMode = Physics2D.simulationMode;
                Physics2D.simulationMode = SimulationMode2D.Script;
                entered = true;
                ArenaAudioPresenter bank = null;
                var arena = SceneManager.GetSceneByName("CombatArena");
                if (arena.isLoaded)
                {
                    foreach (var root in arena.GetRootGameObjects())
                    {
                        root.SetActive(false);
                        if (!bank) bank = root.GetComponentInChildren<ArenaAudioPresenter>(true);
                        var fx = root.GetComponentInChildren<ArenaFeedbackFxPresenter>(true);
                        if (fx && !effectTemplate) effectTemplate = fx.CreateTemplate(transform);
                        if (questArt == null && root.GetComponentInChildren<InteractablePresenter>(true) is { } props)
                            questArt = props.CaptureQuestArt();
                        var actors = root.GetComponentInChildren<BambooProbeArena>(true);
                        if (actors && actors.Npcs != null) RememberNpcs(actors.Npcs);
                        var source = root.GetComponentInChildren<UI.ArenaHudView>(true);
                        if (!source || hudTemplate) continue;
                        // Keep an inactive visual template across zone loads, never
                        // the router or its offline gameplay session.
                        source.enabled = false;
                        source.gameObject.SetActive(false);
                        hudTemplate = Instantiate(source, transform, false);
                    }
                    SceneManager.UnloadSceneAsync(arena);
                }
                view = new GameObject("WorldCamera").AddComponent<Camera>();
                DontDestroyOnLoad(view.gameObject);
                view.tag = "MainCamera";
                view.gameObject.AddComponent<AudioListener>();
                cues = view.gameObject.AddComponent<ArenaAudioPresenter>();
                cues.UseOnlineBank(bank);
#if HUYENLO_SMOKE
                cues.OnCuePlayed += cue => Debug.Log($"CUE epoch={epoch} event={cue}");
#endif
                view.orthographic = true;
                view.orthographicSize = ArenaMockZoneManager.StandardCameraOrthoSize;
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = new Color(.53f, .78f, .87f);
            }
            cues.SetZone(zone.id);
            epoch = message.epoch;
            lastTick = 0;
            guardedExit = null;
            foreach (var e in zone.exits)
                if (WorldInteractableSession.InsideExit(message.position, e.feet)) guardedExit = e.id;
            peers.Clear();
            nextExit = 0;
            zone.avatar.HeadIndex = message.owner.head;
            zone.avatar.OutfitIndex = message.owner.outfit;
            zone.avatar.HasWeapon = message.owner.armed;
            zone.avatar.UseBow = message.owner.bow;
            zone.avatar.transform.position = message.position;
            zone.avatar.gameObject.SetActive(true);
            if (effectTemplate)
            {
                effects = Instantiate(effectTemplate, zone.transform, false);
                effects.gameObject.SetActive(true);
            }
            prediction = new OwnerPrediction(zone, message, cues);
            hud = new OnlinePlayerHud(zone, view, message.owner, (spawn, request) =>
                network.ClientManager.Broadcast(new InspectQueryRpc { epoch = epoch, spawn = spawn, request = request }));
            hud.SetScale(preferences.scale);
            sharedHud = hudTemplate ? Instantiate(hudTemplate, hud.canvas, false) : null;
            if (sharedHud)
            {
                var rect = (RectTransform)sharedHud.transform;
                rect.anchorMin = new Vector2(-1f / 6, -1f / 6);
                rect.anchorMax = new Vector2(7f / 6, 7f / 6);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                rect.localScale = new Vector3(.75f, .75f, 1);
            }
            combat = new CombatView(this, message.owner);
            economy?.CloseChat();
            economy = new EconomyHud(this, message.owner);
#if HUYENLO_SMOKE
            if (sharedHud)
                Debug.Log($"SHARED_HUD {zone.id} tracker={sharedHud.TrackerCard.gameObject.activeSelf}");
#endif
            Debug.Log($"WORLD_ENTER {zone.id} epoch={epoch} position={message.position}");
        }

        void Snapshot(AuthoritativeMotorState packet, Channel channel)
        {
            if (!zone || packet.epoch != epoch || packet.tick <= lastTick) return;
            lastTick = packet.tick;
            uint previous = prediction.Acknowledged;
            if (prediction.Correct(packet))
                ShowHuntStep(zone.avatar.transform.position, packet.state.position, true);
            // A fresh ACK proves both directions work. Server ticks alone still
            // advance during an uplink outage and must not mask lost input.
            if (prediction.Acknowledged > previous && !recovering)
                lastReply = Time.realtimeSinceStartup;
            var state = packet.state;
            foreach (var e in zone.exits)
            {
                if (!WorldInteractableSession.InsideExit(state.position, e.feet))
                {
                    if (guardedExit == e.id) guardedExit = null;
                    continue;
                }
                if (guardedExit == e.id || Time.unscaledTime < nextExit) continue;
                nextExit = Time.unscaledTime + .5f;
                network.ClientManager.Broadcast(new ZoneTransferIntent { epoch = epoch, exitId = e.id });
            }
        }

        void Presence(PlayerPresence change, Channel channel)
        {
            if (!zone || change.epoch != epoch) return;
            if (change.joined)
            {
                if (peers.ContainsKey(change.spawn)) return;
                var avatar = new NetworkPlayerAvatar(zone, change);
                peers.Add(change.spawn, avatar);
                hud.Add(change.player, avatar);
#if HUYENLO_SMOKE
                Debug.Log($"JOIN id={change.player.id} spawn={change.spawn} name={change.player.name} head={change.player.head} map={zone.id} count={peers.Count}");
#endif
            }
            else if (peers.Remove(change.spawn, out var avatar))
            {
                hud.Remove(change.spawn);
                avatar.Remove();
#if HUYENLO_SMOKE
                Debug.Log($"LEAVE spawn={change.spawn} count={peers.Count} focus={hud.Focused} inspect={hud.Inspecting}");
#endif
            }
        }

        void PeerSnapshot(NetworkPlayerSnapshot state, Channel channel)
        {
            if (zone && state.epoch == epoch && peers.TryGetValue(state.spawn, out var peer) && peer.Append(state))
                ShowHuntStep(peer.Position, state.position, false);
        }

        void ShowHuntStep(Vector2 from, Vector2 to, bool owner)
        {
            if (!effects || (to - from).sqrMagnitude < .05f) return;
            effects.PlayMist(from);
            effects.PlayMist(to);
#if HUYENLO_SMOKE
            Debug.Log($"HUNT_FX owner={owner} from={from:F2} to={to:F2} fx={effects.LastPlayedFxName}");
#endif
        }

        void Inspected(InspectResult result, Channel channel)
        {
            if (zone && result.epoch == epoch) hud.Show(result);
        }

        void Update()
        {
            if (entered) UI.DesktopDisplayOptions.HandleShortcut();
            if (!PollConnection()) return;
            var keys = Keyboard.current;
            bool blocked = economy.HandleDiagnostics(keys) || economy.HandleDeath(keys) || economy.HandleSocial(keys);
            bool consumed = blocked || economy.Handle(keys);
            if (consumed) keys = null;
            if (keys != null && hud.Focused != 0 &&
                (keys.escapeKey.wasPressedThisFrame || keys.digit2Key.wasPressedThisFrame))
            {
                hud.Focus(0);
                consumed = true;
                keys = null;
            }
            if (keys != null) hud.Handle(keys);
            var input = new MoveInputPayload();
            if (keys != null && !hud.Inspecting)
            {
                input.horizontal = (sbyte)move.ReadValue<float>();
                input.jump = jump.IsPressed();
                input.pressed = jump.WasPressedThisFrame();
                input.released = jump.WasReleasedThisFrame();
                input.down = descend.IsPressed();
            }
#if HUYENLO_SMOKE
            Drive(ref input);
#endif
            if (!zone || !IsConnected) return;
            bool walking = economy.WalkToTarget(keys, ref input);
            if (!walking && !consumed && !economy.Open && !hud.Inspecting)
                combat.Input(keys, ref input);
            else combat.CancelStrike();
            if (!walking && economy.CanContinueHunt) combat.TickHunt();
            if (!leaving && (!blocked || combat.Hunting && economy.CanContinueHunt)) economy.TickSupplies();
            // Keep the movement stream alive through loading and the full countdown.
            if (economy.InArena && !economy.CanFight) input = default;
            if (!economy.InArena) input.runMode = preferences.runMode;
            prediction.Collect(input, Time.unscaledDeltaTime);
            while (prediction.Step(epoch, out var packet))
            {
#if HUYENLO_SMOKE
                // Exercise the server guard independently of client prediction.
                if (action == "duelMotionProbe" && economy.InArena && !economy.CanFight)
                {
                    packet.current.horizontal = 1;
                    packet.current.jump = packet.current.pressed = true;
                }
#endif
                network.ClientManager.Broadcast(packet, Channel.Unreliable);
            }
            prediction.Present(Time.unscaledDeltaTime);
            foreach (var peer in peers.Values) peer.Present(Time.unscaledDeltaTime);
        }

        void LateUpdate()
        {
            if (!zone || !view) return;
            var pos = zone.avatar.transform.position;
            if (zone.bounds)
            {
                var b = zone.bounds.bounds;
                var h = Mathf.Min(ArenaMockZoneManager.StandardCameraOrthoSize,
                    Mathf.Min(b.extents.y, b.extents.x / view.aspect));
                view.orthographicSize = h;
                pos.y += BambooProbeCamera.GameplayFraming(h, zone.id == ArenaMockZoneManager.CoAnCamDiaZoneId);
                if (zone.id == ArenaMockZoneManager.LuanVoDaiZoneId)
                {
                    // Both clients see the same opening. Pan continuously once
                    // the owner moves beyond the two starting marks.
                    float offset = Mathf.Min(Mathf.Abs(b.center.x - zone.entry.x), .8f * h * view.aspect);
                    pos.x = Mathf.MoveTowards(pos.x, b.center.x, offset);
                }
                pos.x = Mathf.Clamp(pos.x, b.min.x + h * view.aspect, b.max.x - h * view.aspect);
                pos.y = Mathf.Clamp(pos.y, b.min.y + h, b.max.y - h);
            }
            view.transform.position = new Vector3(pos.x, pos.y, -10);
            economy.UpdateProximity();
            combat.Draw();
            hud.Draw();
            economy.Draw();
            economy.DrawWorldFocus();
            economy.DrawSocial();
            economy.DrawDiagnostics();
        }

        public void Disconnect()
        {
            if (leaving) return;
            leaving = true;
            exitAt = Time.realtimeSinceStartup + .6f;
            if (IsConnected && !recovering)
                network.ClientManager.Broadcast(new LeaveSession { epoch = epoch });
            else if (IsConnectionActive) network.ClientManager.StopConnection();
            else ReturnToMenu();
        }

#if HUYENLO_SMOKE
        // Enabled only in explicit integration builds. Uses real account, ticket and input paths.
        string role;
        float since;
        async void Start()
        {
            role = OnlineConfig.GetArg("--smoke");
            if (role == null) return;
            controls = Environment.GetEnvironmentVariable("HL_CONTROLS");
            var login = await OnlineBackendClient.LoginAsync(Environment.GetEnvironmentVariable("HL_USER"),
                Environment.GetEnvironmentVariable("HL_PASS"));
            if (!login.ok) { Debug.LogError("Smoke login failed"); Application.Quit(2); return; }
            var selected = login.data.characters[0];
            var ticket = await OnlineBackendClient.RequestTicketAsync(login.data.accessToken, selected.characterId);
            if (ticket.ok && ushort.TryParse(Environment.GetEnvironmentVariable("HL_PROXY"), out var port))
                ticket.data.gameServerPort = port;
            if (!ticket.ok || !TryStartConnection(ticket.data, selected, out _))
            { Debug.LogError("Smoke connection failed"); Application.Quit(3); }
        }

        string controls, action;
        float nextSample, actionStart;
        uint actionTick;
        int landingPress;
        void TestInput(ref MoveInputPayload input)
        {
            float now = Time.unscaledTime;
            if (now >= nextSample)
            {
                nextSample = now + .1f;
                string command = System.IO.File.ReadAllText(controls).Trim();
                if (action != command)
                {
                    action = command;
                    actionStart = now;
                    actionTick = prediction.Sent;
                    landingPress = command.StartsWith("bridge:", StringComparison.Ordinal) &&
                        int.TryParse(command.Substring(7), out int offset) ? offset : 0;
                    combat.Drive(command);
                    economy.Drive(command);
                    if (command.StartsWith("dev:", StringComparison.Ordinal)) economy.TestDev(command.Substring(4));
                    economy.DriveSocial(command);
                    if (command == "revive") economy.RequestRevive(true);
                    if (command == "village") economy.RequestRevive(false);
                    if (command == "cut") { network.ClientManager.StopConnection(); return; }
                    if (command.StartsWith("report:", StringComparison.Ordinal) &&
                        Guid.TryParseExact(command.Substring(7), "N", out var marker))
                        network.ClientManager.Broadcast(new DiagnosticMarker { epoch = epoch, id = marker.ToString("N") });
                    if (command == "invalidMove")
                    {
                        for (uint i = 1; i <= 12; i++)
                            network.ClientManager.Broadcast(new MovementIntent {
                                epoch = epoch, current = new MoveInputPayload { tick = prediction.Sent + i, horizontal = 100 }
                            });
                    }
                    if (command == "quit") { Disconnect(); Invoke(nameof(ExitSmoke), 1); return; }
                    if (command == "focus" && peers.Count != 0) hud.Focus(peers.Keys.First());
                    if (command == "close") hud.Focus(0);
                    if (command == "inspect" && peers.Count != 0)
                    {
                        hud.Focus(peers.Keys.First());
                        hud.Inspect();
                    }
                }
                combat.Observe();
                Debug.Log($"LOCAL zone={zone.id} tick={lastTick} x={prediction.Position.x:F3} y={prediction.Position.y:F3} peers={peers.Count} focus={hud.Focused} camera={view.transform.position} action={action}");
                if (action == "jump" || action == "doublejump" || landingPress > 0)
                    Debug.Log($"JUMP pending={prediction.Pending} correction={prediction.LastCorrection:F3} peak={prediction.PeakCorrection:F3} snaps={prediction.HardCorrections} air={prediction.ConfirmedAirJumps} displayY={zone.avatar.transform.position.y:F3} matched={prediction.Matched} replayed={prediction.Replayed}");
                foreach (var peer in peers.Values)
                {
                    Debug.Log($"REMOTE id={peer.player.id} tick={peer.Latest} x={peer.Position.x:F3} y={peer.Position.y:F3}");
                    if (economy.InArena && !economy.CanFight && prediction.Acknowledged > 0)
                        Debug.Log($"DUEL_POSE ack={prediction.Acknowledged} x={prediction.Position.x:F3} y={prediction.Position.y:F3} facing={zone.avatar.GetComponent<BambooProbeMotor>().Facing} peerX={peer.Position.x:F3} peerY={peer.Position.y:F3} peerFacing={peer.Facing} cameraX={view.transform.position.x:F3} action={action}");
                }
            }
            // QA sends normal movement inputs. Stop at a horizontal landmark or on map change.
            if (action?.StartsWith("walk:", StringComparison.Ordinal) == true)
            {
                var parts = action.Split(':');
                if (parts[1] == zone.id && float.TryParse(parts[2], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float destination))
                {
                    float distance = destination - prediction.Position.x;
                    if (Mathf.Abs(distance) > .23f)
                    {
                        input.horizontal = (sbyte)Math.Sign(distance);
                        input.jump = parts[3] == "jump" && Mathf.Abs(distance) > 2.5f && (now - actionStart) % 1.05f < .46f;
                    }
                }
            }
            if (action == "right" || action == "left") input.horizontal = (sbyte)(action == "right" ? 1 : -1);
            if (action == "east" && zone.id == ArenaMockZoneManager.VanKheZoneId)
            {
                input.horizontal = 1;
                input.jump = (now - actionStart) % 1.1f < .55f && prediction.Position.x < 59;
            }
            if (action == "west" && zone.id == ArenaMockZoneManager.SuongHoaZoneId) input.horizontal = -1;
            if (action == "jump") input.jump = now - actionStart < .6f;
            if (landingPress > 0)
            {
                int tick = (int)(prediction.Sent - actionTick);
                input.horizontal = (sbyte)(tick < 126 ? 1 : 0);
                int tap = tick - 27 - landingPress;
                input.jump = tick >= 27 && tick < 50 || tap >= 0 && tap < 6 || tap >= 14 && tap < 26;
            }
            if (action == "doublejump")
            {
                float t = now - actionStart;
                input.jump = t < .09f || t >= .24f && t < .48f;
            }
            if (action == "down") input.down = true;
        }

        bool jumpHeld;
        void Drive(ref MoveInputPayload input)
        {
            if (role == null) return;
            if (since == 0) since = Time.unscaledTime;
            float elapsed = Time.unscaledTime - since;
            if (role == "walk" && zone.id == ArenaMockZoneManager.VanKheZoneId)
            {
                input.horizontal = 1;
                input.jump = elapsed % 1.1f < .55f && zone.avatar.transform.position.x < 59;
            }
            if (role == "manual") return;
            if (role == "peers") TestInput(ref input);
            input.pressed = input.jump && !jumpHeld;
            input.released = !input.jump && jumpHeld;
            jumpHeld = input.jump;
            if (Time.frameCount % 60 == 0)
                Debug.Log($"OBSERVE {role} zone={zone.id} tick={lastTick} pos={zone.avatar.transform.position}");
            if (role != "peers" && elapsed > 55)
            {
                Debug.Log($"SMOKE_END {role} zone={zone.id} tick={lastTick}");
                role = null;
                Disconnect();
                Invoke(nameof(ExitSmoke), 1);
            }
        }
        void ExitSmoke() => Application.Quit();
#endif
    }
}
