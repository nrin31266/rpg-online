#if UNITY_EDITOR
using System.Collections;
using System.Linq;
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
    public sealed class DesktopDisplayOptionsTests
    {
        [Test]
        public void ModeToggleRestoresManualWindowButFitsAfterMonitorChange()
        {
            var window = new Vector2Int(1293, 812);
            var desktop = new Vector2Int(1920, 1080);
            Assert.AreEqual(window, DesktopDisplayOptions.Restore(window, desktop, false));
            Assert.AreEqual(desktop, DesktopDisplayOptions.Restore(default, desktop, true));
            var smaller = new Vector2Int(1250, 640);
            Assert.AreEqual(new Vector2Int(960, 540), DesktopDisplayOptions.Restore(window, smaller, false));
            Assert.AreEqual(smaller, DesktopDisplayOptions.Restore(desktop, smaller, true));
        }

        [Test]
        public void WindowStepsWorkAfterManualResizeAndStayInWorkArea()
        {
            var bounds = new Vector2Int(1340, 728);
            var custom = new Vector2Int(1010, 635);
            var max = new Vector2Int(1280, 720);
            var min = new Vector2Int(800, 450);
            Assert.AreEqual(max, DesktopDisplayOptions.Step(custom, bounds, false, true));
            Assert.AreEqual(new Vector2Int(960, 540), DesktopDisplayOptions.Step(custom, bounds, false, false));
            Assert.AreEqual(max, DesktopDisplayOptions.Step(max, bounds, false, true));
            Assert.AreEqual(min, DesktopDisplayOptions.Step(min, bounds, false, false));
        }

        [TestCase(1366, 768, 1280, 720)]
        [TestCase(2560, 1080, 1920, 1080)]
        [TestCase(1440, 900, 1280, 720)]
        public void FullscreenCanAlwaysReturnToNativeSize(int width, int height, int lowerWidth, int lowerHeight)
        {
            var native = new Vector2Int(width, height);
            var lower = new Vector2Int(lowerWidth, lowerHeight);
            Assert.AreEqual(lower, DesktopDisplayOptions.Step(native, native, true, false));
            Assert.AreEqual(native, DesktopDisplayOptions.Step(lower, native, true, true));
            Assert.AreEqual(native, DesktopDisplayOptions.Step(native, native, true, true));
        }

        [UnityTest]
        public IEnumerator BothSettingsLayoutsShowCurrentResolutionAndNonOverlappingControls()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Gameplay/Scenes/CombatArena.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Object.FindAnyObjectByType<HuyenLo.Probes.Simulation.ArenaMockZoneManager>()?.EnterSandboxMode();
            yield return null;
            var router = Object.FindAnyObjectByType<ArenaUiRouter>();
            var scaler = router.GetComponentInParent<CanvasScaler>();
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
            router.OpenUtility(UtilityPopoverKind.Settings);
            var offline = router.GetComponentInChildren<DesktopDisplayOptions>();
            Assert.IsNotNull(offline);
            var online = DesktopDisplayOptions.Create(scaler.transform, router.Theme, false);
            try
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                foreach (var row in new[] { (RectTransform)offline.transform, online })
                {
                    Assert.AreEqual(4, row.GetComponentsInChildren<Button>().Length);
                    Assert.AreEqual($"{Screen.width} × {Screen.height}",
                        row.GetComponentsInChildren<TMP_Text>().Single(t => t.name == "Resolution").text);
                    float right = row.rect.xMin;
                    foreach (RectTransform child in row)
                    {
                        float left = row.InverseTransformPoint(child.TransformPoint(child.rect.min)).x;
                        Assert.GreaterOrEqual(left, right - .01f, child.name);
                        right = row.InverseTransformPoint(child.TransformPoint(child.rect.max)).x;
                    }
                    Assert.LessOrEqual(right, row.rect.xMax + .01f);
                }
            }
            finally
            {
                Object.Destroy(online.gameObject);
                router.CloseTopModal();
            }
        }
    }
}
#endif
