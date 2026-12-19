#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HuyenLo.ProbeTests
{
    public sealed class AudioPreferencesPlayModeTests
    {
        private float previousVolume;
        private GameObject onlineHost;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            previousVolume = AudioListener.volume;
            AudioPreferences.BeginIsolatedTest();
            AudioPreferences.SetMasterVolume(.4f);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Gameplay/Scenes/CombatArena.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            if (onlineHost) Object.Destroy(onlineHost);
            yield return null;
            AudioPreferences.EndIsolatedTest();
            AudioListener.volume = previousVolume;
        }

        private static Button VolumePill(ArenaUiRouter router, string label)
        {
            var row = router.GetComponentsInChildren<TMP_Text>()
                .Single(text => text.text == "Âm lượng").transform.parent;
            return row.GetComponentsInChildren<Button>()
                .Single(button => button.GetComponentInChildren<TMP_Text>().text == label);
        }

        [UnityTest]
        public IEnumerator MuteSurvivesClosingSettingsAndCreatingOnlineAudioWithoutLosingVolume()
        {
            var router = Object.FindAnyObjectByType<ArenaUiRouter>();
            var bank = Object.FindAnyObjectByType<ArenaAudioPresenter>();
            router.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            router.GetComponentsInChildren<Button>().Single(button => button.name == "ToggleAudioMute").onClick.Invoke();
            yield return null;
            Assert.True(AudioPreferences.IsMuted);
            Assert.AreEqual(.4f, AudioPreferences.MasterVolume);
            Assert.AreEqual(0f, AudioListener.volume);

            router.CloseAllModals();
            yield return null;
            onlineHost = new GameObject("MutedOnlineAudioTest");
            onlineHost.AddComponent<ArenaAudioPresenter>().UseOnlineBank(bank);
            Assert.AreEqual(0f, AudioListener.volume);

            router.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            router.GetComponentsInChildren<Button>().Single(button => button.name == "ToggleAudioMute").onClick.Invoke();
            yield return null;
            Assert.False(AudioPreferences.IsMuted);
            Assert.AreEqual(.4f, AudioListener.volume);
        }

        [UnityTest]
        public IEnumerator ResetButtonRestoresAudibleDefaultsAndRefreshesTheSelectedLevel()
        {
            var router = Object.FindAnyObjectByType<ArenaUiRouter>();
            var bank = Object.FindAnyObjectByType<ArenaAudioPresenter>();
            float sourceGain = bank.MasterVolume;
            AudioPreferences.SetMuted(true);
            router.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            var row = router.GetComponentsInChildren<TMP_Text>()
                .Single(text => text.text == "Khôi phục âm thanh").transform.parent;
            row.GetComponentsInChildren<Button>().Single().onClick.Invoke();
            yield return null;

            Assert.False(AudioPreferences.IsMuted);
            Assert.AreEqual(1f, AudioListener.volume);
            Assert.AreEqual(sourceGain, bank.MasterVolume);
            Assert.AreEqual(ArenaUiStyle.TextGold, VolumePill(router, "100%").GetComponentInChildren<TMP_Text>().color);

            router.CloseAllModals();
            yield return null;
            router.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            Assert.AreEqual(1f, AudioPreferences.MasterVolume);
            Assert.AreEqual(ArenaUiStyle.TextGold, VolumePill(router, "100%").GetComponentInChildren<TMP_Text>().color);
        }

        [UnityTest]
        public IEnumerator SelectionSurvivesSettingsRecreationAndOnlineAudioCreation()
        {
            var router = Object.FindAnyObjectByType<ArenaUiRouter>();
            var bank = Object.FindAnyObjectByType<ArenaAudioPresenter>();
            Assert.IsNotNull(router);
            Assert.IsNotNull(bank);
            float sourceGain = bank.MasterVolume;

            router.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            Assert.AreEqual(ArenaUiStyle.TextGold, VolumePill(router, "40%").GetComponentInChildren<TMP_Text>().color);
            Assert.AreEqual(.4f, AudioListener.volume);

            VolumePill(router, "70%").onClick.Invoke();
            yield return null;
            Assert.AreEqual(.7f, AudioPreferences.MasterVolume);
            Assert.AreEqual(.7f, AudioListener.volume);
            Assert.AreEqual(sourceGain, bank.MasterVolume, "Master preference must not also attenuate the source bank.");

            router.CloseAllModals();
            yield return null;
            router.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            Assert.AreEqual(ArenaUiStyle.TextGold, VolumePill(router, "70%").GetComponentInChildren<TMP_Text>().color);
            Assert.AreEqual(ArenaUiStyle.TextMuted, VolumePill(router, "40%").GetComponentInChildren<TMP_Text>().color);

            onlineHost = new GameObject("OnlineAudioPreferencesTest");
            var online = onlineHost.AddComponent<ArenaAudioPresenter>();
            online.UseOnlineBank(bank);
            Assert.AreEqual(sourceGain, online.MasterVolume);
            Assert.AreEqual(.7f, AudioListener.volume);

            AudioPreferences.SetMasterVolume(0f);
            AudioListener.volume = 1f;
            AudioPreferences.ApplySavedVolume();
            Assert.AreEqual(0f, AudioListener.volume);
        }
    }
}
#endif
