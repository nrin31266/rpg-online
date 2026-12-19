using HuyenLo.Probes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain.Tests
{
    public sealed class AudioPreferencesTests
    {
        private string key;
        private float previousVolume;

        [SetUp]
        public void Prepare()
        {
            previousVolume = AudioListener.volume;
            key = AudioPreferences.BeginIsolatedTest();
        }

        [TearDown]
        public void Restore()
        {
            AudioPreferences.EndIsolatedTest();
            AudioListener.volume = previousVolume;
        }

        [Test]
        public void FirstLaunchUsesFullVolumeWithoutWritingASetting()
        {
            AudioListener.volume = 0f;
            AudioPreferences.ApplySavedVolume();
            Assert.AreEqual(1f, AudioPreferences.MasterVolume);
            Assert.AreEqual(1f, AudioListener.volume);
            Assert.False(AudioPreferences.IsMuted);
            Assert.False(PlayerPrefs.HasKey(key));
            Assert.False(PlayerPrefs.HasKey(key + "_muted"));
        }

        [TestCase(0f)]
        [TestCase(.4f)]
        [TestCase(.7f)]
        public void MuteSurvivesListenerRecreationAndUnmuteRestoresTheChosenLevel(float selection)
        {
            AudioPreferences.SetMasterVolume(selection);
            AudioPreferences.SetMuted(true);
            Assert.True(AudioPreferences.IsMuted);
            Assert.AreEqual(selection, AudioPreferences.MasterVolume);
            Assert.AreEqual(0f, AudioListener.volume);

            AudioListener.volume = 1f;
            AudioPreferences.ApplySavedVolume();
            Assert.AreEqual(0f, AudioListener.volume);
            Assert.AreEqual(1, PlayerPrefs.GetInt(key + "_muted"));

            AudioPreferences.SetMuted(false);
            Assert.False(AudioPreferences.IsMuted);
            Assert.AreEqual(selection, AudioListener.volume);
        }

        [Test]
        public void ChoosingAVolumeExplicitlyUnmutes()
        {
            AudioPreferences.SetMuted(true);
            AudioPreferences.SetMasterVolume(.7f);
            Assert.False(AudioPreferences.IsMuted);
            Assert.AreEqual(.7f, AudioListener.volume);
            AudioListener.volume = 0f;
            AudioPreferences.ApplySavedVolume();
            Assert.AreEqual(.7f, AudioListener.volume);
        }

        [TestCase(0f)]
        [TestCase(.4f)]
        [TestCase(.7f)]
        [TestCase(1f)]
        public void SavedSelectionSurvivesAChangedRuntimeListener(float selection)
        {
            AudioPreferences.SetMasterVolume(selection);
            Assert.AreEqual(selection, PlayerPrefs.GetFloat(key));
            Assert.AreEqual(selection, AudioListener.volume);

            AudioListener.volume = .25f;
            AudioPreferences.ApplySavedVolume();
            Assert.AreEqual(selection, AudioPreferences.MasterVolume);
            Assert.AreEqual(selection, AudioListener.volume);
        }

        [Test]
        public void ResetUnmutesAtFullVolumeAndPreservesOtherPreferences()
        {
            string otherKey = key + "_unrelated";
            try
            {
                PlayerPrefs.SetString(otherKey, "keep");
                AudioPreferences.SetMasterVolume(.4f);
                AudioPreferences.SetMuted(true);
                AudioPreferences.ResetToDefaults();

                Assert.AreEqual(1f, AudioPreferences.MasterVolume);
                Assert.AreEqual(1f, AudioListener.volume);
                Assert.False(AudioPreferences.IsMuted);
                Assert.False(PlayerPrefs.HasKey(key));
                Assert.False(PlayerPrefs.HasKey(key + "_muted"));
                Assert.AreEqual("keep", PlayerPrefs.GetString(otherKey));

                AudioListener.volume = 0f;
                AudioPreferences.ApplySavedVolume();
                Assert.AreEqual(1f, AudioListener.volume);
            }
            finally
            {
                PlayerPrefs.DeleteKey(otherKey);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ResetOnAFreshDeviceKeepsDefaultsWithoutCreatingSettings()
        {
            AudioListener.volume = .25f;
            AudioPreferences.ResetToDefaults();
            AudioPreferences.ResetToDefaults();
            Assert.AreEqual(1f, AudioListener.volume);
            Assert.False(AudioPreferences.IsMuted);
            Assert.False(PlayerPrefs.HasKey(key));
            Assert.False(PlayerPrefs.HasKey(key + "_muted"));
        }

        [TestCase(-.2f, 0f)]
        [TestCase(1.2f, 1f)]
        public void OutOfRangeSettingsCannotReachTheListener(float saved, float expected)
        {
            PlayerPrefs.SetFloat(key, saved);
            AudioPreferences.ApplySavedVolume();
            Assert.AreEqual(expected, AudioListener.volume);
        }

        [Test]
        public void NonFiniteSettingsFallBackToAUsableVolume()
        {
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            {
                PlayerPrefs.SetFloat(key, invalid);
                AudioPreferences.ApplySavedVolume();
                Assert.AreEqual(AudioPreferences.DefaultMasterVolume, AudioListener.volume);
                AudioPreferences.SetMasterVolume(invalid);
                Assert.AreEqual(AudioPreferences.DefaultMasterVolume, PlayerPrefs.GetFloat(key));
            }
        }
    }
}
