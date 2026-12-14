using System;
using System.Linq;
using FishNet.Managing;
using FishNet.Transporting;
using HuyenLo.Probes.Online;
using HuyenLo.Probes.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HuyenLo.Probes.Network
{
    public sealed class FishNetRuntimeBridge : MonoBehaviour, IOnlineRuntimeBridge
    {
        NetworkManager network;
        OnlineTicketResponse pending;
        OnlineZone zone;
        Camera view;
        int epoch;
        uint lastTick;
        float nextInput, nextExit;
        string guardedExit;
        bool entered;
        public bool IsConnected => entered && network != null && network.IsClientStarted;
        public bool IsDedicatedServer => OnlineConfig.IsDedicatedServerBuild;
        public bool IsConnectionActive => network != null &&
            network.TransportManager.Transport.GetConnectionState(false) != LocalConnectionState.Stopped;

        void Awake() => OnlineRuntimeRegistry.RegisterBridge(this);
        void OnDestroy() => OnlineRuntimeRegistry.UnregisterBridge(this);

        public bool TryStartConnection(OnlineTicketResponse ticket, OnlineCharacterSummary character, out string error)
        {
            error = "Không thể bắt đầu kết nối. Vui lòng thử lại.";
            if (ticket == null || character == null || !ticket.IsValidFor(character.characterId, DateTimeOffset.UtcNow, out _) ||
                IsConnectionActive || IsDedicatedServer) return false;
            if (!network)
            {
                network = NetworkBootstrap.Create(false);
                network.ClientManager.OnClientConnectionState += State;
                network.ClientManager.RegisterBroadcast<WorldAdmission>(Admit);
                network.ClientManager.RegisterBroadcast<ActorSnapshot>(Snapshot);
            }
            pending = ticket;
            if (!network.ClientManager.StartConnection(ticket.gameServerHost, (ushort)ticket.gameServerPort))
            {
                pending = null;
                return false;
            }
            error = null;
            return true;
        }

        void State(ClientConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started && pending != null)
            {
                network.ClientManager.Broadcast(new TicketProof { ticketId = pending.ticketId, characterId = pending.characterId });
                pending = null;
            }
            if (args.ConnectionState != LocalConnectionState.Stopped) return;
            pending = null;
            if (!entered) return;
            entered = false;
            epoch = 0;
            zone = null;
            if (view) Destroy(view.gameObject);
            SceneManager.LoadScene("CombatArena");
        }

        void Admit(WorldAdmission message, Channel channel)
        {
            var scene = SceneManager.GetSceneByName(message.map);
            if (!scene.isLoaded || message.epoch <= epoch) { Disconnect(); return; }
            zone = scene.GetRootGameObjects().Select(root => root.GetComponent<OnlineZone>()).Single(z => z);
            SceneManager.SetActiveScene(scene);
            OnlineRuntimeRegistry.ActiveSession.activeTicket = null;
            if (!entered)
            {
                entered = true;
                var arena = SceneManager.GetSceneByName("CombatArena");
                if (arena.isLoaded)
                {
                    foreach (var root in arena.GetRootGameObjects()) root.SetActive(false);
                    SceneManager.UnloadSceneAsync(arena);
                }
                view = new GameObject("WorldCamera").AddComponent<Camera>();
                DontDestroyOnLoad(view.gameObject);
                view.orthographic = true;
                view.orthographicSize = ArenaMockZoneManager.StandardCameraOrthoSize;
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = new Color(.53f, .78f, .87f);
            }
            epoch = message.epoch;
            lastTick = 0;
            guardedExit = null;
            foreach (var e in zone.exits)
                if (WorldInteractableSession.InsideExit(message.position, e.feet)) guardedExit = e.id;
            zone.avatar.HeadIndex = message.headIndex;
            zone.avatar.transform.position = message.position;
            zone.avatar.gameObject.SetActive(true);
            Debug.Log($"WORLD_ENTER {zone.id} epoch={epoch} position={message.position}");
        }

        void Snapshot(ActorSnapshot state, Channel channel)
        {
            if (!zone || state.epoch != epoch || state.tick <= lastTick) return;
            lastTick = state.tick;
            zone.avatar.GetComponent<BambooProbeMotor>().ShowSnapshot(state.position, state.velocity, state.grounded, state.facing);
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

        void Update()
        {
            if (!zone || !IsConnected) return;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) { Disconnect(); return; }
            var input = new MovementIntent { epoch = epoch };
            if (keys != null)
            {
                input.horizontal = (sbyte)((keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0));
                input.jump = keys.upArrowKey.isPressed || keys.spaceKey.isPressed;
                input.down = keys.downArrowKey.isPressed;
            }
#if HUYENLO_SMOKE
            Drive(ref input);
#endif
            if (Time.unscaledTime < nextInput && !(keys?.anyKey.wasPressedThisFrame ?? false)) return;
            nextInput = Time.unscaledTime + .02f;
            network.ClientManager.Broadcast(input, Channel.Unreliable);
        }

        void LateUpdate()
        {
            if (!zone || !view) return;
            var pos = zone.avatar.transform.position;
            view.transform.position = new Vector3(pos.x, pos.y + 1.5f, -10);
        }

        public void Disconnect()
        {
            if (IsConnectionActive) network.ClientManager.StopConnection();
        }

#if HUYENLO_SMOKE
        // Enabled only in explicit integration builds. Uses real account, ticket and input paths.
        string role;
        float since;
        async void Start()
        {
            role = OnlineConfig.GetArg("--smoke");
            if (role == null) return;
            var login = await OnlineBackendClient.LoginAsync(Environment.GetEnvironmentVariable("HL_USER"),
                Environment.GetEnvironmentVariable("HL_PASS"));
            if (!login.ok) { Debug.LogError("Smoke login failed"); Application.Quit(2); return; }
            var selected = login.data.characters[0];
            var ticket = await OnlineBackendClient.RequestTicketAsync(login.data.accessToken, selected.characterId);
            if (!ticket.ok || !TryStartConnection(ticket.data, selected, out _))
            { Debug.LogError("Smoke connection failed"); Application.Quit(3); }
        }

        void Drive(ref MovementIntent input)
        {
            if (role == null) return;
            if (since == 0) since = Time.unscaledTime;
            float elapsed = Time.unscaledTime - since;
            if (role == "walk" && zone.id == ArenaMockZoneManager.VanKheZoneId)
            {
                input.horizontal = 1;
                input.jump = elapsed % 1.1f < .55f && zone.avatar.transform.position.x < 59;
            }
            if (Time.frameCount % 60 == 0)
                Debug.Log($"OBSERVE {role} zone={zone.id} tick={lastTick} pos={zone.avatar.transform.position}");
            if (elapsed > 55)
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
