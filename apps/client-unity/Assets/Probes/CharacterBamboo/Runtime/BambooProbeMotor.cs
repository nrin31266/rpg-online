using UnityEngine;

namespace HuyenLo.Probes
{
    // shortcut: local room authority only; validate life/map/intent identity when moving to G-N.
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class BambooProbeMotor : MonoBehaviour
    {
        [Header("Probe tuning — world units / seconds")]
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float groundAcceleration = 125f;
        [SerializeField] private float groundDeceleration = 150f;
        [SerializeField] private float airAcceleration = 95f;
        [SerializeField] private float airDeceleration = 45f;
        [SerializeField] private float launchSpeed = 12.4f;
        [SerializeField] private float gravity = 25f;
        [SerializeField] private float terminalSpeed = 19f;
        [SerializeField] private float apexVelocityThreshold = 2.2f;
        [SerializeField] private float apexGravityMultiplier = 0.72f;
        [SerializeField] private float lowJumpGravityMultiplier = 1.55f;
        [SerializeField] private float fallGravityMultiplier = 1.22f;
        [SerializeField] private float waterSurfaceGrace = 0.40f;
        [SerializeField] private float waterFallGravityMultiplier = 0.58f;
        [SerializeField] private float waterTerminalSpeed = 6.5f;
        [SerializeField] private float coyoteTime = .10f;
        [SerializeField] private float jumpBufferTime = .12f;
        [SerializeField, Range(1, 3)] private float debugRunSpeed = 1.5f;

        private Rigidbody2D body;
        private BoxCollider2D feet;
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
        private readonly RaycastHit2D[] surfaceHits = new RaycastHit2D[32];
        private readonly Collider2D[] waterOverlaps = new Collider2D[8];
        private Collider2D support;
        private float clock, lastSupportTime = float.NegativeInfinity;
        private float bufferedUntil = float.NegativeInfinity;
        private float axis;
        private bool pressed, released, held, sinkHeld, jumpActive;
        private Vector2 spawn;
        private float waterIdleTime;
        private readonly System.Collections.Generic.List<Collider2D> ignoredWater = new();

        public bool Grounded { get; private set; }
        public bool Submerged { get; private set; }
        public bool AtApex => !Grounded && Mathf.Abs(body.linearVelocity.y) <= apexVelocityThreshold;
        public int JumpCount { get; private set; }
        public int Facing { get; private set; } = 1;
        private BambooProbeCombatSession combat;
        public void FaceAction(int direction)
        {Facing=direction<0?-1:1;if(Grounded)body.linearVelocity=new Vector2(0,body.linearVelocity.y);}
        public Vector2 Position => body.position;
        public Vector2 SpawnPosition => spawn;
        public Vector2 Velocity => body.linearVelocity;
        public float DebugRunSpeed { get => debugRunSpeed; set => debugRunSpeed = Mathf.Clamp(value, 1, 3); }
        public float EquipmentMoveSpeedMultiplier { get; set; } = 1f;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            feet = GetComponent<BoxCollider2D>();
            combat=GetComponent<BambooProbeCombatSession>();
            spawn = body.position;
            body.gravityScale = 0;
        }

        private void Start() { PlaceOnGround(body.position); spawn = body.position; }

        public bool PlaceOnGround(Vector2 position, int facing = 0, bool resetCombat = true)
        {
            Physics2D.SyncTransforms();
            var filter = new ContactFilter2D { useTriggers = false };
            int count = gameObject.scene.GetPhysicsScene2D().Raycast(position + Vector2.up * .1f, Vector2.down, 32, filter, surfaceHits);
            RaycastHit2D nearest = default;
            for (int i = 0; i < count; i++)
                if (surfaceHits[i].normal.y > .5f && surfaceHits[i].collider.TryGetComponent<BambooProbeSurface>(out _) &&
                    (nearest.collider == null || surfaceHits[i].distance < nearest.distance)) nearest = surfaceHits[i];
            if (nearest.collider == null) { Debug.LogError("No authored ground below probe arrival " + position, this); return false; }
            position.y = nearest.point.y - (feet.offset.y - feet.size.y * .5f) * transform.lossyScale.y + .005f;
            ResetProbe(position, resetCombat);
            if (facing != 0) Facing = facing > 0 ? 1 : -1;
            support = nearest.collider; Grounded = true; lastSupportTime = clock;
            return true;
        }

        public void SubmitIntent(float move, bool jumpPressed, bool jumpHeld, bool jumpReleased, bool sinkPressed = false)
        {
            if(combat!=null && combat.PlayerActing)jumpPressed=false;
            axis = Mathf.Clamp(move, -1, 1);
            pressed |= jumpPressed;
            released |= jumpReleased;
            held = jumpHeld;
            sinkHeld = sinkPressed;
        }

        public void SetMove(float move) => axis = Mathf.Clamp(move, -1, 1);

        public void ClearInput()
        {
            axis = 0;
            pressed = released = held = sinkHeld = false;
            bufferedUntil = float.NegativeInfinity;
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        // Same fixed-tick entry used by the isolated Physics2D regression fixture.
        public void Step(float deltaTime)
        {
            clock += deltaTime;
            for (int i = ignoredWater.Count - 1; i >= 0; i--)
            {
                var water = ignoredWater[i];
                if (feet.bounds.min.y > water.bounds.max.y + .04f || feet.bounds.max.x < water.bounds.min.x || feet.bounds.min.x > water.bounds.max.x)
                { Physics2D.IgnoreCollision(feet, water, false); ignoredWater.RemoveAt(i); }
            }

            var velocity = body.linearVelocity;
            bool wasGrounded = Grounded;
            var previousSupport = support;
            Grounded = false;
            support = null;
            int count = feet.GetContacts(contacts);
            for (int i = 0; i < count; i++)
            {
                var other = contacts[i].collider == feet ? contacts[i].otherCollider : contacts[i].collider;
                if (ignoredWater.Contains(other) || other.isTrigger) continue;
                // One-way pass-through contacts can point up while the feet are still below the top.
                if (velocity.y <= .1f && contacts[i].normal.y > .5f &&
                    contacts[i].point.y <= feet.bounds.min.y + .04f)
                {
                    Grounded = true;
                    // Solid support wins if two surfaces meet at the feet.
                    if (support == null || !IsOneWay(other)) support = other;
                }
            }
            // Teleport contacts may arrive a tick later; retain only the already validated surface under the feet.
            if (!Grounded && wasGrounded && previousSupport != null && !ignoredWater.Contains(previousSupport) && velocity.y <= .1f &&
                Mathf.Abs(feet.bounds.min.y - previousSupport.bounds.max.y) <= .04f &&
                feet.bounds.max.x > previousSupport.bounds.min.x && feet.bounds.min.x < previousSupport.bounds.max.x)
            {
                Grounded = true; support = previousSupport;
            }

            if (Grounded)
            {
                lastSupportTime = clock;
                if (!wasGrounded)
                    jumpActive = false;
            }
            bool acting=combat!=null && combat.PlayerActing;
            if(acting){Facing=combat.ActionFacing;pressed=false;bufferedUntil=float.NegativeInfinity;}
            else if (axis != 0) Facing = axis > 0 ? 1 : -1;
            float acceleration = Grounded
                ? (axis == 0 ? groundDeceleration : groundAcceleration)
                : (axis == 0 ? airDeceleration : airAcceleration);
            bool onWater = Grounded && support != null && support.TryGetComponent<BambooProbeSurface>(out var standingWater) && standingWater.Water;
            var waterAbove = Grounded && !onWater ? WaterAboveFeet() : null;
            Submerged = ignoredWater.Count > 0 || waterAbove != null;
            float surfaceSpeed = onWater ? support.GetComponent<BambooProbeSurface>().RunSpeedMultiplier
                : waterAbove != null ? waterAbove.GetComponent<BambooProbeSurface>().RunSpeedMultiplier : 1;
            waterIdleTime = onWater && axis == 0 ? waterIdleTime + deltaTime : 0;
            if (onWater && !pressed && bufferedUntil < clock && (waterIdleTime >= waterSurfaceGrace || sinkHeld))
            {
                // Ignore only this actor's water plane; gravity lands on the authored bottom.
                Physics2D.IgnoreCollision(feet, support, true); ignoredWater.Add(support);
                support = null; Grounded = false; Submerged = true; lastSupportTime = float.NegativeInfinity;
                velocity.y = Mathf.Min(velocity.y, -1);
            }
            if(acting){if(Grounded)velocity.x=0;}
            else velocity.x = Mathf.MoveTowards(velocity.x, axis * moveSpeed * EquipmentMoveSpeedMultiplier * debugRunSpeed * surfaceSpeed, acceleration * deltaTime);

            // Airborne ascent presses belong to this jump, not a queued third launch.
            if (pressed && (!jumpActive || velocity.y <= 0)) bufferedUntil = clock + jumpBufferTime;

            bool started = bufferedUntil >= clock && clock - lastSupportTime <= coyoteTime;
            if (started)
            {
                velocity.y = launchSpeed;
                Grounded = false;
                jumpActive = true;
                JumpCount++;
                lastSupportTime = bufferedUntil = float.NegativeInfinity;
            }

            float gravScale;
            if (Mathf.Abs(velocity.y) <= apexVelocityThreshold && jumpActive)
                gravScale = apexGravityMultiplier;
            else if (velocity.y > 0f)
                gravScale = held ? 1f : lowJumpGravityMultiplier;
            else
                gravScale = Submerged ? waterFallGravityMultiplier : fallGravityMultiplier;

            float maxFall = Submerged ? waterTerminalSpeed : terminalSpeed;
            velocity.y = Mathf.Max(-maxFall, velocity.y - gravity * gravScale * deltaTime);
            body.linearVelocity = velocity;
            pressed = released = false;
            if (body.position.y < -2) ResetProbe();
        }

        private Collider2D WaterAboveFeet()
        {
            var world=gameObject.scene.GetPhysicsScene2D();
            var footPoint=new Vector2(body.position.x,feet.bounds.min.y+.05f);
            int count=world.OverlapPoint(footPoint,new ContactFilter2D{useTriggers=true},waterOverlaps);
            for(int i=0;i<count;i++)
                if(waterOverlaps[i].isTrigger && waterOverlaps[i].TryGetComponent<BambooProbeSurface>(out var water) && water.Water)
                    return waterOverlaps[i];

            count=world.Raycast(footPoint,Vector2.up,1.5f,new ContactFilter2D{useTriggers=false},surfaceHits);
            RaycastHit2D nearest = default;
            for (int i = 0; i < count; i++)
                if (surfaceHits[i].collider.GetComponent<BambooProbeSurface>() != null &&
                    (nearest.collider == null || surfaceHits[i].distance < nearest.distance)) nearest = surfaceHits[i];
            return nearest.collider != null && nearest.collider.GetComponent<BambooProbeSurface>().Water ? nearest.collider : null;
        }

        private void RestoreWater()
        {
            foreach (var water in ignoredWater) if (water != null) Physics2D.IgnoreCollision(feet, water, false);
            ignoredWater.Clear(); waterIdleTime = 0;
        }

        private static bool IsOneWay(Collider2D collider)
        {
            return collider != null && collider.usedByEffector &&
                   collider.TryGetComponent<PlatformEffector2D>(out var effector) && effector.useOneWay;
        }

        public void ResetProbe() => PlaceOnGround(spawn);

        public void ResetProbe(Vector2 position, bool resetCombat = true)
        {
            RestoreWater();
            ClearInput();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            Grounded = Submerged = jumpActive = false;
            lastSupportTime = float.NegativeInfinity;
            JumpCount = 0;
            if (resetCombat && TryGetComponent<BambooProbeCombatSession>(out var combat)) combat.ResetPlayerCombat();
        }

        private void OnDisable()
        {
            RestoreWater();
            ClearInput();
        }
    }
}
