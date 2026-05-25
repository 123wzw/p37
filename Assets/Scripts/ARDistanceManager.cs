using System.Collections.Generic;
using UnityEngine;

public class ARDistanceManager : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField] private ARPlacementManager placementManager;
    [SerializeField] private ObstacleManager obstacleManager;

    [Header("Visual Settings")]
    [SerializeField] private float lineWidth = 0.015f;
    [SerializeField] private Color lineColor = new Color(1f, 0.6f, 0.2f, 0.9f);
    [SerializeField] private float dashLength = 0.04f;
    [SerializeField] private float gapLength = 0.025f;

    [Header("Pathfinding Settings")]
    [SerializeField] private bool usePathfinding = true;
    [SerializeField] private float pathUpdateInterval = 0.2f;

    [Header("Distance Display")]
    [SerializeField] private bool showDistanceText = true;
    [SerializeField] private Vector3 textOffset = new Vector3(0f, 0.15f, 0f);
    [SerializeField] private int textFontSize = 48;
    [SerializeField] private Color textColor = Color.white;

    private DashedLineRenderer dashedLine;
    private LineRenderer pathLineRenderer;
    private TextMesh distanceText;
    private float currentDistance;
    private float pathDistance;

    private GameObject targetPointRef;
    private GameObject playerRef;

    private List<Vector3> currentPath = new List<Vector3>();
    private float lastPathUpdateTime = 0f;
    private bool pathDirty = false;

    public System.Action<float> OnDistanceUpdated;
    public System.Action<float> OnPathDistanceUpdated;

    public float CurrentDistance => currentDistance;
    public float PathDistance => pathDistance;

    private void Awake()
    {
        if (placementManager == null)
            placementManager = GetComponent<ARPlacementManager>();

        if (obstacleManager == null)
            obstacleManager = GetComponent<ObstacleManager>();

        CreateDashedLine();
        CreatePathLineRenderer();
        CreateDistanceText();

        if (placementManager != null)
        {
            placementManager.OnTargetPointPlaced += HandleTargetPointPlaced;
            placementManager.OnPlayerPlaced += HandlePlayerPlaced;
            placementManager.OnObstaclePlaced += HandleObstaclePlaced;
        }

        if (obstacleManager != null)
        {
            obstacleManager.OnObstaclesChanged += HandleObstaclesChanged;
        }
    }

    private void OnDestroy()
    {
        if (placementManager != null)
        {
            placementManager.OnTargetPointPlaced -= HandleTargetPointPlaced;
            placementManager.OnPlayerPlaced -= HandlePlayerPlaced;
            placementManager.OnObstaclePlaced -= HandleObstaclePlaced;
        }

        if (obstacleManager != null)
        {
            obstacleManager.OnObstaclesChanged -= HandleObstaclesChanged;
        }
    }

    private void Update()
    {
        UpdateDistanceDisplay();
        UpdatePathIfNeeded();
    }

    private void CreateDashedLine()
    {
        GameObject lineObj = new GameObject("DashedLine");
        lineObj.transform.SetParent(transform);
        lineObj.AddComponent<LineRenderer>();
        dashedLine = lineObj.AddComponent<DashedLineRenderer>();

        dashedLine.LineWidth = lineWidth;
        dashedLine.DashColor = lineColor;
        dashedLine.DashLength = dashLength;
        dashedLine.GapLength = gapLength;
        dashedLine.RegenerateDashTexture();
        dashedLine.Hide();
    }

    private void CreatePathLineRenderer()
    {
        GameObject pathObj = new GameObject("PathLineRenderer");
        pathObj.transform.SetParent(transform);
        pathLineRenderer = pathObj.AddComponent<LineRenderer>();

        pathLineRenderer.widthMultiplier = lineWidth;
        pathLineRenderer.material = new Material(Shader.Find("Unlit/Transparent"));
        pathLineRenderer.startColor = lineColor;
        pathLineRenderer.endColor = lineColor;
        pathLineRenderer.useWorldSpace = true;
        pathLineRenderer.loop = false;
        pathLineRenderer.textureMode = LineTextureMode.Tile;

        Texture2D dashTexture = CreateDashTexture();
        pathLineRenderer.material.mainTexture = dashTexture;
        pathLineRenderer.material.color = lineColor;

        pathLineRenderer.enabled = false;
    }

    private Texture2D CreateDashTexture()
    {
        int textureWidth = 256;
        int textureHeight = 8;

        Texture2D texture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;

        int dashPixels = Mathf.RoundToInt(dashLength / (dashLength + gapLength) * textureWidth);
        int gapPixels = textureWidth - dashPixels;

        Color transparent = new Color(0, 0, 0, 0);

        for (int x = 0; x < textureWidth; x++)
        {
            bool isDash = x < dashPixels;
            for (int y = 0; y < textureHeight; y++)
            {
                if (isDash)
                {
                    texture.SetPixel(x, y, Color.white);
                }
                else
                {
                    texture.SetPixel(x, y, transparent);
                }
            }
        }

        texture.Apply();
        return texture;
    }

    private void CreateDistanceText()
    {
        if (!showDistanceText)
            return;

        GameObject textObj = new GameObject("DistanceText");
        textObj.transform.SetParent(transform);
        distanceText = textObj.AddComponent<TextMesh>();

        distanceText.characterSize = 0.08f;
        distanceText.fontSize = textFontSize;
        distanceText.anchor = TextAnchor.MiddleCenter;
        distanceText.color = textColor;
        distanceText.richText = true;
        distanceText.gameObject.SetActive(false);
    }

    public void SetTargetPoint(GameObject target)
    {
        targetPointRef = target;
        pathDirty = true;
        UpdatePath();
    }

    public void SetPlayer(GameObject player)
    {
        playerRef = player;
        pathDirty = true;
        UpdatePath();
    }

    private void HandleTargetPointPlaced(GameObject target)
    {
        targetPointRef = target;
        pathDirty = true;
        UpdatePath();
    }

    private void HandlePlayerPlaced(GameObject player)
    {
        playerRef = player;
        pathDirty = true;
        UpdatePath();
    }

    private void HandleObstaclePlaced(GameObject obstacle)
    {
        pathDirty = true;
    }

    private void HandleObstaclesChanged()
    {
        pathDirty = true;
    }

    private void UpdatePathIfNeeded()
    {
        if (!pathDirty)
            return;

        if (Time.time - lastPathUpdateTime < pathUpdateInterval)
            return;

        lastPathUpdateTime = Time.time;
        UpdatePath();
    }

    private void UpdatePath()
    {
        GameObject target = targetPointRef != null ? targetPointRef : placementManager?.GetTargetPoint();
        GameObject player = playerRef != null ? playerRef : placementManager?.GetPlayer();

        if (target == null || player == null)
        {
            if (dashedLine != null)
                dashedLine.Hide();
            if (pathLineRenderer != null)
                pathLineRenderer.enabled = false;
            if (distanceText != null)
                distanceText.gameObject.SetActive(false);
            return;
        }

        Vector3 startPos = target.transform.position;
        Vector3 endPos = player.transform.position;

        if (usePathfinding && obstacleManager != null && obstacleManager.ObstacleCount > 0)
        {
            currentPath = obstacleManager.FindPath(startPos, endPos);
            DrawPath(currentPath);

            if (dashedLine != null)
                dashedLine.Hide();
        }
        else
        {
            currentPath = new List<Vector3> { startPos, endPos };
            DrawDirectLine(startPos, endPos);

            if (pathLineRenderer != null)
                pathLineRenderer.enabled = false;
        }

        pathDirty = false;
    }

    private void DrawDirectLine(Vector3 startPos, Vector3 endPos)
    {
        if (dashedLine != null)
        {
            GameObject startObj = new GameObject("StartTemp");
            GameObject endObj = new GameObject("EndTemp");
            startObj.transform.position = startPos;
            endObj.transform.position = endPos;

            dashedLine.SetPoints(startObj, endObj);
            dashedLine.Show();

            Destroy(startObj);
            Destroy(endObj);
        }
    }

    private void DrawPath(List<Vector3> path)
    {
        if (pathLineRenderer == null || path == null || path.Count < 2)
            return;

        pathLineRenderer.positionCount = path.Count;

        for (int i = 0; i < path.Count; i++)
        {
            pathLineRenderer.SetPosition(i, path[i]);
        }

        pathLineRenderer.enabled = true;

        float totalLength = dashLength + gapLength;
        float tileScale = 1f / totalLength;
        pathLineRenderer.material.mainTextureScale = new Vector2(tileScale, 1f);
    }

    private void UpdateDistanceDisplay()
    {
        GameObject target = targetPointRef != null ? targetPointRef : placementManager?.GetTargetPoint();
        GameObject player = playerRef != null ? playerRef : placementManager?.GetPlayer();

        if (target == null || player == null)
            return;

        Vector3 targetPos = target.transform.position;
        Vector3 playerPos = player.transform.position;

        currentDistance = Vector3.Distance(targetPos, playerPos);

        pathDistance = CalculatePathDistance();

        float displayDistance = usePathfinding && currentPath.Count > 2 ? pathDistance : currentDistance;

        if (showDistanceText && distanceText != null)
        {
            Vector3 midPosition;

            if (currentPath.Count > 2)
            {
                midPosition = GetPathMidPoint(currentPath);
            }
            else
            {
                midPosition = (targetPos + playerPos) / 2f;
            }

            midPosition += textOffset;

            distanceText.transform.position = midPosition;

            Vector3 cameraPos = Camera.main.transform.position;
            Vector3 lookDirection = midPosition - cameraPos;
            lookDirection.y = 0f;
            distanceText.transform.rotation = Quaternion.LookRotation(-lookDirection);

            distanceText.text = FormatDistance(displayDistance);
            distanceText.gameObject.SetActive(true);
        }

        OnDistanceUpdated?.Invoke(currentDistance);
        OnPathDistanceUpdated?.Invoke(displayDistance);
    }

    private Vector3 GetPathMidPoint(List<Vector3> path)
    {
        float totalLength = 0f;
        for (int i = 1; i < path.Count; i++)
        {
            totalLength += Vector3.Distance(path[i - 1], path[i]);
        }

        float halfLength = totalLength / 2f;
        float accumulated = 0f;

        for (int i = 1; i < path.Count; i++)
        {
            float segmentLength = Vector3.Distance(path[i - 1], path[i]);

            if (accumulated + segmentLength >= halfLength)
            {
                float remaining = halfLength - accumulated;
                float t = remaining / segmentLength;
                return Vector3.Lerp(path[i - 1], path[i], t);
            }

            accumulated += segmentLength;
        }

        return path[path.Count / 2];
    }

    private float CalculatePathDistance()
    {
        if (currentPath == null || currentPath.Count < 2)
            return currentDistance;

        float distance = 0f;

        for (int i = 1; i < currentPath.Count; i++)
        {
            distance += Vector3.Distance(currentPath[i - 1], currentPath[i]);
        }

        return distance;
    }

    private string FormatDistance(float distance)
    {
        if (distance >= 1f)
        {
            return $"{distance:F2}\nm";
        }
        else
        {
            return $"{distance * 100:F0}\ncm";
        }
    }

    public void SetLineColor(Color color)
    {
        lineColor = color;
        if (dashedLine != null)
        {
            dashedLine.DashColor = color;
        }
        if (pathLineRenderer != null)
        {
            pathLineRenderer.startColor = color;
            pathLineRenderer.endColor = color;
            if (pathLineRenderer.material != null)
            {
                pathLineRenderer.material.color = color;
            }
        }
    }

    public void SetLineWidth(float width)
    {
        lineWidth = width;
        if (dashedLine != null)
        {
            dashedLine.LineWidth = width;
        }
        if (pathLineRenderer != null)
        {
            pathLineRenderer.widthMultiplier = width;
        }
    }

    public void Reset()
    {
        targetPointRef = null;
        playerRef = null;
        currentPath.Clear();

        if (dashedLine != null)
            dashedLine.Hide();
        if (pathLineRenderer != null)
            pathLineRenderer.enabled = false;
        if (distanceText != null)
            distanceText.gameObject.SetActive(false);
    }
}
