using System.Collections.Generic;
using UnityEngine;

public class ObstacleManager : MonoBehaviour
{
    [Header("Obstacle Prefab")]
    [SerializeField] private GameObject obstaclePrefab;

    [Header("Obstacle Settings")]
    [SerializeField] private float obstacleScale = 1f;
    [SerializeField] private Vector3 obstacleSize = new Vector3(0.2f, 0.2f, 0.2f);
    [SerializeField] private float obstacleHeight = 0.2f;

    [Header("Pathfinding Settings")]
    [SerializeField] private float gridSize = 0.05f;
    [SerializeField] private int gridRadius = 20;
    [SerializeField] private float obstaclePadding = 0.03f;

    [Header("Pathfinding")]
    [SerializeField] private AStarPathfinder pathfinder;

    private List<GameObject> obstacles = new List<GameObject>();
    private List<Bounds> obstacleBounds = new List<Bounds>();

    public System.Action<GameObject> OnObstacleAdded;
    public System.Action<GameObject> OnObstacleRemoved;
    public System.Action OnObstaclesChanged;

    public int ObstacleCount => obstacles.Count;
    public List<GameObject> Obstacles => obstacles;
    public List<Bounds> ObstacleBounds => obstacleBounds;
    public float GridSize => gridSize;
    public int GridRadius => gridRadius;
    public float ObstaclePadding => obstaclePadding;

    private void Awake()
    {
        if (pathfinder == null)
        {
            pathfinder = GetComponent<AStarPathfinder>();
            if (pathfinder == null)
            {
                pathfinder = gameObject.AddComponent<AStarPathfinder>();
            }
        }

        pathfinder.Initialize(this);
    }

    public GameObject AddObstacle(Vector3 position, Quaternion rotation)
    {
        GameObject obstacle;

        if (obstaclePrefab != null)
        {
            obstacle = Instantiate(obstaclePrefab, position, rotation);
            obstacle.transform.localScale = Vector3.one * obstacleScale;
        }
        else
        {
            obstacle = CreateDefaultObstacle(position, rotation);
        }

        obstacles.Add(obstacle);
        Bounds bounds = CalculateObstacleBounds(obstacle);
        obstacleBounds.Add(bounds);

        OnObstacleAdded?.Invoke(obstacle);
        OnObstaclesChanged?.Invoke();

        return obstacle;
    }

    private GameObject CreateDefaultObstacle(Vector3 position, Quaternion rotation)
    {
        GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstacle.name = "Obstacle";
        obstacle.transform.position = position;
        obstacle.transform.rotation = rotation;
        obstacle.transform.localScale = new Vector3(obstacleSize.x, obstacleHeight, obstacleSize.z);

        Renderer renderer = obstacle.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            renderer.material.color = new Color(0.8f, 0.2f, 0.2f, 0.9f);
        }

        Collider collider = obstacle.GetComponent<Collider>();
        if (collider == null)
        {
            obstacle.AddComponent<BoxCollider>();
        }

        return obstacle;
    }

    private Bounds CalculateObstacleBounds(GameObject obstacle)
    {
        Collider collider = obstacle.GetComponent<Collider>();
        if (collider != null)
        {
            Bounds bounds = collider.bounds;
            bounds.Expand(obstaclePadding * 2);
            return bounds;
        }

        Renderer renderer = obstacle.GetComponent<Renderer>();
        if (renderer != null)
        {
            Bounds bounds = renderer.bounds;
            bounds.Expand(obstaclePadding * 2);
            return bounds;
        }

        return new Bounds(obstacle.transform.position, obstacleSize);
    }

    public void RemoveObstacle(GameObject obstacle)
    {
        if (obstacles.Contains(obstacle))
        {
            int index = obstacles.IndexOf(obstacle);
            obstacles.RemoveAt(index);
            obstacleBounds.RemoveAt(index);
            Destroy(obstacle);

            OnObstacleRemoved?.Invoke(obstacle);
            OnObstaclesChanged?.Invoke();
        }
    }

    public void RemoveLastObstacle()
    {
        if (obstacles.Count > 0)
        {
            RemoveObstacle(obstacles[obstacles.Count - 1]);
        }
    }

    public void ClearAllObstacles()
    {
        foreach (GameObject obstacle in obstacles)
        {
            Destroy(obstacle);
        }

        obstacles.Clear();
        obstacleBounds.Clear();

        OnObstaclesChanged?.Invoke();
    }

    public bool IsPositionBlocked(Vector3 position)
    {
        foreach (Bounds bounds in obstacleBounds)
        {
            if (bounds.Contains(position))
            {
                return true;
            }
        }
        return false;
    }

    public bool IsPathBlocked(Vector3 start, Vector3 end)
    {
        foreach (Bounds bounds in obstacleBounds)
        {
            if (IntersectsSegment(bounds, start, end))
            {
                return true;
            }
        }
        return false;
    }

    private bool IntersectsSegment(Bounds bounds, Vector3 start, Vector3 end)
    {
        Vector3 direction = end - start;
        float distance = direction.magnitude;
        direction.Normalize();

        if (bounds.Contains(start) || bounds.Contains(end))
        {
            return true;
        }

        Vector3 min = bounds.min;
        Vector3 max = bounds.max;

        float tmin = 0f;
        float tmax = distance;

        for (int i = 0; i < 3; i++)
        {
            float invDir = 1f / direction[i];
            float t1 = (min[i] - start[i]) * invDir;
            float t2 = (max[i] - start[i]) * invDir;

            if (t1 > t2)
            {
                float temp = t1;
                t1 = t2;
                t2 = temp;
            }

            tmin = Mathf.Max(tmin, t1);
            tmax = Mathf.Min(tmax, t2);

            if (tmin > tmax)
            {
                return false;
            }
        }

        return tmin <= tmax;
    }

    public List<Vector3> FindPath(Vector3 start, Vector3 end)
    {
        if (pathfinder != null)
        {
            return pathfinder.FindPath(start, end);
        }

        return new List<Vector3> { start, end };
    }
}
