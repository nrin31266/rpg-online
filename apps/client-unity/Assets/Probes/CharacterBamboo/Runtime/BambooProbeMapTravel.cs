using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuyenLo.Probes
{
    // shortcut: local fixture resets encounters on entry; online map/life/respawn belongs to session authority.
    [RequireComponent(typeof(BambooProbeMotor), typeof(BambooProbeVisual))]
    public sealed class BambooProbeMapTravel : MonoBehaviour
    {
        [SerializeField] private string destinationScene, destinationLabel;
        [SerializeField] private Rect gate;
        [SerializeField] private Vector2 arrival;
        [SerializeField] private int arrivalFacing = 1;
        private bool loading;
        private AsyncOperation operation;
        private BambooProbeMotor motor;
        private BambooProbeVisual visual;
        private BambooProbeCombatSession combat;
        private static bool pending;
        private static int outfit, head;
        private static bool bow, immortal, ai, combatEnabled, colliders, devOpen;
        private static BambooProbeDebugTools.DevTab tab;
        private static float speed;
        public string DestinationLabel => destinationLabel;
        public bool Loading => loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTransfer() => pending = false;

        private void Awake()
        {
            motor = GetComponent<BambooProbeMotor>(); visual = GetComponent<BambooProbeVisual>();
            combat = GetComponent<BambooProbeCombatSession>();
        }

        private void Start()
        {
            motor.PlaceOnGround(arrival, arrivalFacing);
            if (!pending) return;
            pending = false;
            visual.OutfitIndex = outfit; visual.HeadIndex = head; visual.UseBow = bow;
            motor.DebugRunSpeed = speed;
            combat.CombatEnabled = combatEnabled; combat.AIEnabled = ai; combat.Invulnerable = immortal;
            var dev = GetComponent<BambooProbeDebugTools>();
            dev.ShowColliders = colliders; dev.IsOpen = devOpen; dev.Tab = tab;
        }

        private void Update()
        {
            if (!loading && (combat == null || combat.PlayerHP > 0) && gate.Contains(motor.Position)) Travel();
        }

        public void Travel()
        {
            if (loading) return;
            if (string.IsNullOrEmpty(destinationScene) || !Application.CanStreamedLevelBeLoaded(destinationScene))
            {
                Debug.LogError("Probe destination is missing from build scenes: " + destinationScene, this);
                return;
            }
            StartCoroutine(Load());
        }

        private IEnumerator Load()
        {
            loading = true;
            outfit = visual.OutfitIndex; head = visual.HeadIndex; bow = visual.UseBow;
            speed = motor.DebugRunSpeed;
            combatEnabled = combat.CombatEnabled; ai = combat.AIEnabled; immortal = combat.Invulnerable;
            var dev = GetComponent<BambooProbeDebugTools>();
            colliders = dev.ShowColliders; devOpen = dev.IsOpen; tab = dev.Tab;
            motor.ClearInput(); motor.enabled = false;
            GetComponent<BambooProbeInput>().enabled = false;
            combat.ClearFocus(); combat.enabled = false;
            // Give the loading panel one rendered frame before starting the scene load.
            yield return null;
            pending = true;
            operation = SceneManager.LoadSceneAsync(destinationScene, LoadSceneMode.Single);
            if (operation == null)
            {
                pending = false; loading = false;
                motor.enabled = combat.enabled = GetComponent<BambooProbeInput>().enabled = true;
                yield break;
            }
            yield return operation;
        }

        private void OnGUI()
        {
            if (!loading) return;
            int depth = GUI.depth; GUI.depth = -100;
            var color = GUI.color; GUI.color = new Color(.05f, .07f, .09f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Box(new Rect(Screen.width / 2f - 180, Screen.height / 2f - 30, 360, 60),
                "Đang tải " + destinationLabel + "… " + (operation == null ? "" : Mathf.RoundToInt(operation.progress / .9f * 100) + "%"));
            GUI.color = color; GUI.depth = depth;
        }
    }
}
