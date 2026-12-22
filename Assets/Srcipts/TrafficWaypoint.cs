using System.Collections.Generic;
using UnityEngine;

public sealed class TrafficWaypoint : MonoBehaviour
{
    public List<TrafficWaypoint> nextWaypoints = new();

    private void OnDrawGizmos()
    {
        Vector3 position = transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(position, 0.25f);

        Gizmos.color = Color.green;
        foreach (TrafficWaypoint next in nextWaypoints)
        {
            if (next) Gizmos.DrawLine(position, next.transform.position);
        }
    }
}
