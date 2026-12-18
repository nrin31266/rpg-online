using System;
using System.IO;
using HuyenLo.Probes.Online;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class EconomyHud
        {
            RectTransform diagnostics, reportEditor;
            TMP_Text readings, preview, reportStatus;
            TMP_InputField notes;
            float lastReading, nextReport;
            int lastFrame;
            string reportId;

            RectTransform predicted, confirmed;
            TMP_Text developer;
            string lastDecision = "Chưa có phản hồi";
            static RectTransform Pin(Transform parent, string title, Color color)
            {
                var pin = CreateRect(title, parent);
                pin.sizeDelta = new Vector2(14, 4);
                var image = pin.gameObject.AddComponent<Image>();
                image.color = color;
                image.raycastTarget = false;
                return pin;
            }

            bool Editing => reportEditor && reportEditor.gameObject.activeSelf;

            internal bool HandleDiagnostics(Keyboard keyboard)
            {
                if (modal || showDeath || chat && chat.gameObject.activeSelf)
                {
                    if (devMenu) devMenu.gameObject.SetActive(false);
                    if (Editing) CloseReport();
                    return false;
                }
                if (Editing)
                {
                    if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.f12Key.wasPressedThisFrame))
                        CloseReport();
                    return true;
                }
                if (devMenu && devMenu.gameObject.activeSelf)
                {
                    if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.f12Key.wasPressedThisFrame))
                        devMenu.gameObject.SetActive(false);
                    else cursor.Handle(keyboard, devMenu, Zone.theme);
                    return true;
                }
                if (keyboard == null || !keyboard.f12Key.wasPressedThisFrame || Open || bridge.hud.Inspecting) return false;
                ToggleDiagnostics();
                return false; // Never swallow movement edges while observing a jump.
            }

            void ToggleDiagnostics()
            {
                if (!diagnostics)
                {
                    predicted = Pin(canvas, "PredictedFeet", Color.cyan);
                    confirmed = Pin(canvas, "AcknowledgedFeet", Color.yellow);
                    diagnostics = Panel(canvas, "NetworkDiagnostics", 320, 164);
                    diagnostics.anchorMin = diagnostics.anchorMax = Vector2.one;
                    readings = Label(diagnostics, "", 0, 19, 292, 116, 13, Color.white);
                    var qa = Panel(diagnostics, "Developer", 320, 104);
                    qa.anchoredPosition = new Vector2(0, -136);
                    developer = Label(qa, "", 0, 0, 294, 94, 13, Color.white);
                    developer.richText = false;
                    developer.alignment = TextAlignmentOptions.MidlineLeft;
                    readings.alignment = TextAlignmentOptions.MidlineLeft;
                    readings.richText = false;
                    Btn(diagnostics, "DEV", -101, -54, 88, OpenDev);
                    Btn(diagnostics, "Báo lỗi", 0, -54, 102, OpenReport);
                    Btn(diagnostics, "Ẩn [F12]", 102, -54, 94, ToggleDiagnostics);
                }
                else diagnostics.gameObject.SetActive(!diagnostics.gameObject.activeSelf);
                predicted.gameObject.SetActive(diagnostics.gameObject.activeSelf);
                confirmed.gameObject.SetActive(diagnostics.gameObject.activeSelf);
                lastReading = Time.unscaledTime;
                lastFrame = Time.frameCount;
            }

            string Snapshot()
            {
                var motor = bridge.prediction;
                return $"Bản {Application.version}  ·  {Zone.id}  ·  tick {bridge.lastTick}\n" +
                    $"Vị trí {motor.Position:F2}  ·  Chờ {motor.Pending} lệnh\n" +
                    $"Server tại ACK {motor.ConfirmedPosition:F2}\n" +
                    $"Lệch {motor.LastCorrection:F3}  ·  Đỉnh {motor.PeakCorrection:F3}\n" +
                    $"Giật {motor.HardCorrections}  ·  Trùng đổi điểm săn {motor.HuntCorrections}\n" +
                    $"{quest.questId}  ·  Bước {quest.group + 1}  ·  Yêu cầu {bridge.economyRequest}";
            }

            internal void DrawDiagnostics()
            {
                DrawDev();
                if (!diagnostics || !diagnostics.gameObject.activeSelf || bridge.prediction == null) return;
                Position(predicted, bridge.prediction.Position, 0);
                Position(confirmed, bridge.prediction.ConfirmedPosition, -5);
                // Tracker height varies with objectives and its HUD has a separate scale.
                var card = bridge.sharedHud ? bridge.sharedHud.TrackerCard : null;
                float top = 84f;
                if (card && card.gameObject.activeInHierarchy)
                {
                    var bottom = canvas.InverseTransformPoint(card.TransformPoint(card.rect.min));
                    top = canvas.rect.yMax - bottom.y + 6f;
                }
                top = Mathf.Min(top, Mathf.Max(0, canvas.rect.height - 274));
                diagnostics.anchoredPosition = new Vector2(-170, -top - diagnostics.rect.height * .5f);
                float dt = Time.unscaledTime - lastReading;
                if (dt < .5f) return;
                developer.text = "DEV  ·  Xanh dự đoán  /  Vàng server\n" + bridge.combat.DeveloperInfo +
                    $"\n{NearbyInfo()}\n" + lastDecision;
                readings.text = $"{(Time.frameCount - lastFrame) / dt:F0} FPS  ·  {bridge.network.TimeManager.RoundTripTime} ms  ·  {bridge.peers.Count} người khác\n" + Snapshot();
                lastReading = Time.unscaledTime;
                lastFrame = Time.frameCount;
            }

            void OpenReport()
            {
                if (Open || modal || showDeath || bridge.hud.Inspecting || Editing || chat && chat.gameObject.activeSelf) return;
                bridge.combat.StopHunt();
                if (!reportEditor)
                {
                    reportEditor = CreateRect("ReportEditor", canvas);
                    Stretch(reportEditor);
                    reportEditor.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .6f);
                    var box = Panel(reportEditor, "Report", 650, 420);
                    Label(box, "Báo lỗi  ·  Trò chơi vẫn tiếp diễn", 0, 177, 610, 36, 20, TextGold);
                    preview = Label(box, "", 0, 80, 590, 146, 15, Color.white);
                    preview.richText = false;
                    notes = CreateInputField("Steps", box, Zone.theme, "Bạn vừa làm gì? Không nhập mật khẩu.", 568, 42, 15);
                    notes.characterLimit = 300;
                    notes.richText = notes.textComponent.richText = false;
                    ((RectTransform)notes.transform).anchoredPosition = new Vector2(0, -23);
                    reportStatus = Label(box, "", 0, -91, 592, 76, 14, TextGold);
                    reportStatus.richText = false;
                    Btn(box, "Lưu trên máy", -193, -163, 176, () => SaveReport(false));
                    Btn(box, "Lưu và gửi mã", 0, -163, 185, () => SaveReport(true));
                    Btn(box, "Đóng [Esc]", 193, -163, 176, CloseReport);
                }
                reportEditor.SetAsLastSibling();
                reportEditor.gameObject.SetActive(true);
                preview.text = DateTime.UtcNow.ToString("O") + "  ·  " + bridge.network.TimeManager.RoundTripTime + " ms\n" + Snapshot();
                reportStatus.text = "Mô tả ở lại trên máy. Gửi mã để đánh dấu nhân vật, vùng và tick. Máy chủ demo giữ thêm 10 giây di chuyển gần nhất khi nhận mã.";
                reportId = Guid.NewGuid().ToString("N");
                notes.text = "";
                notes.ActivateInputField();
            }

            void CloseReport()
            {
                notes.DeactivateInputField();
                reportEditor.gameObject.SetActive(false);
                closedFrame = Time.frameCount;
            }

            void SaveReport(bool sendMarker)
            {
                try
                {
                    var directory = Directory.CreateDirectory(Path.Combine(Application.persistentDataPath, "Reports"));
                    File.WriteAllText(Path.Combine(directory.FullName, reportId + ".txt"),
                        reportId + "\n" + preview.text + "\n" + notes.text);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    reportStatus.text = "Không ghi được tệp. Kiểm tra quyền ghi và dung lượng trống.";
                    return;
                }
                string status = "Đã lưu trên máy.";
                if (sendMarker && bridge.IsConnected && Time.realtimeSinceStartup >= nextReport)
                {
                    bridge.network.ClientManager.Broadcast(new DiagnosticMarker { epoch = bridge.epoch, id = reportId });
                    nextReport = Time.realtimeSinceStartup + 10;
                    status = "Đã lưu và yêu cầu máy chủ đánh dấu.";
                }
                else if (sendMarker) status = "Đã lưu. Chờ kết nối và thử gửi lại sau 10 giây.";
                reportStatus.text = status + "\nReports/" + reportId + ".txt";
            }
        }
    }
}
