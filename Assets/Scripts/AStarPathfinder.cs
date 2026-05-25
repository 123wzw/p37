using System.Collections.Generic;
using UnityEngine;

public class AStarPathfinder : MonoBehaviour
{
    private ObstacleManager obstacleManager;
    private float gridSize;
    private int gridRadius;
    private float obstaclePadding;

    private Dictionary<Vector2Int, Node> gridNodes = new Dictionary<Vector2Int, Node>();

    public void Initialize(ObstacleManager manager)
    {
        obstacleManager = manager;
    }

    public List<Vector3> FindPath(Vector3 startPos, Vector3 endPos)
    {
        if (obstacleManager == null)
        {
            return new List<Vector3> { startPos, endPos };
        }

        gridSize = obstacleManager.GridSize;
        gridRadius = obstacleManager.GridRadius;
        obstaclePadding = obstacleManager.ObstaclePadding;

        Node startNode = GetNodeFromWorldPosition(startPos);
        Node endNode = GetNodeFromWorldPosition(endPos);

        if (IsBlocked(endNode))
        {
            endNode = FindNearestFreeNode(endNode);
            if (endNode == null)
            {
                return new List<Vector3> { startPos, endPos };
            }
        }

        if (startNode == null || endNode == null)
        {
            return new List<Vector3> { startPos, endPos };
        }

        List<Node> openSet = new List<Node>();
        HashSet<Node> closedSet = new HashSet<Node>();

        openSet.Add(startNode);
        startNode.GCost = 0;
        startNode.HCost = CalculateDistance(startNode, endNode);

        int maxIterations = gridRadius * gridRadius * 4;
        int iterations = 0;

        while (openSet.Count > 0 && iterations < maxIterations)
        {
            iterations++;

            Node currentNode = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].FCost < currentNode.FCost ||
                    (openSet[i].FCost == currentNode.FCost && openSet[i].HCost < currentNode.HCost))
                {
                    currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);

            if (currentNode == endNode)
            {
                return RetracePath(startNode, endNode, startPos, endPos);
            }

            List<Node> neighbors = GetNeighbors(currentNode);
            foreach (Node neighbor in neighbors)
            {
                if (closedSet.Contains(neighbor) || IsBlocked(neighbor))
                {
                    continue;
                }

                float newMovementCost = currentNode.GCost + CalculateDistance(currentNode, neighbor);

                if (newMovementCost < neighbor.GCost || !openSet.Contains(neighbor))
                {
                    neighbor.GCost = newMovementCost;
                    neighbor.HCost = CalculateDistance(neighbor, endNode);
                    neighbor.Parent = currentNode;

                    if (!openSet.Contains(neighbor))
                    {
                        openSet.Add(neighbor);
                    }
                }
            }
        }

        List<Vector3> fallbackPath = GenerateFallbackPath(startPos, endPos);
        return fallbackPath;
    }

    private List<Vector3> RetracePath(Node startNode, Node endNode, Vector3 startPos, Vector3 endPos)
    {
        List<Node> path = new List<Node>();
        Node currentNode = endNode;

        while (currentNode != startNode)
        {
            path.Add(currentNode);
            currentNode = currentNode.Parent;
        }

        path.Reverse();

        List<Vector3> waypoints = new List<Vector3> { startPos };

        for (int i = 0; i < path.Count; i++)
        {
            waypoints.Add(GetWorldPositionFromNode(path[i]));
        }

        waypoints.Add(endPos);

        waypoints = SimplifyPath(waypoints);

        return waypoints;
    }

    private List<Vector3> SimplifyPath(List<Vector3> path)
    {
        if (path.Count <= 2)
        {
            return path;
        }

        List<Vector3> simplified = new List<Vector3> { path[0] };
        Vector3 previousDirection = Vector3.zero;

        for (int i = 1; i < path.Count - 1; i++)
        {
            Vector3 direction = (path[i + 1] - path[i - 1]).normalized;

            if (direction != previousDirection)
            {
                simplified.Add(path[i]);
                previousDirection = direction;
            }
        }

        simplified.Add(path[path.Count - 1]);

        return simplified;
    }

    private List<Vector3> GenerateFallbackPath(Vector3 startPos, Vector3 endPos)
    {
        List<Vector3> path = new List<Vector3> { startPos };

        Vector3 midPoint = (startPos + endPos) / 2f;

        List<Bounds> obstacles = obstacleManager.ObstacleBounds;

        Vector3 bestPoint = midPoint;
        float bestScore = float.MaxValue;

        float searchRadius = 0.3f;
        int samples = 8;

        for (int i = 0; i < samples; i++)
        {
            float angle = (i / (float)samples) * Mathf.PI * 2f;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * searchRadius;
            Vector3 testPoint = midPoint + offset;

            bool blocked = false;
            foreach (Bounds bounds in obstacles)
            {
                if (bounds.Contains(testPoint))
                {
                    blocked = true;
                    break;
                }
            }

            if (!blocked)
            {
                float distance = Vector3.Distance(startPos, testPoint) + Vector3.Distance(testPoint, endPos);
                if (distance < bestScore)
                {
                    bestScore = distance;
                    bestPoint = testPoint;
                }
            }
        }

        if (bestPoint != midPoint)
        {
            path.Add(bestPoint);
        }

        path.Add(endPos);

        return path;
    }

    private Node GetNodeFromWorldPosition(Vector3 worldPosition)
    {
        Vector2Int gridPos = WorldToGridPosition(worldPosition);

        if (!gridNodes.TryGetValue(gridPos, out Node node))
        {
            node = new Node(gridPos, worldPosition);
            gridNodes[gridPos] = node;
        }

        return node;
    }

    private Vector3 GetWorldPositionFromNode(Node node)
    {
        return new Vector3(node.GridPosition.x * gridSize, 0, node.GridPosition.y * gridSize);
    }

    private Vector2Int WorldToGridPosition(Vector3 worldPosition)
    {
        int x = Mathf.RoundToInt(worldPosition.x / gridSize);
        int y = Mathf.RoundToInt(worldPosition.z / gridSize);
        return new Vector2Int(x, y);
    }

    private bool IsBlocked(Node node)
    {
        Vector3 worldPos = GetWorldPositionFromNode(node);

        foreach (Bounds bounds in obstacleManager.ObstacleBounds)
        {
            Bounds expandedBounds = bounds;
            expandedBounds.Expand(obstaclePadding * 2);

            if (expandedBounds.Contains(worldPos))
            {
                return true;
            }
        }

        return false;
    }

    private Node FindNearestFreeNode(Node blockedNode)
    {
        Queue<Node> queue = new Queue<Node>();
        HashSet<Node> visited = new HashSet<Node>();

        queue.Enqueue(blockedNode);
        visited.Add(blockedNode);

        int searchRadius = 5;
        int currentRadius = 0;

        while (queue.Count > 0 && currentRadius < searchRadius)
        {
            currentRadius++;
            int count = queue.Count;

            for (int i = 0; i < count; i++)
            {
                Node current = queue.Dequeue();

                if (!IsBlocked(current))
                {
                    return current;
                }

                List<Node> neighbors = GetNeighbors(current);
                foreach (Node neighbor in neighbors)
                {
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }
        }

        return null;
    }

    private List<Node> GetNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>();

        Vector2Int[] directions = new Vector2Int[]
        {
            new Vector2Int(-1, 0),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(0, 1),
            new Vector2Int(-1, -1),
            new Vector2Int(-1, 1),
            new Vector2Int(1, -1),
            new Vector2Int(1, 1)
        };

        foreach (Vector2Int dir in directions)
        {
            Vector2Int neighborPos = new Vector2Int(
                node.GridPosition.x + dir.x,
                node.GridPosition.y + dir.y
            );

            int distance = Mathf.Abs(neighborPos.x) + Mathf.Abs(neighborPos.y);
            if (distance > gridRadius * 2)
            {
                continue;
            }

            Node neighbor = GetNodeFromGridPosition(neighborPos);
            neighbors.Add(neighbor);
        }

        return neighbors;
    }

    private Node GetNodeFromGridPosition(Vector2Int gridPos)
    {
        if (!gridNodes.TryGetValue(gridPos, out Node node))
        {
            Vector3 worldPos = new Vector3(gridPos.x * gridSize, 0, gridPos.y * gridSize);
            node = new Node(gridPos, worldPos);
            gridNodes[gridPos] = node;
        }

        return node;
    }

    private float CalculateDistance(Node nodeA, Node nodeB)
    {
        int distX = Mathf.Abs(nodeA.GridPosition.x - nodeB.GridPosition.x);
        int distY = Mathf.Abs(nodeA.GridPosition.y - nodeB.GridPosition.y);

        if (distX > distY)
        {
            return 1.4f * distY + 1f * (distX - distY);
        }
        else
        {
            return 1.4f * distX + 1f * (distY - distX);
        }
    }

    public void ClearCache()
    {
        gridNodes.Clear();
    }

    private class Node
    {
        public Vector2Int GridPosition;
        public Vector3 WorldPosition;
        public float GCost;
        public float HCost;
        public Node Parent;

        public float FCost => GCost + HCost;

        public Node(Vector2Int gridPos, Vector3 worldPos)
        {
            GridPosition = gridPos;
            WorldPosition = worldPos;
        }
    }
}
