#if UNITY_EDITOR
using System;
using System.Collections;
using HuyenLo.Probes.Online;
using HuyenLo.Probes.Profile;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class OnlineStartMenuTests
    {
        private sealed class RecordingBridge : IOnlineRuntimeBridge
        {
            public bool IsConnected => false;
            public bool IsDedicatedServer => false;
            public bool IsConnectionActive { get; private set; }
            public int Starts { get; private set; }
            public OnlineTicketResponse Ticket { get; private set; }
            public OnlineCharacterSummary Character { get; private set; }

            public bool TryStartConnection(OnlineTicketResponse ticket, OnlineCharacterSummary character, out string error)
            {
                Ticket = ticket;
                Character = character;
                IsConnectionActive = true;
                Starts++;
                error = null;
                return true;
            }

            public void Disconnect() => IsConnectionActive = false;
        }

        private static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

        private static IEnumerator WaitForRequest(ArenaStartMenuWindow menu)
        {
            var group = menu.GetComponent<CanvasGroup>();
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!group.interactable && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(group.interactable, "The menu did not recover after the HTTP request.");
            yield return null;
        }

        [UnityTest, Explicit("Creates a temporary account. Run only with an isolated local API and PostgreSQL.")]
        public IEnumerator RegisterCreateSelectAndRequestTicketWithoutAssumingAdmission()
        {
            Assert.AreEqual(OnlineConfig.DefaultApiUrl, OnlineConfig.ApiBaseUrl);
            Assert.IsFalse(OnlineConfig.ForceOfflineCli || OnlineConfig.ForceOnlineCli);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var ui = UnityEngine.Object.FindAnyObjectByType<ArenaUiRouter>();
            var session = OnlineRuntimeRegistry.ActiveSession;
            var bridge = new RecordingBridge();
            Assert.IsNull(OnlineRuntimeRegistry.Bridge);
            OfflineProfileStore.BeginIsolatedTest();
            OnlineRuntimeRegistry.RegisterBridge(bridge);
            try
            {
                ui.OpenStartMenu();
                var menu = ui.StartMenuWindow;
                // The test runner defaults to offline. Exercise the normal toggle without changing saved preferences.
                menu.transform.Find("ModeSwitchBtn").GetComponent<Button>().onClick.Invoke();
                Assert.IsTrue(session.isOnlineMode);
                string suffix = Guid.NewGuid().ToString("N").Substring(0, 10);
                Click("OpenRegisterBtn");
                GameObject.Find("UsernameField").GetComponent<TMP_InputField>().text = "test" + suffix;
                GameObject.Find("PasswordField").GetComponent<TMP_InputField>().text = suffix;
                Click("AuthSubmitBtn");
                yield return WaitForRequest(menu);
                Assert.AreEqual(ArenaStartMenuWindow.ScreenMode.CreateCharacter, menu.CurrentMode);

                for (int head = 0; head < 3; head++)
                {
                    if (head != 0) Click("AddCharacterBtn");
                    GameObject.Find("CharacterNameField").GetComponent<TMP_InputField>().text = "NV" + head + suffix;
                    Click("Hair_" + head);
                    Click("StartAdventureBtn");
                    Click("StartAdventureBtn");
                    yield return WaitForRequest(menu);
                    Assert.AreEqual(ArenaStartMenuWindow.ScreenMode.SelectCharacter, menu.CurrentMode);
                    Assert.AreEqual(head + 1, session.characters.Count);
                    Assert.AreEqual(head, session.selectedCharacter.headIndex);
                    Assert.IsNull(session.activeTicket);
                }

                Click("PreviousCharacterBtn");
                long selected = session.selectedCharacter.characterId;
                Assert.AreEqual(1, session.selectedCharacter.headIndex);
                Click("SelectExitBtn");
                session.accessToken = "expired";
                // Both requests hit a 401. Only one can rotate the single-use refresh token.
                var roster = session.AuthorizedAsync(token => OnlineBackendClient.ListCharactersAsync(token, session.apiBaseUrl));
                Click("ContinueBtn");
                yield return WaitForRequest(menu);
                float deadline = Time.realtimeSinceStartup + 20f;
                while (!roster.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.IsTrue(roster.IsCompleted && roster.Result.ok);
                Assert.AreEqual(ArenaStartMenuWindow.ScreenMode.SelectCharacter, menu.CurrentMode);
                Assert.AreEqual(selected, session.selectedCharacter.characterId);
                Assert.AreEqual(1, session.selectedCharacter.headIndex);
                Click("EnterWorldBtn");
                Click("EnterWorldBtn");
                yield return WaitForRequest(menu);
                Assert.AreEqual(1, bridge.Starts);
                Assert.AreEqual(selected, bridge.Character.characterId);
                Assert.AreEqual(1, bridge.Character.headIndex);
                Assert.IsTrue(bridge.Ticket.IsValidFor(selected, DateTimeOffset.UtcNow, out var expiry));
                Assert.LessOrEqual((expiry - DateTimeOffset.UtcNow).TotalSeconds, 61);
                Assert.IsTrue(ui.IsStartMenuOpen);
                Assert.AreEqual(ArenaStartMenuWindow.ScreenMode.SelectCharacter, menu.CurrentMode);
                Click("SelectExitBtn");
                Assert.IsFalse(bridge.IsConnectionActive);
                Assert.IsNull(session.activeTicket);
                session.accessToken = "expired";
                session.refreshToken = "revoked";
                Click("ContinueBtn");
                yield return WaitForRequest(menu);
                Assert.AreEqual(ArenaStartMenuWindow.ScreenMode.Login, menu.CurrentMode);
                Assert.IsEmpty(session.characters);
                Assert.IsNull(OfflineProfileStore.GetLastAccount());
            }
            finally
            {
                OnlineRuntimeRegistry.UnregisterBridge(bridge);
                session.Clear();
                OfflineProfileStore.EndIsolatedTest();
            }
        }
    }
}
#endif
