using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HuyenLo.Probes.UI;
using static HuyenLo.Probes.Simulation.ArenaMockZoneManager;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class EconomyHud
        {
            static readonly string[] Destinations = {
                VanKheZoneId, ThanhTrucVienZoneId, SuongHoaZoneId, TrucAnhLamZoneId,
                BachVanNhaiZoneId, XichNhamCocZoneId, CoAnCamDiaZoneId
            };
            RectTransform devMenu;
            TMP_Text speedText, colliderText, attackText, mobText, cycleText;
            DevGeometry geometry;
            float nextTravel;
            OnlinePreferences Dev => bridge.preferences;

            void OpenDev()
            {
                if (Editing || Open || modal || showDeath || bridge.hud.Inspecting) return;
                if (!devMenu)
                {
                    devMenu = CreateRect("DevMenu", canvas);
                    Stretch(devMenu);
                    devMenu.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .56f);
                    var box = Panel(devMenu, "DevOptions", 612, 414);
                    bridge.hud.FitPanel(box);
                    Label(box, "DEV   ·   " + ArenaStartMenuWindow.ResolveZoneDisplayName(Zone.id),
                        0, 174, 570, 34, 20, TextGold);
                    Label(box, "Quan sát", -143, 131, 242, 24, 16, TextGold);
                    Label(box, "Chuyển thẳng đến", 143, 131, 250, 24, 16, TextGold);
                    TMP_Text Option(float y, Action change, bool travel = false)
                    {
                        var b = Btn(box, "DEV", -143, y, 256, () => { change(); RefreshDev(); });
                        b.interactable = !travel || !InArena;
                        return b.GetComponentInChildren<TMP_Text>();
                    }
                    colliderText = Option(96, () => Dev.colliders = !Dev.colliders);
                    attackText = Option(57, () => Dev.ranges = !Dev.ranges);
                    mobText = Option(18, () => Dev.detection = !Dev.detection);
                    speedText = Option(-21, () => Dev.runMode = (byte)((Dev.runMode + 1) % 3), true);
                    cycleText = Option(-60, () => { Dev.cycling = !Dev.cycling; nextTravel = Time.unscaledTime + 10; }, true);
                    Btn(box, "+1 cấp", -143, -99, 256, () =>
                    {
                        if (CanSubmit()) ActQuest(QuestOp.DevLevel);
                    }).interactable = !InArena;
                    Btn(box, "+10.000 vàng", -143, -138, 256, () =>
                    {
                        if (CanSubmit()) ActQuest(QuestOp.DevGold);
                    }).interactable = !InArena;
                    Label(box, InArena ? "Giữ luật di chuyển khi tỷ thí" : "Tự chuyển sau mỗi 10 giây",
                        143, -176, 264, 34, 13, TextGold);
                    Btn(box, "Đóng [Esc]", -143, -177, 256, () => devMenu.gameObject.SetActive(false));
                    for (int i = 0; i < Destinations.Length; i++)
                    {
                        string map = Destinations[i];
                        Btn(box, ArenaStartMenuWindow.ResolveZoneDisplayName(map), 143, 96 - i * 40, 258,
                            () => { Dev.cycling = false; Travel(map); }).interactable = !InArena && map != Zone.id;
                    }
                }
                RefreshDev();
                devMenu.SetAsLastSibling();
                devMenu.gameObject.SetActive(true);
            }

            void RefreshDev()
            {
                static string State(bool on) => on ? "Bật" : "Tắt";
                speedText.text = "Tốc độ chạy  ×" + new MoveInputPayload { runMode = Dev.runMode }.RunSpeed.ToString("0.#");
                colliderText.text = "Collider địa hình   ·   " + State(Dev.colliders);
                attackText.text = "Tầm đánh và vùng lan   ·   " + State(Dev.ranges);
                mobText.text = "Vùng quái phát hiện   ·   " + State(Dev.detection);
                cycleText.text = "Tự chuyển bản đồ   ·   " + State(Dev.cycling);
            }

            void Travel(string map)
            {
                if (InArena || map == Zone.id) return;
                if (devMenu) devMenu.gameObject.SetActive(false);
                bridge.combat.StopHunt();
                bridge.network.ClientManager.Broadcast(new DevTravelIntent { epoch = bridge.epoch, map = map });
            }

            void DrawDev()
            {
                if (InArena) Dev.cycling = false;
                if (nextTravel == 0) nextTravel = Time.unscaledTime + 10;
                if (Dev.cycling && Time.unscaledTime >= nextTravel && !Open && !Editing && !modal &&
                    !showDeath && !bridge.hud.Inspecting && !(chat && chat.gameObject.activeSelf) &&
                    !(devMenu && devMenu.gameObject.activeSelf))
                {
                    nextTravel = Time.unscaledTime + 10;
                    Travel(Destinations[(Array.IndexOf(Destinations, Zone.id) + 1) % Destinations.Length]);
                }
                bool show = Dev.colliders || Dev.detection || Dev.ranges;
                if (show && !geometry)
                {
                    var root = CreateRect("DevGeometry", canvas);
                    Stretch(root);
                    root.SetAsFirstSibling();
                    geometry = root.gameObject.AddComponent<DevGeometry>();
                    geometry.Bind(Zone, bridge.view, Dev, bridge.combat.Definitions, bridge.combat.Samples);
                }
                if (!geometry) return;
                if (geometry.gameObject.activeSelf != show) geometry.gameObject.SetActive(show);
                if (show) geometry.Draw(bridge.prediction.Position, bridge.combat.SelectedSkill, bridge.combat.FocusSlot);
            }

            string NearbyInfo()
            {
                int slot = bridge.combat.FocusSlot;
                var samples = bridge.combat.Samples;
                if ((uint)slot < samples.Length && samples[slot].hp > 0)
                    return $"{bridge.combat.Definitions[slot].displayName}  ·  {samples[slot].hp}/{samples[slot].maxHp} HP  ·  {samples[slot].position:F1}";
                float best = 100;
                string info = "Chọn quái hoặc đến gần NPC, đồ rơi";
                void Inspect(Vector2 point, string name)
                {
                    float d = (point - bridge.prediction.Position).sqrMagnitude;
                    if (d >= best) return;
                    best = d;
                    info = $"{name}  ·  {point:F1}";
                }
                foreach (var npc in Zone.npcs) Inspect(npc.position, npc.npcId.ToString());
                foreach (var drop in drops.Values) Inspect(drop.item.position, $"{drop.item.templateId} ×{drop.item.quantity}");
                return info;
            }

#if HUYENLO_SMOKE
            internal void TestDev(string command)
            {
                if (command == "show")
                {
                    ToggleDiagnostics();
                    OpenDev();
                    Dev.colliders = Dev.ranges = Dev.detection = true;
                    RefreshDev();
                }
                else if (command == "fast") Dev.runMode = 2;
                else if (command == "cycle") { Dev.cycling = true; nextTravel = Time.unscaledTime + 10; }
                else Travel(command);
            }
#endif
        }
    }
}
