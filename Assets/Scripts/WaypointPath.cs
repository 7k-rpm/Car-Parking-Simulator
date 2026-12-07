using UnityEngine;

public class WaypointPath : MonoBehaviour
{
    public bool loop = true;           // square road: keep circling
    public bool reverse = false;       // tick to drive the same loop the other way
    public Color gizmoColor = Color.yellow;

    public Transform[] GetPoints()
    {
        int n = transform.childCount;
        Transform[] pts = new Transform[n];
        for (int i = 0; i < n; i++)
            pts[i] = transform.GetChild(reverse ? n - 1 - i : i);
        return pts;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        int n = transform.childCount;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = transform.GetChild(i).position;
            Gizmos.DrawSphere(a, 0.6f);
            if (i < n - 1) Gizmos.DrawLine(a, transform.GetChild(i + 1).position);
            else if (loop && n > 1) Gizmos.DrawLine(a, transform.GetChild(0).position);
        }
    }
}