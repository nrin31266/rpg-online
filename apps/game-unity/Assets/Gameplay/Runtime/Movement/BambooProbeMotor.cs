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
        [SerializeField] private float airAcceleration = 105f;
        [SerializeField] private float airDeceleration = 55f;
        [SerializeField] private float launchSpeed = 10.2f;
        [SerializeField] private float airJumpSpeed = 7.4f;
        [SerializeField] private float airJumpAutoThreshold = 4.1f;
        [SerializeField] private float gravity = 24f;
        [SerializeField] private float terminalSpeed = 19f;
        [SerializeField] private float apexVelocityThreshold = 1.8f;
        [SerializeField] private float apexGravityMultiplier = 0.78f;
        [SerializeField] private float lowJumpGravityMultiplier = 1.15f;
        [SerializeField] private float fallGravityMultiplier = 1.12f;
        [SerializeField] private float waterSurfaceGrace = 0.18f;
        [SerializeField] private float waterSurfaceDip = 0.075f;
        [SerializeField] private float waterFallGravityMultiplier = 0.95f;
        [SerializeField] private float waterTerminalSpeed = 11.5f;
        [SerializeField] private float coyoteTime = .10f;
        [SerializeField] private float jumpBufferTime = .12f;
        [SerializeField, Range(1, 3)] private float debugRunSpeed = 1.5f;

        private Rigidbody2D body;
        private BoxCollider2D feet;
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
        private readonly RaycastHit2D[] surfaceHits = new RaycastHit2D[32];
        private readonly Collider2D[] overlapHits = new Collider2D[8];
        private static readonly ContactFilter2D TriggerFilter = new ContactFilter2D { useTriggers = true };
        private static readonly ContactFilter2D SolidFilter = new ContactFilter2D { useTriggers = false };
        private Collider2D support;
        private Collider2D sunkWaterZone;
        private float clock, lastSupportTime = float.NegativeInfinity;
        private float bufferedUntil = float.NegativeInfinity;
        private float axis;
        private bool pressed, released, held, heldFromStart, sinkHeld, jumpActive;
        private int airJumpsUsed;
        private Vector2 spawn;
        private float waterIdleTime;
        private readonly System.Collections.Generic.List<Collider2D> ignoredWater = new();

        public bool Grounded { get; private set; }
        public bool OnWaterSurface { get; private set; }
        public bool Submerged { get; private set; }
        public bool AtApex => !Grounded && Mathf.Abs(body.linearVelocity.y) <= apexVelocityThreshold;
        public int JumpCount { get; private set; }
        public int AirJumpCount { get; private set; }
        public int Facing { get; private set; } = 1;
        private BambooProbeCombatSession combat;
        public void FaceAction(int direction)
        {Facing=direction<0?-1:1;if(Grounded)body.linearVelocity=new Vector2(0,body.linearVelocity.y);}
        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;
        public Vector2 SpawnPosition => spawn;
        public void SetSpawnPosition(Vector2 position) => spawn = position;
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
            support = nearest.collider; Grounded = true; OnWaterSurface = false; lastSupportTime = clock;
            Physics2D.SyncTransforms();
            var waterZone = FindWaterTriggerAtFeet();
            if (waterZone != null)
            {
                if (waterZone.TryGetComponent<BambooProbeSurface>(out var ws) && ws.Water &&
                    feet.bounds.min.y < WaterSurfaceY(waterZone) - 0.10f)
                {
                    sunkWaterZone = waterZone;
                    Submerged = true;
                }
            }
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
            pressed = released = held = heldFromStart = sinkHeld = dropRequested = false;
            bufferedUntil = float.NegativeInfinity;
        }

        // Presentation only. Online avatars have disabled motor and unsimulated body.
        public void ShowSnapshot(Vector2 position, Vector2 velocity, bool grounded, int facing)
        {
            if (enabled || body.simulated) return;
            transform.position = position;
            body.position = position;
            body.linearVelocity = velocity;
            Grounded = grounded;
            Facing = facing;
        }

        // Surface indices are local to the same exported map revision on both peers.
        Collider2D[] surfaces;
        Collider2D dropping;
        bool replayFirstStep;
        Collider2D restoredContact;
        float dropUntil;
        bool dropRequested;
        public void RequestDrop() => dropRequested = true;
        public void BindNetworkSurfaces(Collider2D[] mapSurfaces) => surfaces = mapSurfaces;

        public struct MotorState
        {
            public Vector2 position, velocity;
            public int facing, airJumps, support, sunk, ignored, dropping, contact;
            public float coyoteAge, bufferRemaining, idle, dropRemaining;
            public bool grounded, water, submerged, jumping, heldFromStart;
        }

        int Index(Collider2D surface) => surface ? System.Array.IndexOf(surfaces, surface) + 1 : 0;
        Collider2D Surface(int index) => index > 0 && index <= surfaces.Length ? surfaces[index - 1] : null;

        public MotorState CaptureMotor() => new MotorState {
            position = Position, velocity = Velocity, facing = Facing, grounded = Grounded,
            water = OnWaterSurface, submerged = Submerged, jumping = jumpActive,
            airJumps = airJumpsUsed, heldFromStart = heldFromStart,
            coyoteAge = Mathf.Min(1f, clock - lastSupportTime), bufferRemaining = Mathf.Max(-1f, bufferedUntil - clock),
            // Step reads support before simulation. A landing in Simulate changes
            // the contact for the next tick without changing Grounded yet.
            contact = Index(replayFirstStep ? restoredContact : GroundContact(Velocity.y)),
            support = Index(support), sunk = Index(sunkWaterZone), idle = waterIdleTime,
            ignored = ignoredWater.Count == 0 ? 0 : Index(ignoredWater[0]),
            dropping = Index(dropping), dropRemaining = Mathf.Max(0, dropUntil - clock)
        };

        // Rewinding into the upper half of a one-way collider loses the
        // pass-through contact from below. Box2D can then push the actor up
        // as if it had already landed. This is local to the replaying body.
        private System.Collections.Generic.List<Collider2D> replayPlatforms;

        private void RestorePlatformPassage()
        {
            var bounds = feet.bounds;
            int count = gameObject.scene.GetPhysicsScene2D().OverlapBox(
                bounds.center, bounds.size, 0f, SolidFilter, overlapHits);
            for (int i = 0; i < count; i++)
            {
                var platform = overlapHits[i];
                if (!IsOneWay(platform) || bounds.min.y >= platform.bounds.max.y ||
                    Physics2D.GetIgnoreCollision(feet, platform)) continue;
                Physics2D.IgnoreCollision(feet, platform);
                (replayPlatforms ??= new()).Add(platform);
            }
        }

        private void ReleasePlatforms(bool reset)
        {
            if (replayPlatforms == null) return;
            for (int i = replayPlatforms.Count - 1; i >= 0; i--)
            {
                var platform = replayPlatforms[i];
                if (platform && !reset && feet.bounds.min.y < platform.bounds.max.y &&
                    feet.bounds.Intersects(platform.bounds)) continue;
                if (platform) Physics2D.IgnoreCollision(feet, platform, false);
                replayPlatforms.RemoveAt(i);
            }
        }

        public void RestoreMotor(MotorState state)
        {
            ResetCollisionOverrides();
            ClearInput();
            body.position = state.position;
            body.linearVelocity = state.velocity;
            Facing = state.facing;
            Grounded = state.grounded;
            Submerged = state.submerged;
            OnWaterSurface = state.water;
            jumpActive = state.jumping;
            heldFromStart = state.heldFromStart;
            airJumpsUsed = state.airJumps;
            clock = 0;
            lastSupportTime = -state.coyoteAge;
            bufferedUntil = state.bufferRemaining;
            waterIdleTime = state.idle;
            support = Surface(state.support);
            restoredContact = Surface(state.contact);
            replayFirstStep = true;
            sunkWaterZone = Surface(state.sunk);
            dropping = Surface(state.dropping);
            dropUntil = state.dropRemaining;
            if (dropping) Physics2D.IgnoreCollision(feet, dropping);
            var water = Surface(state.ignored);
            if (water)
            {
                ignoredWater.Add(water);
                Physics2D.IgnoreCollision(feet, water);
            }
            if (jumpActive && !Grounded && !restoredContact) RestorePlatformPassage();
        }

        void EndDrop()
        {
            if (dropping) Physics2D.IgnoreCollision(feet, dropping, false);
            dropping = null;
            dropRequested = false;
        }

        Collider2D GroundContact(float verticalSpeed)
        {
            if (verticalSpeed > .1f) return null;
            Collider2D found = null;
            int count = feet.GetContacts(contacts);
            for (int i = 0; i < count; i++)
            {
                var other = contacts[i].collider == feet ? contacts[i].otherCollider : contacts[i].collider;
                if (other == dropping || ignoredWater.Contains(other) || other.isTrigger) continue;
                // One-way pass-through contacts can point up while the feet are still below the top.
                if (contacts[i].normal.y > .5f &&
                    contacts[i].point.y <= feet.bounds.min.y + .04f)
                {
                    // Solid support wins if two surfaces meet at the feet.
                    if (found == null || !IsOneWay(other)) found = other;
                }
            }
            return found;
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        // Same fixed-tick entry used by the isolated Physics2D regression fixture.
        public void Step(float deltaTime)
        {
            // Keep network timers relative, like RestoreMotor. A long-running
            // server clock can round the last 20 ms of a buffered jump away.
            if (surfaces != null)
            {
                bufferedUntil -= clock;
                lastSupportTime -= clock;
                if (dropping) dropUntil -= clock;
                clock = 0;
            }
            clock += deltaTime;
            float tolerance = surfaces != null ? 1e-6f : 0f;
            ReleasePlatforms(reset: false);
            if (dropping && (clock + tolerance >= dropUntil || feet.bounds.max.y < dropping.bounds.min.y))
                EndDrop();
            for (int i = ignoredWater.Count - 1; i >= 0; i--)
            {
                var water = ignoredWater[i];
                if (feet.bounds.min.y > water.bounds.max.y + .04f || feet.bounds.max.x < water.bounds.min.x || feet.bounds.min.x > water.bounds.max.x)
                { Physics2D.IgnoreCollision(feet, water, false); ignoredWater.RemoveAt(i); waterIdleTime = 0f; }
            }
            if (sunkWaterZone != null)
            {
                if (feet.bounds.min.y > sunkWaterZone.bounds.max.y + .04f ||
                    feet.bounds.max.x < sunkWaterZone.bounds.min.x ||
                    feet.bounds.min.x > sunkWaterZone.bounds.max.x)
                {
                    sunkWaterZone = null;
                    waterIdleTime = 0f;
                }
            }

            var velocity = body.linearVelocity;
            bool wasGrounded = Grounded;
            var previousSupport = support;
            OnWaterSurface = false;
            // Moving the body during reconciliation does not rewind Box2D's
            // contact cache. Only the first replay step uses the snapshot.
            support = replayFirstStep ? restoredContact : GroundContact(velocity.y);
            replayFirstStep = false;
            Grounded = support != null;
            // Retain water-surface trigger support or one-tick teleport contacts while within horizontal bounds.
            if (!Grounded && wasGrounded && previousSupport != null && !ignoredWater.Contains(previousSupport) &&
                previousSupport != sunkWaterZone && velocity.y <= .1f &&
                Mathf.Abs(feet.bounds.min.y - WaterSurfaceY(previousSupport)) <= (previousSupport.isTrigger ? .08f : .04f) &&
                feet.bounds.max.x > previousSupport.bounds.min.x && feet.bounds.min.x < previousSupport.bounds.max.x)
            {
                Grounded = true;
                support = previousSupport;
            }
            // Catch descending feet on an authored water trigger surface when not sunk.
            if (!Grounded && velocity.y <= .1f && sunkWaterZone == null && !sinkHeld)
            {
                var waterTrigger = FindWaterTriggerAtFeet();
                if (waterTrigger != null)
                {
                    float surfaceY = WaterSurfaceY(waterTrigger);
                    if (feet.bounds.min.y >= surfaceY - .14f && feet.bounds.min.y <= waterTrigger.bounds.max.y + .08f)
                    {
                        float snapY = surfaceY - (feet.offset.y - feet.size.y * .5f) * transform.lossyScale.y + .005f;
                        body.position = new Vector2(body.position.x, snapY);
                        Physics2D.SyncTransforms();
                        velocity.y = 0f;
                        Grounded = true;
                        support = waterTrigger;
                    }
                }
            }

            if (Grounded)
            {
                lastSupportTime = clock;
                if (support != null && support.TryGetComponent<BambooProbeSurface>(out var supSurf) && supSurf.Water)
                    OnWaterSurface = true;
                if (!wasGrounded)
                {
                    jumpActive = false;
                    airJumpsUsed = 0;
                    heldFromStart = false;
                }
            }
            // Ignore only this pair. Another actor may still stand on the same effector.
            if (dropRequested && Grounded && !OnWaterSurface && IsOneWay(support) && !dropping)
            {
                dropping = support;
                Physics2D.IgnoreCollision(feet, dropping);
                dropUntil = clock + .22f;
                Grounded = false;
                support = null;
                lastSupportTime = bufferedUntil = float.NegativeInfinity;
                velocity.y = -3.2f;
            }
            dropRequested = false;
            bool acting=combat!=null && combat.PlayerActing;
            if(acting){Facing=combat.ActionFacing;pressed=false;bufferedUntil=float.NegativeInfinity;}
            else if (axis != 0) Facing = axis > 0 ? 1 : -1;
            float acceleration = Grounded
                ? (axis == 0 ? groundDeceleration : groundAcceleration)
                : (axis == 0 ? airDeceleration : airAcceleration);
            var waterAbove = Grounded && !OnWaterSurface ? WaterAboveFeet() : null;
            Submerged = ignoredWater.Count > 0 || sunkWaterZone != null || waterAbove != null;
            float surfaceSpeed = (!OnWaterSurface && waterAbove != null)
                ? waterAbove.GetComponent<BambooProbeSurface>().RunSpeedMultiplier
                : 1f;
            waterIdleTime = OnWaterSurface && Mathf.Abs(axis) < .01f ? waterIdleTime + deltaTime : 0f;
            if (OnWaterSurface && !pressed && bufferedUntil + tolerance < clock && (waterIdleTime >= waterSurfaceGrace || sinkHeld))
            {
                if (support.isTrigger)
                    sunkWaterZone = support;
                else
                {
                    Physics2D.IgnoreCollision(feet, support, true);
                    ignoredWater.Add(support);
                }
                support = null; Grounded = false; OnWaterSurface = false; Submerged = true;
                lastSupportTime = float.NegativeInfinity;
                velocity.y = Mathf.Min(velocity.y, -3.2f);
            }
            if(acting){if(Grounded)velocity.x=0;}
            else velocity.x = Mathf.MoveTowards(velocity.x, axis * moveSpeed * EquipmentMoveSpeedMultiplier * debugRunSpeed * surfaceSpeed, acceleration * deltaTime);

            // Airborne ascent presses belong to Beat 2 of this jump, not a queued third launch.
            if (pressed && (!jumpActive || velocity.y <= 0f)) bufferedUntil = clock + jumpBufferTime;
            if (released || !held) heldFromStart = false;

            bool started = bufferedUntil + tolerance >= clock && clock - lastSupportTime <= coyoteTime + tolerance;
            if (started)
            {
                velocity.y = launchSpeed;
                Grounded = false;
                OnWaterSurface = false;
                jumpActive = true;
                airJumpsUsed = 0;
                heldFromStart = held && !released;
                JumpCount++;
                lastSupportTime = bufferedUntil = float.NegativeInfinity;
            }
            else if (!Grounded && airJumpsUsed == 0 && jumpActive)
            {
                bool explicitSecondBeat = pressed && velocity.y > -terminalSpeed * 0.7f;
                bool continuousHoldBeat = heldFromStart && velocity.y <= airJumpAutoThreshold && velocity.y > 0f;
                if (explicitSecondBeat || continuousHoldBeat)
                {
                    velocity.y = Mathf.Max(velocity.y, airJumpSpeed);
                    airJumpsUsed = 1;
                    AirJumpCount++;
                    bufferedUntil = float.NegativeInfinity;
                }
            }

            if (OnWaterSurface)
            {
                velocity.y = Mathf.Max(0f, velocity.y);
            }
            else
            {
                float gravScale;
                if (Mathf.Abs(velocity.y) <= apexVelocityThreshold && jumpActive)
                    gravScale = apexGravityMultiplier;
                else if (velocity.y > 0f)
                    gravScale = (held || airJumpsUsed > 0) ? 1f : lowJumpGravityMultiplier;
                else
                    gravScale = Submerged ? waterFallGravityMultiplier : fallGravityMultiplier;

                float maxFall = Submerged ? waterTerminalSpeed : terminalSpeed;
                velocity.y = Mathf.Max(-maxFall, velocity.y - gravity * gravScale * deltaTime);
            }
            body.linearVelocity = velocity;
            pressed = released = false;
            if (body.position.y < -2) ResetProbe();
        }

        private float WaterSurfaceY(Collider2D water) =>
            water != null && water.isTrigger
                ? water.bounds.max.y - Mathf.Min(waterSurfaceDip, water.bounds.size.y * 0.42f)
                : water != null ? water.bounds.max.y : 0f;

        private Collider2D FindWaterTriggerAtFeet()
        {
            var world = gameObject.scene.GetPhysicsScene2D();
            var bounds = feet.bounds;
            int count = world.OverlapBox(bounds.center, bounds.size, 0f, TriggerFilter, overlapHits);
            for (int i = 0; i < count; i++)
                if (overlapHits[i].isTrigger && overlapHits[i].TryGetComponent<BambooProbeSurface>(out var water) && water.Water)
                    return overlapHits[i];
            return null;
        }

        private Collider2D WaterAboveFeet()
        {
            var world=gameObject.scene.GetPhysicsScene2D();
            var footPoint=new Vector2(body.position.x,feet.bounds.min.y+.05f);
            int count=world.OverlapPoint(footPoint,TriggerFilter,overlapHits);
            for(int i=0;i<count;i++)
                if(overlapHits[i].isTrigger && overlapHits[i].TryGetComponent<BambooProbeSurface>(out var water) && water.Water)
                    return overlapHits[i];

            count=world.Raycast(footPoint,Vector2.up,1.5f,SolidFilter,surfaceHits);
            RaycastHit2D nearest = default;
            BambooProbeSurface nearestSurface = null;
            for (int i = 0; i < count; i++)
            {
                var hitCol = surfaceHits[i].collider;
                if (hitCol != null && hitCol.TryGetComponent<BambooProbeSurface>(out var candidateSurface) &&
                    (nearest.collider == null || surfaceHits[i].distance < nearest.distance))
                {
                    nearest = surfaceHits[i];
                    nearestSurface = candidateSurface;
                }
            }
            return nearestSurface != null && nearestSurface.Water ? nearest.collider : null;
        }

        private void ResetCollisionOverrides()
        {
            EndDrop();
            ReleasePlatforms(reset: true);
            foreach (var water in ignoredWater) if (water != null) Physics2D.IgnoreCollision(feet, water, false);
            ignoredWater.Clear();
            sunkWaterZone = null;
            waterIdleTime = 0;
        }

        private static bool IsOneWay(Collider2D collider)
        {
            return collider != null && collider.usedByEffector &&
                   collider.TryGetComponent<PlatformEffector2D>(out var effector) && effector.useOneWay;
        }

        public void ResetProbe() => PlaceOnGround(spawn);

        public void ResetProbe(Vector2 position, bool resetCombat = true)
        {
            ResetCollisionOverrides();
            replayFirstStep = false;
            restoredContact = null;
            ClearInput();
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            body.position = position;
            body.linearVelocity = Vector2.zero;
            Grounded = OnWaterSurface = Submerged = jumpActive = false;
            lastSupportTime = float.NegativeInfinity;
            JumpCount = AirJumpCount = 0;
            airJumpsUsed = 0;
            if (resetCombat && TryGetComponent<BambooProbeCombatSession>(out var combat)) combat.ResetPlayerCombat();
        }

        private void OnDisable()
        {
            ResetCollisionOverrides();
            ClearInput();
        }
    }
}
