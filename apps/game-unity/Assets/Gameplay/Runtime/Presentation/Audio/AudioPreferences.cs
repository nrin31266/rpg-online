using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    // Device-local presentation preference, shared by Offline and Online.
    // Keep per-source mix gains in ArenaAudioPresenter; apply master volume once.
    public static class AudioPreferences
    {
        public const float DefaultMasterVolume = 1f;
        private const string MasterVolumeKey = "huyenlo_audio_master_volume_v1";

#if UNITY_EDITOR
        private static string testKey;
        private static string PrefsKey => testKey ?? MasterVolumeKey;

        public static string BeginIsolatedTest()
        {
            if (testKey != null)
                throw new System.InvalidOperationException("Audio preference test already active.");
            testKey = MasterVolumeKey + "_test_" + System.Guid.NewGuid().ToString("N");
            return testKey;
        }

        public static void EndIsolatedTest()
        {
            if (testKey == null) return;
            PlayerPrefs.DeleteKey(testKey);
            PlayerPrefs.Save();
            testKey = null;
        }
#else
        private const string PrefsKey = MasterVolumeKey;
#endif

        public static float MasterVolume => Normalize(PlayerPrefs.GetFloat(PrefsKey, DefaultMasterVolume));

        public static void SetMasterVolume(float value)
        {
            float volume = Normalize(value);
            PlayerPrefs.SetFloat(PrefsKey, volume);
            // Settings use discrete buttons, so persist only on an explicit change.
            PlayerPrefs.Save();
            AudioListener.volume = volume;
        }

#if !UNITY_SERVER
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
#endif
        public static void ApplySavedVolume()
        {
#if !UNITY_SERVER
            AudioListener.volume = MasterVolume;
#endif
        }

        private static float Normalize(float value) =>
            float.IsNaN(value) || float.IsInfinity(value) ? DefaultMasterVolume : Mathf.Clamp01(value);
    }
}
