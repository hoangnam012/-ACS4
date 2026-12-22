using UnityEngine;

internal static class TrafficCollision
{
    private const float Clearance = 0.035f;
    private static readonly RaycastHit[] Hits = new RaycastHit[16];
    private static readonly Collider[] Overlaps = new Collider[16];

    public static Vector3 LimitCarMovement(BoxCollider body, Vector3 movement)
    {
        if (!body || movement.sqrMagnitude < 0.00000001f) return movement;
        Transform pose = body.transform;
        return SweepBox(body, pose.position, pose.rotation, movement, false);
    }

    public static Vector3 LimitTrafficMovement(BoxCollider body, Vector3 position, Quaternion rotation, Vector3 movement)
    {
        if (movement.sqrMagnitude < 0.00000001f) return movement;
        return SweepBox(body, position, rotation, movement, true);
    }

    public static Vector3 LimitPedestrianMovement(Transform player, Vector3 movement)
    {
        float distance = movement.magnitude;
        if (distance < 0.0001f || !player.TryGetComponent<CapsuleCollider>(out var body)) return movement;

        Vector3 scale = Abs(player.lossyScale);
        Vector3 center = player.TransformPoint(body.center);
        float radius = body.radius * Mathf.Max(scale.x, scale.z);
        Vector3 segment = player.up * Mathf.Max(0f, body.height * scale.y * 0.5f - radius);
        Vector3 direction = movement / distance;
        RaycastHit[] hits = Hits;
        int count = Physics.CapsuleCastNonAlloc(center - segment, center + segment, radius, direction, hits,
            distance + Clearance, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        if (count == hits.Length)
        {
            hits = Physics.CapsuleCastAll(center - segment, center + segment, radius, direction,
                distance + Clearance, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }
        return Clip(body, player.position, player.rotation, direction, distance, hits, count, false);
    }

    public static bool CanRotateCar(BoxCollider body, Quaternion rotation)
    {
        if (!body) return true;
        Transform pose = body.transform;
        if (Quaternion.Angle(pose.rotation, rotation) < 0.01f) return true;

        Vector3 centerOffset = Vector3.Scale(pose.lossyScale, body.center);
        Vector3 halfSize = Vector3.Scale(Abs(pose.lossyScale), body.size * 0.5f);
        Vector3 center = pose.position + rotation * centerOffset;
        Collider[] overlaps = Overlaps;
        int count = Physics.OverlapBoxNonAlloc(center, halfSize, overlaps, rotation,
            Physics.AllLayers, QueryTriggerInteraction.Ignore);
        if (count == overlaps.Length)
        {
            overlaps = Physics.OverlapBox(center, halfSize, rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            count = overlaps.Length;
        }
        for (int i = 0; i < count; i++)
        {
            Collider other = overlaps[i];
            if (!IsTraffic(other) || !Penetrates(body, pose.position, rotation, other, out _, out float nextDepth))
                continue;
            Penetrates(body, pose.position, pose.rotation, other, out _, out float currentDepth);
            if (nextDepth > currentDepth + 0.001f) return false;
        }
        return true;
    }

    private static Vector3 SweepBox(BoxCollider body, Vector3 position, Quaternion rotation, Vector3 movement,
        bool stopsForPedestrians)
    {
        Vector3 scale = body.transform.lossyScale;
        Vector3 center = position + rotation * Vector3.Scale(body.center, scale);
        Vector3 halfSize = Vector3.Scale(body.size * 0.5f, Abs(scale));
        float distance = movement.magnitude;
        Vector3 direction = movement / distance;
        var triggers = stopsForPedestrians ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;
        RaycastHit[] hits = Hits;
        int count = Physics.BoxCastNonAlloc(center, halfSize, direction, hits, rotation,
            distance + Clearance, Physics.AllLayers, triggers);
        if (count == hits.Length)
        {
            hits = Physics.BoxCastAll(center, halfSize, direction, rotation, distance + Clearance,
                Physics.AllLayers, triggers);
            count = hits.Length;
        }
        return Clip(body, position, rotation, direction, distance, hits, count, stopsForPedestrians);
    }

    private static Vector3 Clip(Collider body, Vector3 position, Quaternion rotation, Vector3 direction,
        float distance, RaycastHit[] hits, int count, bool stopsForPedestrians)
    {
        float allowed = distance;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            Collider other = hit.collider;
            if (stopsForPedestrians ? !IsPedestrian(other) : !IsTraffic(other)) continue;
            Vector3 normal = hit.normal;
            if (hit.distance <= 0f && Penetrates(body, position, rotation, other, out var separation, out _))
                normal = separation;
            if (Vector3.Dot(direction, normal) >= -0.01f) continue;
            allowed = Mathf.Min(allowed, Mathf.Max(0f, hit.distance - Clearance));
        }
        return direction * allowed;
    }

    private static bool Penetrates(Collider body, Vector3 position, Quaternion rotation, Collider other,
        out Vector3 direction, out float distance)
    {
        return Physics.ComputePenetration(body, position, rotation, other, other.transform.position,
            other.transform.rotation, out direction, out distance);
    }

    private static bool IsTraffic(Collider collider) => collider.attachedRigidbody &&
        collider.attachedRigidbody.TryGetComponent<TrafficCarAI>(out _);

    private static bool IsPedestrian(Collider collider) => collider is CapsuleCollider &&
        (collider.TryGetComponent<ObamaController>(out _) || collider.TryGetComponent<DonalTrumpController>(out _));

    private static Vector3 Abs(Vector3 scale) => new(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
}
