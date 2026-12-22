using UnityEngine;

internal static class PedestrianGround
{
    private const float FootClearance = 0.02f;
    private const float WalkStep = 0.35f;
    private const float WalkDrop = 0.75f;
    private static readonly RaycastHit[] Hits = new RaycastHit[16];

    public static void Move(Transform player, Vector3 displacement)
    {
        if (player.TryGetComponent<GameUI.KnockbackReceiver>(out var knockback) && knockback.IsInProgress) return;
        Vector3 position = player.position;
        Vector3 destination = position + TrafficCollision.LimitPedestrianMovement(player, displacement);
        if (TryFind(player, destination, WalkStep, WalkDrop, out var ground))
            player.position = ground;
        else if (!TryFind(player, position, WalkStep, WalkDrop, out _))
            player.position = destination;
    }

    public static bool TryFind(Transform player, Vector3 position, float rise, float drop, out Vector3 grounded)
    {
        grounded = position;
        Vector3 origin = position + Vector3.up * rise;
        const int mask = Physics.DefaultRaycastLayers;
        var hits = Hits;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, rise + drop, mask, QueryTriggerInteraction.Ignore);
        if (count == hits.Length)
        {
            hits = Physics.RaycastAll(origin, Vector3.down, rise + drop, mask, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }

        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            var collider = hit.collider;
            if (hit.normal.y < 0.65f || collider.attachedRigidbody || collider is CharacterController ||
                (player && collider.transform.IsChildOf(player)) ||
                collider.GetComponentInParent<GameUI.CharacterHealth>()) continue;

            float distance = Mathf.Abs(hit.point.y - position.y);
            if (distance >= nearest) continue;
            nearest = distance;
            grounded.y = hit.point.y + FootClearance;
        }
        return nearest < float.PositiveInfinity;
    }
}
