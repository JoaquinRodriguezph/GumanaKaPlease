using UnityEngine;
using System.Collections.Generic;

public class ObstacleMover : MonoBehaviour
{
    [Header("Assign path points manually (at least 2)")]
    public List<Transform> pathPoints;

    [Header("Movement Settings")]
    public float speed = 2f;

    private Transform pointA;
    private Transform pointB;
    private Transform target;

    void Start()
    {
        if (pathPoints == null || pathPoints.Count < 2)
        {
            Debug.LogError("Please assign at least 2 path points in the Inspector.");
            return;
        }

        // Hide path point visuals
        foreach (Transform t in pathPoints)
        {
            MeshRenderer renderer = t.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.enabled = false;
        }

        // Get two closest points to this object
        pointA = GetClosest(pathPoints.ToArray(), transform.position);
        pointB = GetClosest(pathPoints.ToArray(), pointA.position, exclude: pointA);
        target = pointB;
    }

    void Update()
    {
        if (pointA == null || pointB == null)
            return;

        transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target.position) < 0.01f)
        {
            target = (target == pointA) ? pointB : pointA;
        }
    }

    Transform GetClosest(Transform[] objects, Vector3 toPosition, Transform exclude = null)
    {
        Transform closest = null;
        float minDist = Mathf.Infinity;

        foreach (Transform t in objects)
        {
            if (exclude != null && t == exclude) continue;

            float dist = Vector3.Distance(t.position, toPosition);
            if (dist < minDist)
            {
                minDist = dist;
                closest = t;
            }
        }

        return closest;
    }
}
