using System;
using System.Reflection;
using HuyenLo.Probes;
using HuyenLo.Probes.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>
    /// Editor hot reload serializes private serializable fields independently.
    /// BambooProbeInput's cached InputActions can become detached copies of the
    /// actions in its runtime map. Repair only owned review fixtures, never the
    /// original gameplay component, prefab, input asset or focus policy.
    /// </summary>
    [InitializeOnLoad]
    public static class ReviewInputActionRepair
    {
        const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly Type InputType=typeof(BambooProbeInput);
        static readonly string[,] Actions={
            {"move","Move"},{"jump","Jump"},{"descend","Descend"},{"reset","ResetProbe"},
            {"weapon","ToggleWeapon"},{"back","Back"},
            {"attack","CombatExecute"},{"cycle","CombatCycle"},
            {"select","CombatSelect"},{"autoAttack","AutoAttack"},
            {"previewSkill","PreviewSkill"}
        };
        static ReviewInputActionRepair()
        {
            EditorApplication.delayCall+=RepairOwnedReviews;
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode)
                    EditorApplication.delayCall+=RepairOwnedReviews;
            };
            AssemblyReloadEvents.afterAssemblyReload+=()=>EditorApplication.delayCall+=RepairOwnedReviews;
        }
        static FieldInfo Field(string name)=>InputType.GetField(name,Fields)
            ?? throw new MissingFieldException(InputType.FullName,name);
        public static void ValidateBuiltPlayer(GameObject player)
        {
            var input=player.GetComponent<BambooProbeInput>();
            if(input==null||!input.enabled||!player.activeInHierarchy)
                throw new InvalidOperationException("Review requires the enabled original BambooProbeInput");
            if(player.GetComponent<PlayerInput>()!=null)
                throw new InvalidOperationException("Do not add a second PlayerInput/action lifecycle to this prefab");
            var asset=new SerializedObject(input).FindProperty("actions").objectReferenceValue as InputActionAsset;
            if(asset==null||asset.FindActionMap("BambooProbe",false)==null)
                throw new InvalidOperationException("Review player has no original BambooProbe actions");
        }
        public static int RepairCaches(BambooProbeInput input)
        {
            if(input==null||input.GetComponentInParent<MapPhysicsReviewRig>()==null)
                throw new InvalidOperationException("Action repair is restricted to an owned review rig");
            var map=Field("map").GetValue(input) as InputActionMap;
            if(map==null)return 0; // Awake has not run; the original input owns initialization.
            int repaired=0;
            for(int i=0;i<Actions.GetLength(0);i++)
            {
                var field=Field(Actions[i,0]);var action=map.FindAction(Actions[i,1],true);
                if(!ReferenceEquals(field.GetValue(input),action)){field.SetValue(input,action);repaired++;}
            }
            var slots=Field("skillSlots");var old=slots.GetValue(input) as InputAction[];
            var replacement=new InputAction[3];bool changed=old==null||old.Length!=3;
            for(int i=0;i<3;i++)
            {
                replacement[i]=map.FindAction("SelectSkill"+i,true);
                if(old==null||old.Length<=i||!ReferenceEquals(old[i],replacement[i])){changed=true;repaired++;}
            }
            if(changed)slots.SetValue(input,replacement);
            // Crucially: no Enable/Disable, fake focus message, device reset,
            // intent injection, or tuning change. Original OnApplicationFocus
            // and OnEnable/OnDisable retain sole ownership of input activation.
            return repaired;
        }
        static void RepairOwnedReviews()
        {
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            foreach(var rig in UnityEngine.Object.FindObjectsByType<MapPhysicsReviewRig>(FindObjectsSortMode.None))
            {
                if(rig.player==null||!rig.gameObject.scene.path.StartsWith("Assets/Gameplay/Scenes/Review/",StringComparison.Ordinal))continue;
                var input=rig.player.GetComponent<BambooProbeInput>();
                int count=RepairCaches(input);
                if(count>0)Debug.Log("[MapReview] Rebound "+count+" detached input action references after Editor reload",input);
            }
        }
    }
}
