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
        [SerializeField] private float airAcceleration = 125f;
        [SerializeField] private float airDeceleration = 150f;
        [SerializeField] private float launchSpeed = 10f;
        [SerializeField] private float gravity = 24f;
        [SerializeField] private float terminalSpeed = 18f;
        [SerializeField] private float holdThreshold = .20f;
        [SerializeField] private float extensionHeight = 1.2f;
        [SerializeField] private float minimumAscentSpeed = 1.25f;
        [SerializeField] private float coyoteTime = .10f;
        [SerializeField] private float jumpBufferTime = .12f;
        [SerializeField] private float dropTimeout = .75f;
        [SerializeField, Range(1, 3)] private float debugRunSpeed = 1.5f;

        private Rigidbody2D body;
        private BoxCollider2D feet;
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
        private readonly RaycastHit2D[] surfaceHits = new RaycastHit2D[32];
        private Collider2D support, ignoredSupport;
        private float clock, lastSupportTime = float.NegativeInfinity;
        private float bufferedUntil = float.NegativeInfinity, jumpStarted, restoreAt;
        private float axis;
        private bool pressed, released, held, dropPressed, heldFromStart, jumpActive;
        private Vector2 spawn;
        private float extensionLeft, waterIdleTime;
        private readonly System.Collections.Generic.List<Collider2D> ignoredWater = new();

        public bool Grounded { get; private set; }
        public bool ExtensionConsumed { get; private set; }
        public bool ExtensionWindowOpen { get; private set; }
        public int JumpCount { get; private set; }
        public int ExtensionCount { get; private set; }
        public int Facing { get; private set; } = 1;
        public Vector2 Position => body.position;
        public Vector2 Velocity => body.linearVelocity;
        public Collider2D IgnoredSupport => ignoredSupport;
        public float DebugRunSpeed { get => debugRunSpeed; set => debugRunSpeed = Mathf.Clamp(value, 1, 3); }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            feet = GetComponent<BoxCollider2D>();
            spawn = body.position;
            body.gravityScale = 0;
        }

        private void Start() { PlaceOnGround(body.position); spawn = body.position; }

        public bool PlaceOnGround(Vector2 position, int facing = 0)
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
            ResetProbe(position);
            if (facing != 0) Facing = facing > 0 ? 1 : -1;
            support = nearest.collider; Grounded = true; lastSupportTime = clock;
            return true;
        }

        public void SubmitIntent(float move, bool jumpPressed, bool jumpHeld, bool jumpReleased, bool drop)
        {
            axis = Mathf.Clamp(move, -1, 1);
            pressed |= jumpPressed;
            released |= jumpReleased;
            held = jumpHeld;
            dropPressed |= drop;
        }

        public void SetMove(float move) => axis = Mathf.Clamp(move, -1, 1);

        public void ClearInput()
        {
            axis = 0;
            pressed = released = held = dropPressed = heldFromStart = false;
            bufferedUntil = float.NegativeInfinity;
            ExtensionWindowOpen = false;
            extensionLeft = 0;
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
            if (ignoredSupport != null && (clock >= restoreAt || feet.bounds.max.y < ignoredSupport.bounds.min.y - .02f))
                RestoreSupport();

            var velocity = body.linearVelocity;
            bool wasGrounded = Grounded;
            var previousSupport = support;
            Grounded = false;
            support = null;
            int count = feet.GetContacts(contacts);
            for (int i = 0; i < count; i++)
            {
                var other = contacts[i].collider == feet ? contacts[i].otherCollider : contacts[i].collider;
                if (other == ignoredSupport || ignoredWater.Contains(other) || other.isTrigger) continue;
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
            if (!Grounded && wasGrounded && previousSupport != null && !ignoredWater.Contains(previousSupport) && previousSupport != ignoredSupport && velocity.y <= .1f &&
                Mathf.Abs(feet.bounds.min.y - previousSupport.bounds.max.y) <= .04f &&
                feet.bounds.max.x > previousSupport.bounds.min.x && feet.bounds.min.x < previousSupport.bounds.max.x)
            {
                Grounded = true; support = previousSupport;
            }

            if (Grounded)
            {
                lastSupportTime = clock;
                if (!wasGrounded)
                {
                    jumpActive = false;
                    ExtensionConsumed = ExtensionWindowOpen = heldFromStart = false;
                    extensionLeft = 0;
                }
            }
            if (axis != 0) Facing = axis > 0 ? 1 : -1;
            float acceleration = Grounded
                ? (axis == 0 ? groundDeceleration : groundAcceleration)
                : (axis == 0 ? airDeceleration : airAcceleration);
            bool onWater = Grounded && support != null && support.TryGetComponent<BambooProbeSurface>(out var standingWater) && standingWater.Water;
            var waterAbove = Grounded && !onWater ? WaterAboveFeet() : null;
            float surfaceSpeed = onWater ? support.GetComponent<BambooProbeSurface>().RunSpeedMultiplier
                : waterAbove != null ? waterAbove.GetComponent<BambooProbeSurface>().RunSpeedMultiplier : 1;
            waterIdleTime = onWater && axis == 0 ? waterIdleTime + deltaTime : 0;
            if (onWater && waterIdleTime >= .08f && !pressed && bufferedUntil < clock)
            {
                // Ignore only this actor's water plane; gravity lands on the authored bottom.
                Physics2D.IgnoreCollision(feet, support, true); ignoredWater.Add(support);
                support = null; Grounded = false; lastSupportTime = float.NegativeInfinity;
                velocity.y = Mathf.Min(velocity.y, -1);
            }
            velocity.x = Mathf.MoveTowards(velocity.x, axis * moveSpeed * debugRunSpeed * surfaceSpeed, acceleration * deltaTime);

            bool dropAccepted = dropPressed && Grounded && IsOneWay(support);
            if (dropAccepted)
            {
                RestoreSupport();
                ignoredSupport = support;
                Physics2D.IgnoreCollision(feet, ignoredSupport, true);
                restoreAt = clock + dropTimeout;
                Grounded = jumpActive = ExtensionWindowOpen = heldFromStart = false;
                lastSupportTime = bufferedUntil = float.NegativeInfinity;
                velocity.y = -1f;
            }
            else
            {
                // Airborne ascent presses belong to this jump, not a queued third launch.
                if (pressed && (!jumpActive || velocity.y <= 0)) bufferedUntil = clock + jumpBufferTime;
                if (released || !held) heldFromStart = false;
                // One-way contacts can exist during upward passage; resolved velocity closes the window.
                if (velocity.y <= minimumAscentSpeed) ExtensionWindowOpen = false;

                bool started = bufferedUntil >= clock && clock - lastSupportTime <= coyoteTime;
                if (started)
                {
                    velocity.y = launchSpeed;
                    Grounded = false;
                    jumpActive = ExtensionWindowOpen = true;
                    ExtensionConsumed = false;
                    heldFromStart = held && !released;
                    jumpStarted = clock;
                    JumpCount++;
                    lastSupportTime = bufferedUntil = float.NegativeInfinity;
                }
                else if (jumpActive && ExtensionWindowOpen && !ExtensionConsumed &&
                         (pressed || (heldFromStart && clock - jumpStarted + .0001f >= holdThreshold)))
                {
                    extensionLeft = extensionHeight;
                    ExtensionConsumed = true;
                    ExtensionWindowOpen = false;
                    bufferedUntil = float.NegativeInfinity;
                    ExtensionCount++;
                }
                // Spread the same added energy over 60 ms instead of a visible second kick near the apex.
                if (extensionLeft > 0)
                {
                    if (velocity.y <= 0) extensionLeft = 0;
                    else
                    {
                        float height = Mathf.Min(extensionLeft, extensionHeight * deltaTime / .06f);
                        velocity.y = Mathf.Sqrt(velocity.y * velocity.y + 2 * gravity * height);
                        extensionLeft -= height;
                    }
                }
            }

            velocity.y = Mathf.Max(-terminalSpeed, velocity.y - gravity * deltaTime);
            body.linearVelocity = velocity;
            pressed = released = dropPressed = false;
            if (body.position.y < -2) ResetProbe();
        }

        private Collider2D WaterAboveFeet()
        {
            int count = gameObject.scene.GetPhysicsScene2D().Raycast(new Vector2(body.position.x, feet.bounds.min.y + .05f),
                Vector2.up, 1.5f, new ContactFilter2D { useTriggers = false }, surfaceHits);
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
                   collider.TryGetComponent<PlatformEffector2D>(out var effector) && effector.useOneWay &&
                   (!collider.TryGetComponent<BambooProbeSurface>(out var surface) || surface.AllowDrop);
        }

        private void RestoreSupport()
        {
            if (ignoredSupport != null) Physics2D.IgnoreCollision(feet, ignoredSupport, false);
            ignoredSupport = null;
        }

        public void ResetProbe() => PlaceOnGround(spawn);

        public void ResetProbe(Vector2 position)
        {
            RestoreSupport(); RestoreWater();
            ClearInput();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            Grounded = jumpActive = ExtensionConsumed = false;
            lastSupportTime = float.NegativeInfinity;
            JumpCount = ExtensionCount = 0;
            if (TryGetComponent<BambooProbeCombatSession>(out var combat)) combat.ResetPlayerCombat();
        }

        private void OnDisable()
        {
            RestoreSupport(); RestoreWater();
            ClearInput();
        }
    }
}
