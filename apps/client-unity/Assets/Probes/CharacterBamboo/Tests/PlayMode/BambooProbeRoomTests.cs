#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HuyenLo.Probes;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HuyenLo.ProbeTests
{
    public sealed class BambooProbeRoomTests
    {
        private InputSettings.BackgroundBehavior originalInputBackground;
        private bool originalBackground;
        private Scene scene;
        private BambooProbeMotor motor;
        private BambooProbeInput input;
        private Camera camera;
        private Keyboard keyboard;
        private bool focus;
        private float initialRunSpeed;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            originalInputBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            originalBackground = Application.runInBackground; Application.runInBackground = true;
            var load = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Probes/CharacterBamboo/CharacterBambooMovement.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return load;
            scene = SceneManager.GetSceneByPath("Assets/Probes/CharacterBamboo/CharacterBambooMovement.unity");
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent<BambooProbeMotor>(out var found)) motor = found;
                if (root.TryGetComponent<Camera>(out var foundCamera)) camera = foundCamera;
            }
            initialRunSpeed = motor.DebugRunSpeed; motor.DebugRunSpeed = 1;
            var combat = motor.GetComponent<BambooProbeCombatSession>();
            if (combat != null) combat.CombatEnabled = false;
            input = motor.GetComponent<BambooProbeInput>();
            input.enabled = false;
            input.SendMessage("OnApplicationFocus", true);
            yield return Frames(12);
        }

        private IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return new WaitForFixedUpdate();
        }

        [UnityTest] public IEnumerator DefaultRunSpeedIsOnePointFiveWithoutChangingJumpSettings()
        {
            Assert.That(initialRunSpeed, Is.EqualTo(1.5f));
            motor.DebugRunSpeed=initialRunSpeed;
            motor.SubmitIntent(1,false,false,false,false); yield return Frames(8);
            Assert.That(motor.Velocity.x, Is.EqualTo(6.75f).Within(.02f));
        }

        [UnityTest] public IEnumerator BothRoomsStartSupportedOnFirstRenderedFrame()
        {
            foreach (string name in new[] { "CharacterBambooMovement", "CharacterMajoCombat" })
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Probes/CharacterBamboo/" + name + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
                scene = SceneManager.GetActiveScene();
                motor = Object.FindAnyObjectByType<BambooProbeMotor>();
                input = motor.GetComponent<BambooProbeInput>(); input.enabled = false;
                yield return null;
                float y = motor.Position.y;
                Assert.That(motor.Grounded, Is.True, name + " first rendered frame");
                Assert.That(motor.GetComponent<BambooProbeVisual>().Phase, Is.EqualTo("Idle"));
                Assert.That(motor.Velocity.y, Is.GreaterThan(-.6f));
                yield return Frames(8);
                Assert.That(motor.Position.y, Is.EqualTo(y).Within(.02f), name + " must not visibly fall into place");
            }
        }

        [UnityTest] public IEnumerator WaterIdleFallsToTheRealBottomAndOnlyJumpingRestoresSurfaceRunning()
        {
            foreach(string name in new[]{"CharacterBambooMovement","CharacterMajoCombat"})
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Probes/CharacterBamboo/"+name+".unity",new LoadSceneParameters(LoadSceneMode.Single));
                yield return null; scene=SceneManager.GetActiveScene();
                motor=Object.FindAnyObjectByType<BambooProbeMotor>();
                input=motor.GetComponent<BambooProbeInput>(); input.enabled=false;
                motor.GetComponent<BambooProbeCombatSession>().CombatEnabled=false; motor.DebugRunSpeed=1;
                float x=name=="CharacterBambooMovement"?21.5f:19;
                float top=name=="CharacterBambooMovement"?3:2.25f;
                Assert.That(motor.PlaceOnGround(new Vector2(x,top)), Is.True);
                float surface=motor.Position.y;
                yield return Frames(25);
                Assert.That(motor.Grounded, Is.True); Assert.That(motor.Position.y, Is.LessThan(surface-.3f));
                float bottom=motor.Position.y;
                yield return Frames(30); Assert.That(motor.Position.y, Is.EqualTo(bottom).Within(.025f));
                Assert.That(motor.transform.Find("VisualRoot").localPosition, Is.EqualTo(Vector3.zero));
                motor.SubmitIntent(1,false,false,false,false); yield return Frames(10);
                Assert.That(motor.Position.y, Is.EqualTo(bottom).Within(.025f), "Walking underwater must not snap to the surface");
                Assert.That(motor.Velocity.x, Is.EqualTo(2.25f).Within(.02f));
                motor.ClearInput(); motor.PlaceOnGround(new Vector2(x,top));
                motor.SubmitIntent(1,false,false,false,false); yield return Frames(10);
                Assert.That(motor.Position.y, Is.EqualTo(surface).Within(.025f), "Running preserves the surface plane");
                motor.ClearInput(); yield return Frames(25);
                Assert.That(motor.Position.y, Is.LessThan(surface-.3f));
                motor.SubmitIntent(0,true,true,false,false); yield return Frames(12);
                Assert.That(motor.Position.y, Is.GreaterThan(surface+.4f));
                Assert.That(motor.Grounded, Is.False);
                motor.ResetProbe(); yield return Frames(2);
                Assert.That(motor.Grounded, Is.True);
            }
        }

        [UnityTest] public IEnumerator BambooBanditPocketsHaveCompleteEffectsAndSupportedWallFreeRoutes()
        {
            var combat=motor.GetComponent<BambooProbeCombatSession>(); combat.enabled=false;
            Assert.That(combat.Mobs.Length, Is.EqualTo(6));
            Assert.That(combat.Mobs.GroupBy(m=>m.spawnGroup).Select(g=>g.Count()).OrderBy(n=>n).ToArray(), Is.EqualTo(new[]{1,1,2,2}));
            foreach(var m in combat.Mobs)
            {
                Assert.That(m.view.Definition.id, Is.EqualTo("nso-reference-222"));
                var binding=new SerializedObject(m.view);
                Assert.That(binding.FindProperty("visualScale").floatValue, Is.EqualTo(.8f));
                Assert.That(binding.FindProperty("combatDefinition").objectReferenceValue, Is.Not.Null);
                foreach(string field in new[]{"rangedBodies","targetEffects"})
                {
                    var sprites=binding.FindProperty(field); Assert.That(sprites.arraySize, Is.EqualTo(15));
                    for(int i=0;i<15;i++) Assert.That(sprites.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null);
                }
                foreach(float height in new[]{.05f,.8f})
                    Assert.That(Physics2D.LinecastAll(new Vector2(m.walkX.x,m.home.y+height),new Vector2(m.walkX.y,m.home.y+height))
                        .Any(h=>!h.collider.isTrigger&&h.collider.GetComponent<BambooProbeSurface>()!=null), Is.False, m.spawnGroup+" crosses terrain");
                for(float x=m.walkX.x;x<=m.walkX.y;x+=.1f)
                    Assert.That(Physics2D.RaycastAll(new Vector2(x,m.home.y+.1f),Vector2.down,.2f)
                        .Any(h=>!h.collider.isTrigger&&h.normal.y>.5f&&h.collider.GetComponent<BambooProbeSurface>()!=null), Is.True, m.spawnGroup+" unsupported at "+x);
            }
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Probes/CharacterBamboo/Prefabs/NSO222_MobPreview.prefab");
            var source=new SerializedObject(prefab.GetComponent<BambooProbeMobPreview>());
            Assert.That(source.FindProperty("rangedBodies").arraySize, Is.EqualTo(15));
            Assert.That(source.FindProperty("targetEffects").arraySize, Is.EqualTo(15));
            Assert.That(source.FindProperty("combatDefinition").objectReferenceValue, Is.Not.Null);
            combat.CombatEnabled=true; combat.AIEnabled=true;
            motor.ResetProbe(new Vector2(2.5f,3.05f)); combat.ResetCombat();
            for(int i=0;i<600;i++) combat.Step(.02f);
            foreach(var m in combat.Mobs)
            {
                Assert.That(m.position.x, Is.InRange(m.walkX.x,m.walkX.y));
                Assert.That(m.position.y, Is.EqualTo(m.home.y));
                Assert.That(m.hp, Is.EqualTo(m.stats.hp));
            }
            yield return null;
        }

        [UnityTest] public IEnumerator AnimatedWaterSubmergesFeetSlowsOnlyContactAndPiersReachTheWater()
        {
            foreach (string name in new[] { "CharacterBambooMovement", "CharacterMajoCombat" })
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Probes/CharacterBamboo/" + name + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
                scene = SceneManager.GetActiveScene(); motor = Object.FindAnyObjectByType<BambooProbeMotor>();
                yield return null;
                input = motor.GetComponent<BambooProbeInput>(); input.enabled = false; motor.DebugRunSpeed=1;
                var combat = motor.GetComponent<BambooProbeCombatSession>(); combat.enabled = false;
                bool majo = name == "CharacterMajoCombat";
                var water = Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None).Single(t => t.name == "WaterAnimated");
                var waterCell = new Vector3Int(majo ? 25 : 28, majo ? 2 : 3, 0);
                var tile = water.GetTile<BambooProbeWaterTile>(waterCell);
                Assert.That(tile.frames.Length, Is.EqualTo(2));
                var rng = JsonUtility.ToJson(Random.state);
                var animation = new UnityEngine.Tilemaps.TileAnimationData();
                Assert.That(tile.GetTileAnimationData(waterCell,null,ref animation), Is.True);
                Assert.That(JsonUtility.ToJson(Random.state), Is.EqualTo(rng));
                for (int i = 0; i < 2; i++)
                {
                    var sprite = tile.frames[i];
                    Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(72,72)));
                    Assert.That(sprite.pixelsPerUnit, Is.EqualTo(96));
                }
                Assert.That(water.animationFrameRate, Is.EqualTo(7.5f));
                Assert.That(water.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>().sortingOrder, Is.EqualTo(160), "Water must cover submerged feet, below combat FX");
                Assert.That(water.GetComponent<Collider2D>(), Is.Null);
                float x = majo ? 19 : 21.5f, surface = majo ? 2.25f : 3;
                Assert.That(motor.PlaceOnGround(new Vector2(x,surface)), Is.True);
                yield return Frames(3);
                Assert.That(motor.Position.y, Is.EqualTo(surface - .375f).Within(.025f));
                motor.SubmitIntent(1,false,false,false,false); yield return Frames(7);
                Assert.That(motor.Velocity.x, Is.EqualTo(2.25f).Within(.02f));
                motor.SubmitIntent(1,true,true,false,false); yield return Frames(6);
                Assert.That(motor.Grounded, Is.False);
                Assert.That(motor.Velocity.x, Is.EqualTo(4.5f).Within(.02f));
                Assert.That(motor.Position.y, Is.GreaterThan(surface + .2f));
                motor.ClearInput();
                Assert.That(motor.PlaceOnGround(majo ? new Vector2(62,3.8f) : new Vector2(42,8.3f)), Is.True);
                motor.SubmitIntent(1,false,false,false,false); yield return Frames(7);
                Assert.That(motor.Grounded, Is.True);
                Assert.That(motor.Velocity.x, Is.EqualTo(4.5f).Within(.02f), "Bridge must not inherit water slowdown");
                if (majo)
                {
                    var terrain = Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None).Single(t=>t.name=="TerrainVisual");
                    foreach (int column in new[] {83,86,89,92})
                    {
                        Assert.That(terrain.GetTile(new Vector3Int(column,2,0)).name, Is.EqualTo("Tile_55"));
                        Assert.That(terrain.GetTile(new Vector3Int(column,3,0)).name, Is.EqualTo("Tile_101"));
                    }
                    Assert.That(terrain.GetTile(new Vector3Int(84,2,0)).name, Is.EqualTo("Tile_133"));
                }
                else
                {
                    Assert.That(combat.Mobs.Length, Is.EqualTo(6));
                    Assert.That(combat.Mobs[0].view.Definition.id, Is.EqualTo("nso-reference-222"));
                    combat.Mobs[0].view.ShowPose(0);
                    Assert.That(Mathf.Abs(combat.Mobs[0].view.Visual.transform.localScale.x), Is.EqualTo(.8f));
                }
                motor.ClearInput();
            }
        }

        [UnityTest]
        public IEnumerator HoldJumpReachesRealBridgeAndDropLandsOnMiddleLedge()
        {
            motor.ResetProbe(new Vector2(43.5f, 5.28f));
            yield return Frames(12);
            Assert.That(motor.Grounded, Is.True);
            motor.SubmitIntent(0, true, true, false, false);
            float apex = motor.transform.position.y;
            for (int i = 0; i < 65; i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, motor.transform.position.y);
            }
            TestContext.WriteLine("Bridge jump apex " + apex + ", extensions " + motor.ExtensionCount);
            Assert.That(motor.JumpCount, Is.EqualTo(1));
            Assert.That(motor.ExtensionCount, Is.EqualTo(1));
            Assert.That(motor.transform.position.y, Is.EqualTo(8.25f).Within(.04f), "Extended jump must reach the authored bridge");
            motor.SubmitIntent(0, false, false, true, true);
            yield return Frames(60);
            Assert.That(motor.transform.position.y, Is.EqualTo(5.25f).Within(.04f));
            Assert.That(motor.IgnoredSupport, Is.Null);
        }

        [UnityTest]
        public IEnumerator CameraShowsTraversalContextWithoutVelocityPrediction()
        {
            var cm = Object.FindAnyObjectByType<CinemachineCamera>();
            Assert.That(cm.Lens.OrthographicSize, Is.EqualTo(5.625f).Within(.001f));
            Assert.That(cm.GetComponent<CinemachinePositionComposer>().Lookahead.Enabled, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CameraLooksAheadByFacingAndTurnsWithoutSnapping()
        {
            motor.ResetProbe(new Vector2(30, 7.55f));
            var cm = Object.FindAnyObjectByType<CinemachineCamera>();
            cm.PreviousStateIsValid = false;
            yield return Frames(60);
            float rightView = camera.transform.position.x;
            float x = camera.WorldToViewportPoint(motor.transform.position).x;
            Assert.That(x, Is.EqualTo(1f / 3).Within(.04f));
            motor.SubmitIntent(-1, false, false, false, false);
            yield return Frames(1);
            motor.SubmitIntent(0, false, false, false, false);
            float previous = rightView;
            float largestStep = 0;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                largestStep = Mathf.Max(largestStep, Mathf.Abs(camera.transform.position.x - previous));
                previous = camera.transform.position.x;
            }
            TestContext.WriteLine("Turn maximum camera step per render frame: " + largestStep);
            Assert.That(largestStep, Is.LessThan(2f), "Turning must ease across the frame instead of snapping its full width");
            Assert.That(camera.transform.position.x, Is.LessThan(rightView - 5));
            Assert.That(camera.WorldToViewportPoint(motor.transform.position).x, Is.EqualTo(2f / 3).Within(.04f));
        }

        [UnityTest]
        public IEnumerator CameraKeepsShortHopStableAndRevealsExtendedJumpBeforeLanding()
        {
            motor.ResetProbe(new Vector2(43.5f, 5.28f));
            var cm = Object.FindAnyObjectByType<CinemachineCamera>();
            cm.PreviousStateIsValid = false;
            yield return Frames(25);
            float baseline = camera.transform.position.y;
            TestContext.WriteLine("Baseline camera " + baseline + ", root " + motor.transform.position + ", composer " + cm.GetComponent<CinemachinePositionComposer>().Composition.DeadZone.Size);
            motor.SubmitIntent(0, true, true, false, false);
            yield return Frames(2);
            motor.SubmitIntent(0, false, false, true, false);
            float drift = 0;
            for (int i = 0; i < 50; i++)
            {
                yield return new WaitForFixedUpdate();
                drift = Mathf.Max(drift, Mathf.Abs(camera.transform.position.y - baseline));
            }
            TestContext.WriteLine("Short-hop drift " + drift + ", final root " + motor.transform.position + ", camera " + camera.transform.position);
            Assert.That(drift, Is.LessThan(.6f), "Short hop should not bob the camera by a full unit");
            motor.ResetProbe(new Vector2(43.5f, 5.28f));
            cm.PreviousStateIsValid = false;
            yield return Frames(25);
            baseline = camera.transform.position.y;
            motor.SubmitIntent(0, true, true, false, false);
            bool revealedWhileAscending = false;
            for (int i = 0; i < 65; i++)
            {
                yield return new WaitForFixedUpdate();
                if (motor.Velocity.y > 0 && camera.transform.position.y > baseline + .2f) revealedWhileAscending = true;
                float viewY = camera.WorldToViewportPoint(motor.transform.position + Vector3.up * .7f).y;
                Assert.That(viewY, Is.InRange(.08f, .94f));
            }
            Assert.That(revealedWhileAscending, Is.True);
            TestContext.WriteLine("Short-hop camera drift: " + drift);
        }

        [UnityTest]
        public IEnumerator CameraFollowsLongFallBeforeLanding()
        {
            motor.ResetProbe(new Vector2(21.75f, 10.5f));
            var cm = Object.FindAnyObjectByType<CinemachineCamera>();
            cm.PreviousStateIsValid = false;
            yield return Frames(2);
            // Follow runs in LateUpdate on the interpolated root, after the physics wait.
            yield return null;
            float start = camera.transform.position.y;
            bool followedBeforeLanding = false;
            float lowestAirCamera = start;
            for (int i = 0; i < 50; i++)
            {
                yield return new WaitForFixedUpdate();
                if (!motor.Grounded && camera.transform.position.y < start - .25f) followedBeforeLanding = true;
                if (!motor.Grounded) lowestAirCamera = Mathf.Min(lowestAirCamera, camera.transform.position.y);
                float y = camera.WorldToViewportPoint(motor.transform.position + Vector3.up * .7f).y;
                Assert.That(y, Is.InRange(.05f, .96f));
            }
            TestContext.WriteLine("Fall camera start " + start + ", lowest airborne " + lowestAirCamera + ", final root " + motor.transform.position);
            Assert.That(followedBeforeLanding, Is.True);
            yield return Frames(8); // Idle now falls through the water plane onto the real bottom.
            Assert.That(motor.Grounded, Is.True);
        }

        [UnityTest]
        public IEnumerator RealInputAdapterUsesOnlyArrowsAndClearsOnFocusLoss()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            input.enabled = true;
            input.SendMessage("OnApplicationFocus", true);
            focus = true;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A, Key.D, Key.Space));
            yield return null;
            yield return Frames(4);
            Assert.That(motor.Velocity.x, Is.EqualTo(0).Within(.001f));
            Assert.That(motor.JumpCount, Is.Zero);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
            yield return null;
            yield return Frames(6);
            Assert.That(motor.Velocity.x, Is.GreaterThan(0));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return Frames(15);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
            yield return null;
            yield return Frames(3);
            Assert.That(motor.JumpCount, Is.EqualTo(1));
            input.SendMessage("OnApplicationFocus", false);
            yield return Frames(20);
            Assert.That(motor.ExtensionCount, Is.Zero);
            Assert.That(motor.ExtensionWindowOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator DevPanelAllowsWorldInputAndResetRestoresDefaults()
        {
            var tools = motor.GetComponent<BambooProbeDebugTools>();
            var visual = motor.GetComponent<BambooProbeVisual>();
            keyboard = InputSystem.AddDevice<Keyboard>();
            input.enabled = true;
            input.SendMessage("OnApplicationFocus", true);
            focus = true;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
            yield return null;
            yield return Frames(4);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow, Key.F1));
            yield return null;
            yield return Frames(2);
            Assert.That(tools.IsOpen, Is.True);
            Assert.That(motor.Velocity.x, Is.GreaterThan(0));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow, Key.UpArrow));
            yield return null;
            yield return Frames(20);
            Assert.That(motor.JumpCount, Is.EqualTo(1));
            Assert.That(motor.ExtensionCount, Is.EqualTo(1));
            Assert.That(motor.Velocity.x, Is.GreaterThan(0));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow, Key.Escape));
            yield return null;
            yield return Frames(2);
            Assert.That(tools.IsOpen, Is.False);
            Assert.That(motor.Velocity.x, Is.GreaterThan(0));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return Frames(4);
            visual.OutfitIndex = 3;
            visual.HeadIndex = 2;
            visual.UseBow = true;
            motor.DebugRunSpeed = 3;
            tools.TeleportToCheckpoint(4);
            yield return Frames(15);
            Assert.That(motor.transform.position.y, Is.EqualTo(8.25f).Within(.04f));
            tools.ResetAll();
            yield return Frames(15);
            Assert.That(visual.OutfitIndex, Is.Zero);
            Assert.That(visual.HeadIndex, Is.Zero);
            Assert.That(visual.UseBow, Is.False);
            Assert.That(motor.DebugRunSpeed, Is.EqualTo(1.5f));
            Assert.That(motor.transform.position.x, Is.EqualTo(2.5f).Within(.02f));
            Assert.That(motor.JumpCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator MobReferenceDefinitionsKeepSourcePosesAndAnchors()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Probes/CharacterBamboo/CharacterMajoCombat.unity", new LoadSceneParameters(LoadSceneMode.Single));
            scene = SceneManager.GetActiveScene();
            motor = Object.FindAnyObjectByType<BambooProbeMotor>();
            motor.GetComponent<BambooProbeCombatSession>().CombatEnabled = false;
            var mobs = Object.FindObjectsByType<BambooProbeMobPreview>(FindObjectsSortMode.None);
            Assert.That(mobs.Length, Is.EqualTo(11));
            var bandit = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Probes/CharacterBamboo/Prefabs/NSO222_MobPreview.prefab")).GetComponent<BambooProbeMobPreview>();
            mobs = mobs.Concat(new[] { bandit }).ToArray();
            foreach (var mob in mobs)
            {
                mob.enabled = false;
                var d = mob.Definition;
                bool wolf = d.id == "nso-reference-178";
                Assert.That(new[] {"nso-reference-178", "nso-reference-222"}, Does.Contain(d.id));
                Assert.That(d.poses.Length, Is.EqualTo(wolf ? 5 : 15));
                Assert.That(d.sampleSeconds, Is.EqualTo(.1f));
                Assert.That(d.reaction, Is.EqualTo(wolf ? 4 : 10));
                CollectionAssert.AreEqual(wolf ? new[] {0} : new[] {0, 1}, d.idle);
                CollectionAssert.AreEqual(wolf ? new[] {0, 1, 2, 3} : new[] {2,2,2,3,3,3,4,4,4,5,5,5,6,6,6,7,7,7,2,2,2,3,3,3,4,4,4,5,5,5,6,6,6,7,7,7}, d.move);
                CollectionAssert.AreEqual(wolf ? new[] {1,1,0,0} : new[] {8,8,9,9,11,11,12,12,13,13,14,14}, d.attack);
                Assert.That(mob.GetComponentsInChildren<Collider2D>().Length, Is.Zero);
                Assert.That(mob.GetComponentsInChildren<Rigidbody2D>().Length, Is.Zero);
                Assert.That(mob.transform.localScale, Is.EqualTo(Vector3.one));
                var root = mob.transform.position;
                var renderer = mob.GetComponentInChildren<SpriteRenderer>();
                for (int i = 0; i < d.poses.Length; i++)
                {
                    mob.ShowPose(i);
                    Assert.That(renderer.sprite, Is.SameAs(d.poses[i]));
                    Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(96));
                    Assert.That(renderer.sprite.pivot.x, Is.EqualTo(wolf ? 87 : 294).Within(.001f));
                    Assert.That(renderer.sprite.pivot.y, Is.EqualTo(wolf ? 12 : 42).Within(.001f));
                    Assert.That(mob.transform.position, Is.EqualTo(root));
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator MobPreviewPatrolFacingAndActionsStayPresentationOnly()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Probes/CharacterBamboo/CharacterMajoCombat.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; // Arrival Start must finish before the DEV teleport being tested.
            scene = SceneManager.GetActiveScene();
            motor = Object.FindAnyObjectByType<BambooProbeMotor>();
            motor.GetComponent<BambooProbeCombatSession>().CombatEnabled = false;
            motor.GetComponent<BambooProbeDebugTools>().TeleportToMobPreviews();
            yield return Frames(12);
            Assert.That(motor.transform.position.x, Is.EqualTo(27f).Within(.01f));
            Assert.That(motor.Grounded, Is.True);
            foreach (var mob in Object.FindObjectsByType<BambooProbeMobPreview>(FindObjectsSortMode.None))
            {
                mob.enabled = false;
                mob.ResetPreview();
                var d = mob.Definition;
                float scale = d.id == "nso-reference-222" ? .8f : 1;
                var root = mob.transform.position;
                var visual = mob.GetComponentInChildren<SpriteRenderer>().transform;
                mob.Sample(.25f);
                Assert.That(mob.CurrentPose, Is.EqualTo(d.move[2]));
                Assert.That(visual.localPosition.x, Is.EqualTo(.25f).Within(.001f));
                Assert.That(visual.localScale.x, Is.EqualTo(scale));
                mob.Sample(1.25f);
                Assert.That(visual.localScale.x, Is.EqualTo(-scale));
                mob.FaceLeft = true;
                mob.Sample(.25f);
                Assert.That(visual.localScale.x, Is.EqualTo(-scale));
                Assert.That(visual.localPosition.x, Is.EqualTo(-.25f).Within(.001f));
                mob.Mode = BambooProbeMobPreview.PreviewMode.Attack;
                mob.Sample(.21f);
                Assert.That(mob.CurrentPose, Is.EqualTo(d.attack[0]));
                Assert.That(visual.localPosition, Is.EqualTo(Vector3.zero));
                mob.Sample((d.attack.Length + 2) * .1f + .01f);
                Assert.That(d.idle, Does.Contain(mob.CurrentPose));
                mob.Mode = BambooProbeMobPreview.PreviewMode.Reaction;
                mob.Sample(10);
                Assert.That(mob.CurrentPose, Is.EqualTo(d.reaction));
                mob.ShowPose(d.poses.Length - 1);
                mob.Sample(20);
                Assert.That(mob.CurrentPose, Is.EqualTo(d.poses.Length - 1));
                mob.ResetPreview();
                Assert.That(mob.Mode, Is.EqualTo(BambooProbeMobPreview.PreviewMode.Move));
                Assert.That(mob.CurrentPose, Is.EqualTo(d.move[0]));
                Assert.That(mob.FaceLeft, Is.False);
                Assert.That(mob.transform.position, Is.EqualTo(root));
            }
            Assert.That(motor.JumpCount, Is.Zero);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FullMapSurfacesMatchReferenceFlags()
        {
            var root = GameObject.Find("NSOReferenceCollision").transform;
            var bytes = System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,
                "../../../art-source/references/nso/maps/layouts/005.bin")));
            bool header = (sbyte)bytes[0] + (sbyte)bytes[1] == 0;
            int offset = header ? 2 : 0;
            int key = header ? (sbyte)bytes[0] : 0;
            int width = bytes[offset] - key, height = bytes[offset + 1] - key;
            Assert.That(width, Is.EqualTo(80));
            Assert.That(height, Is.EqualTo(16));
            var topIds = new System.Collections.Generic.HashSet<int> { 1,2,3,4,5,6,7,36,37,54,91,92,93,94,73,74,97,98,116,117,118,120,61 };
            var leftIds = new System.Collections.Generic.HashSet<int> { 37,38,61 };
            var rightIds = new System.Collections.Generic.HashSet<int> { 36,39,61 };
            for (int row = 0; row < height; row++) for (int x = 0; x < width; x++)
            {
                int id = bytes[offset + 2 + row * width + x] - key;
                float y = (height - row) * .75f;
                bool top = HasSurface(root, new Vector2((x + .5f) * .75f, y + .08f), Vector2.down, "Top_") ||
                           HasSurface(root, new Vector2((x + .5f) * .75f, y + .08f), Vector2.down, "Bridge_");
                Assert.That(top, Is.EqualTo(topIds.Contains(id)), "Top cell " + x + "," + row + " tile " + id);
                bool left = HasSurface(root, new Vector2(x * .75f - .08f, y - .375f), Vector2.right, "Left_");
                bool right = HasSurface(root, new Vector2((x + 1) * .75f + .08f, y - .375f), Vector2.left, "Right_");
                Assert.That(left, Is.EqualTo(leftIds.Contains(id)), "Left cell " + x + "," + row);
                Assert.That(right, Is.EqualTo(rightIds.Contains(id)), "Right cell " + x + "," + row);
                bool water = HasSurface(root, new Vector2((x + .5f) * .75f, y - .375f + .08f), Vector2.down, "Water_");
                Assert.That(water, Is.EqualTo(id == 19), "Water cell " + x + "," + row);
            }
            yield return null;
        }

        private static bool HasSurface(Transform root, Vector2 origin, Vector2 direction, string prefix)
        {
            foreach (var hit in Physics2D.RaycastAll(origin, direction, .16f))
                if (hit.collider.transform.IsChildOf(root) && hit.collider.name.StartsWith(prefix)) return true;
            return false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.settings.backgroundBehavior = originalInputBackground;
            Application.runInBackground = originalBackground;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (focus && input != null) input.SendMessage("OnApplicationFocus", true);
            SceneManager.CreateScene("BambooTestCleanup");
            yield return SceneManager.UnloadSceneAsync(scene);
        }
    }
}
#endif
