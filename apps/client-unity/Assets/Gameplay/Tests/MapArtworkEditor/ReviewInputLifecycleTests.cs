using System;
using System.Reflection;
using HuyenLo.MapArtwork.Editor;
using HuyenLo.Probes;
using HuyenLo.Probes.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class ReviewInputLifecycleTests
    {
        const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
        static FieldInfo Field(string name)=>typeof(BambooProbeInput).GetField(name,Fields);
        [TestCase(false)] [TestCase(true)]
        public void DetachedActionsAreReboundWithoutChangingMapActivationOrFocus(bool enabled)
        {
            var scene=EditorSceneManager.NewPreviewScene();var map=new InputActionMap("BambooProbe");
            try
            {
                var root=new GameObject("Owned review fixture");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                var rig=root.AddComponent<MapPhysicsReviewRig>();
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/VoPhucH01_LocalMovement.prefab");
                var player=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);player.transform.SetParent(root.transform,false);rig.player=player.GetComponent<BambooProbeMotor>();
                var input=player.GetComponent<BambooProbeInput>();string tuning=JsonUtility.ToJson(rig.player);
                foreach(string name in new[]{"Move","Jump","ResetProbe","ToggleWeapon","Back","CombatExecute","CombatCycle","CombatSelect","AutoAttack","PreviewSkill","SelectSkill0","SelectSkill1","SelectSkill2"})
                    map.AddAction(name,InputActionType.Button,"<Keyboard>/a");
                Field("map").SetValue(input,map);
                // Match the observed hot-reload symptom: action fields are
                // serialized inline as independent copies, detached from map.
                foreach(var field in typeof(BambooProbeInput).GetFields(Fields))
                    if(field.FieldType==typeof(InputAction))
                    {
                        string name=field.Name=="move"?"Move":field.Name=="jump"?"Jump":field.Name=="reset"?"ResetProbe":field.Name=="weapon"?"ToggleWeapon":field.Name=="back"?"Back":field.Name=="attack"?"CombatExecute":field.Name=="cycle"?"CombatCycle":field.Name=="select"?"CombatSelect":field.Name=="autoAttack"?"AutoAttack":"PreviewSkill";
                        field.SetValue(input,JsonUtility.FromJson<InputAction>(JsonUtility.ToJson(map.FindAction(name))));
                    }
                Field("skillSlots").SetValue(input,new[]{map.FindAction("SelectSkill0").Clone(),map.FindAction("SelectSkill1").Clone(),map.FindAction("SelectSkill2").Clone()});
                Field("focused").SetValue(input,enabled); // isolated fixture; no actual focus event is spoofed
                if(enabled)map.Enable();else map.Disable();
                Assert.AreEqual(13,ReviewInputActionRepair.RepairCaches(input));
                foreach(var field in typeof(BambooProbeInput).GetFields(Fields))if(field.FieldType==typeof(InputAction))
                {var a=(InputAction)field.GetValue(input);Assert.AreSame(a,map.FindAction(a.name));}
                var slots=(InputAction[])Field("skillSlots").GetValue(input);for(int i=0;i<3;i++)Assert.AreSame(map.FindAction("SelectSkill"+i),slots[i]);
                Assert.AreEqual(enabled,map.enabled);Assert.AreEqual(enabled,Field("focused").GetValue(input));
                Assert.AreEqual(0,ReviewInputActionRepair.RepairCaches(input),"Second repair must be a no-op");
                Assert.AreEqual(tuning,JsonUtility.ToJson(rig.player));
            }
            finally{map.Dispose();EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test] public void RepairRefusesAnUnownedProductionPlayer()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/VoPhucH01_LocalMovement.prefab");
                var player=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                Assert.Throws<InvalidOperationException>(()=>ReviewInputActionRepair.RepairCaches(player.GetComponent<BambooProbeInput>()));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
