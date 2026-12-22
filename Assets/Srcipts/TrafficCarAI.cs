using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BoxCollider))]
public sealed class TrafficCarAI : MonoBehaviour
{
    [SerializeField] private TrafficWaypoint currentWaypoint;
    [SerializeField, Min(0f)] private float maxSpeed = 10f;
    [SerializeField, Min(0f)] private float turnSpeed = 5f;
    [SerializeField, Min(0f)] private float acceleration = 6f;
    [SerializeField, Min(0f)] private float brakeForce = 12f;
    [SerializeField, Min(0.01f)] private float waypointReachDistance = 2.5f;
    [SerializeField, Min(0f)] private float sensorLength = 6f;
    [SerializeField] private Vector3 sensorOffset = new(0f, 0.5f, 1.5f);
    [SerializeField] private LayerMask obstacleLayer = Physics.DefaultRaycastLayers;
    [SerializeField] private Transform[] wheels = new Transform[4];
    [SerializeField] private Vector3 wheelSpinAxis = Vector3.right;
    [SerializeField] private float wheelSpinSpeed = 400f;

    private Rigidbody rb;
    private BoxCollider bodyCollider;
    private PhysicsMaterial rollingMaterial;
    private Transform[] wheelPivots;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        bodyCollider = GetComponent<BoxCollider>();
        bodyCollider.enabled = true;
        bodyCollider.isTrigger = false;
        rollingMaterial = new PhysicsMaterial("Traffic Body")
        {
            staticFriction = 0f,
            dynamicFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
        bodyCollider.sharedMaterial = rollingMaterial;
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.detectCollisions = true;
        rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        CreateWheelPivots();
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Quaternion rotation = rb.rotation;
        Vector3 forward = Horizontal(rotation * Vector3.forward).normalized;
        Vector3 toWaypoint = DirectionToWaypoint();
        float reach = waypointReachDistance * waypointReachDistance;
        if (currentWaypoint && toWaypoint.sqrMagnitude <= reach)
        {
            currentWaypoint = ChooseNextWaypoint();
            toWaypoint = DirectionToWaypoint();
        }

        bool blocked = DetectObstacle(rotation, forward);
        float targetSpeed = 0f;
        if (currentWaypoint && toWaypoint.sqrMagnitude > 0.0001f)
        {
            float angle = Vector3.Angle(forward, toWaypoint);
            Quaternion targetRotation = Quaternion.LookRotation(toWaypoint);
            rotation = Quaternion.Slerp(rotation, targetRotation, turnSpeed * dt);
            rb.MoveRotation(rotation);

            if (!blocked)
                targetSpeed = maxSpeed * (1f - Mathf.InverseLerp(25f, 90f, angle) * 0.65f);
        }

        Vector3 velocity = rb.linearVelocity;
        Vector3 horizontalVelocity = Horizontal(velocity);
        Vector3 desiredVelocity = Horizontal(rotation * Vector3.forward).normalized * targetSpeed;
        float rate = targetSpeed < horizontalVelocity.magnitude ? brakeForce : acceleration;
        Vector3 nextVelocity = Vector3.MoveTowards(horizontalVelocity, desiredVelocity, rate * dt);
        nextVelocity = TrafficCollision.LimitTrafficMovement(bodyCollider, rb.position, rotation, nextVelocity * dt) / dt;
        rb.linearVelocity = new Vector3(nextVelocity.x, velocity.y, nextVelocity.z);
    }

    private Vector3 DirectionToWaypoint() => currentWaypoint
        ? Horizontal(currentWaypoint.transform.position - rb.position)
        : Vector3.zero;

    private TrafficWaypoint ChooseNextWaypoint()
    {
        TrafficWaypoint selected = null;
        int count = 0;
        foreach (TrafficWaypoint next in currentWaypoint.nextWaypoints)
        {
            if (next && next != currentWaypoint && Random.Range(0, ++count) == 0)
                selected = next;
        }
        return selected;
    }

    private bool DetectObstacle(Quaternion rotation, Vector3 forward)
    {
        Vector3 offset = sensorOffset;
        offset.z = Mathf.Max(offset.z, bodyCollider.center.z + bodyCollider.size.z * 0.5f);
        Vector3 origin = rb.position + rotation * Vector3.Scale(offset, transform.lossyScale) + forward * 0.01f;
        bool center = CastSensor(origin, forward);
        bool left = CastSensor(origin, Quaternion.AngleAxis(-15f, Vector3.up) * forward);
        bool right = CastSensor(origin, Quaternion.AngleAxis(15f, Vector3.up) * forward);
        return center || left || right;
    }

    private bool CastSensor(Vector3 origin, Vector3 direction)
    {
        bool hit = Physics.Raycast(origin, direction, out RaycastHit obstacle, sensorLength, obstacleLayer,
            QueryTriggerInteraction.Ignore);
        Debug.DrawRay(origin, direction * (hit ? obstacle.distance : sensorLength), hit ? Color.red : Color.green,
            Time.fixedDeltaTime);
        return hit;
    }

    private void CreateWheelPivots()
    {
        wheelPivots = new Transform[wheels.Length];
        for (int i = 0; i < wheels.Length; i++)
        {
            Transform wheel = wheels[i];
            if (!wheel || wheel == transform || !wheel.IsChildOf(transform)) continue;

            Renderer[] renderers = wheel.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) continue;

            Bounds combinedBounds = renderers[0].bounds;
            for (int j = 1; j < renderers.Length; j++)
                combinedBounds.Encapsulate(renderers[j].bounds);

            Transform pivot = new GameObject("FixedPivot").transform;
            pivot.SetParent(wheel.parent, false);
            pivot.position = combinedBounds.center;
            pivot.localRotation = wheel.localRotation;
            Vector3 localOffset = Quaternion.Inverse(pivot.localRotation) * (wheel.localPosition - pivot.localPosition);
            wheel.SetParent(pivot, false);
            wheel.SetLocalPositionAndRotation(localOffset, Quaternion.identity);
            wheelPivots[i] = pivot;
        }
    }

    private void Update()
    {
        if (maxSpeed <= 0f || wheelSpinAxis.sqrMagnitude < 0.0001f) return;

        Vector3 forward = Horizontal(rb.rotation * Vector3.forward).normalized;
        float speed = Vector3.Dot(rb.linearVelocity, forward);
        float spin = speed / maxSpeed * wheelSpinSpeed * Time.deltaTime;
        foreach (Transform pivot in wheelPivots)
        {
            if (pivot) pivot.Rotate(wheelSpinAxis, spin, Space.Self);
        }
    }

    private void OnDestroy()
    {
        if (rollingMaterial) Destroy(rollingMaterial);
    }

    private static Vector3 Horizontal(Vector3 vector) => new(vector.x, 0f, vector.z);
}
