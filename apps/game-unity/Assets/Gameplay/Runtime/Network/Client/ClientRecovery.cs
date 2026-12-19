using FishNet.Transporting;
using HuyenLo.Probes.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        ReconnectTicket resume;
        string host;
        ushort port;
        bool recovering, leaving, reconnectBlocked;
        float lastReply, nextPulse, retryAt, attemptUntil, resumeUntil, worldUntil, exitAt;
        TMP_Text connectionLabel;
        int lastSecondShown = -1;
        Scene waitingRoom;
        AsyncOperation unloading;

        void RegisterRecovery()
        {
            var client = network.ClientManager;
            client.RegisterBroadcast<ReconnectTicket>((s, _) => resume = s);
            client.RegisterBroadcast<SessionPulse>((s, _) =>
            {
                if (s.epoch == epoch && !recovering) lastReply = Time.realtimeSinceStartup;
            });
            client.RegisterBroadcast<DeathOptions>((s, _) => { if (s.epoch == epoch) economy?.Defeated(s); });
            client.RegisterBroadcast<CombatTimers>((s, _) => { if (s.epoch == epoch) combat?.RestoreTimers(s); });
        }

        void ConnectionLabel(string text)
        {
            if (!connectionLabel)
            {
                var root = CreateRect("OnlineConnection", transform);
                var overlay = root.gameObject.AddComponent<Canvas>();
                overlay.renderMode = RenderMode.ScreenSpaceOverlay;
                overlay.sortingOrder = 200;
                var scale = root.gameObject.AddComponent<CanvasScaler>();
                scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scale.referenceResolution = new Vector2(960, 540);
                scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                root.gameObject.AddComponent<GraphicRaycaster>();
                var shade = CreateRect("Dim", root);
                Stretch(shade);
                shade.gameObject.AddComponent<Image>().color = new Color(.06f, .04f, .09f, .76f);
                var box = CreateRect("Status", shade);
                box.sizeDelta = new Vector2(476, 112);
                box.gameObject.AddComponent<Image>().color = new Color(.16f, .11f, .16f, .97f);
                connectionLabel = CreateText("Message", box, zone ? zone.theme : FindAnyObjectByType<HuyenLo.Probes.UI.ArenaUiRouter>()?.Theme, text, 18, TextGold,
                    TextAlignmentOptions.Center, bold: true);
                Stretch(connectionLabel.rectTransform, 12, 8, 12, 8);
            }
            connectionLabel.text = text;
        }

        void HideConnection()
        {
            if (connectionLabel) Destroy(connectionLabel.canvas.gameObject);
            connectionLabel = null;
        }

        void BeginRecovery(string reason)
        {
            if (recovering) return;
            recovering = true;
            resumeUntil = lastReply + 15;
            worldUntil = 0;
            lastSecondShown = -1;
            retryAt = Time.realtimeSinceStartup + .2f;
            economy?.CloseChat();
            combat?.StopHunt();
            ConnectionLabel("Đang kết nối lại…");
            Debug.Log($"RECONNECT started reason={reason} epoch={epoch} silent={Time.realtimeSinceStartup - lastReply:F3}s tick={lastTick} ack={prediction?.Acknowledged}");
        }

        void DropView()
        {
            peers.Clear();
            combat = null;
            economy?.CloseChat();
            economy = null;
            prediction = null;
            effects = null;
            sharedHud = null;
            hud = null;
            if (recovering && zone && !waitingRoom.IsValid())
            {
                waitingRoom = SceneManager.CreateScene("OnlineReconnect");
                SceneManager.SetActiveScene(waitingRoom);
                var previous = zone.gameObject.scene;
                if (previous.isLoaded) unloading = SceneManager.UnloadSceneAsync(previous);
            }
            zone = null;
        }

        void ReturnToMenu()
        {
            HideConnection();
            resume = default;
            recovering = leaving = reconnectBlocked = false;
            pending = null;
            if (!entered) return;
            AudioPreferences.ApplySavedVolume();
            Physics2D.simulationMode = previousMode;
            DropView();
            entered = false;
            epoch = 0;
            if (view) Destroy(view.gameObject);
            if (hudTemplate) Destroy(hudTemplate.gameObject);
            SceneManager.LoadScene("CombatArena");
        }

        bool PollConnection()
        {
            float now = Time.realtimeSinceStartup;
            if (leaving)
            {
                if (now >= exitAt)
                {
                    if (IsConnectionActive) network.ClientManager.StopConnection();
                    else ReturnToMenu();
                }
                return false;
            }
            if (recovering)
            {
                // Authentication has consumed the one-use proof. Wait for the server's
                // scene admission instead of timing out an already connected socket.
                bool loading = waitingRoom.IsValid() && IsConnected;
                if (loading && worldUntil == 0)
                {
                    worldUntil = now + 15;
                    ConnectionLabel("Đang tải lại khu vực…");
                }
                int seconds = Mathf.CeilToInt((loading ? worldUntil : resumeUntil) - now);
                if (seconds <= 0 || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                {
                    leaving = true;
                    exitAt = now + 1.5f;
                    ConnectionLabel(seconds <= 0 ? "Hết thời gian nối lại. Đang về chọn nhân vật…" : "Đã hủy nối lại");
                    return false;
                }
                if (loading) return false;
                if (seconds != lastSecondShown)
                {
                    lastSecondShown = seconds;
                    ConnectionLabel($"Đang kết nối lại…   {seconds} giây\n<size=14>Nhân vật vẫn có thể bị tấn công   ·   Esc để hủy</size>");
                }
                if (IsConnectionActive)
                {
                    if (!network.ClientManager.Started && now >= attemptUntil)
                        network.ClientManager.StopConnection();
                }
                else if (now >= retryAt && (unloading == null || unloading.isDone))
                {
                    attemptUntil = now + 2;
                    retryAt = now + .65f;
                    network.ClientManager.StartConnection(host, port);
                }
                return false;
            }
            if (!zone || !IsConnected) return false;
            if (now >= nextPulse)
            {
                nextPulse = now + .4f;
                network.ClientManager.Broadcast(new SessionPulse { epoch = epoch }, Channel.Unreliable);
            }
            if (now - lastReply < 3 || string.IsNullOrEmpty(resume.token)) return true;
            if (!reconnectBlocked) BeginRecovery("silence");
            network.ClientManager.StopConnection();
            return false;
        }

        sealed partial class CombatView
        {
            internal void RestoreTimers(CombatTimers msg)
            {
                for (int i = 0; i < ready.Length && i < msg.cooldowns.Length; i++)
                    ready[i] = Time.unscaledTime + msg.cooldowns[i];
            }
        }

        sealed partial class EconomyHud
        {
            DeathOptions death;
            UI.ArenaDeathModalWindow showDeath;
            bool waitingRevive, observing;

            internal void Defeated(DeathOptions state)
            {
                if (InArena) return;
                death = state;
                waitingRevive = false;
                ClearDialog();
                CloseChat();
                CloseWindow();
                bridge.combat.StopHunt();
                bridge.hud.Focus(0);
                if (!showDeath)
                {
                    var root = CreateRect("Death", canvas);
                    Stretch(root);
                    root.gameObject.AddComponent<Image>().color = Color.clear;
                    showDeath = root.gameObject.AddComponent<UI.ArenaDeathModalWindow>();
                }
                showDeath.transform.SetAsLastSibling();
                observing = false;
                showDeath.OpenOnline(Zone.theme, death.scrolls, () => RequestRevive(true),
                    () => RequestRevive(false), () => Observe(true), () => Observe(false));
                Toast(!string.IsNullOrEmpty(death.notice) ? death.notice :
                    "Dùng 1 Hồi Sinh Phù tại chỗ hoặc về thôn miễn phí.");
#if HUYENLO_SMOKE
                Debug.Log($"DEAD seq={death.deathSeq} scrolls={death.scrolls}");
#endif
            }

            void Observe(bool active)
            {
                if (waitingRevive) return;
                observing = active;
                showDeath.SetObserving(active);
                cursor.Clear();
            }

            internal void RequestRevive(bool scroll)
            {
                if (!showDeath || waitingRevive) return;
                if (scroll && death.scrolls <= 0) { Toast("Bạn không có Hồi Sinh Phù. Có thể về thôn miễn phí."); return; }
                waitingRevive = true;
                Toast("Đang xác nhận hồi sinh…");
                bridge.network.ClientManager.Broadcast(new DeathReviveIntent {
                    epoch = bridge.epoch, deathSeq = death.deathSeq, scroll = scroll
                });
            }

            internal bool HandleDeath(Keyboard keys)
            {
                if (!showDeath) return false;
                if (keys != null && !waitingRevive)
                {
                    if (observing && keys.rKey.wasPressedThisFrame) Observe(false);
                    else if (!observing && (keys.escapeKey.wasPressedThisFrame || keys.digit2Key.wasPressedThisFrame)) Observe(true);
                    else cursor.Handle(keys, showDeath.transform, Zone.theme);
                }
                return true;
            }

            internal void Revived()
            {
                if (!showDeath) return;
                ClearDialog();
                cursor.Clear();
                showDeath.gameObject.SetActive(false);
                Destroy(showDeath.gameObject);
                showDeath = null;
                waitingRevive = false;
            }
        }
    }
}
