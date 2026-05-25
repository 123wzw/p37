using UnityEngine;

public class DistanceCalculator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject targetPoint;
    [SerializeField] private GameObject player;

    [Header("Line Settings")]
    [SerializeField] private GameObject lineRendererPrefab;
    [SerializeField] private float lineWidth = 0.01f;
    [SerializeField] private Color lineColor = new Color(1f, 0.5f, 0f, 0.8f);

    [Header("Distance Display")]
    [SerializeField] private TextMesh distanceTextPrefab;
    [SerializeField] private Vector3 distanceTextOffset = new Vector3(0f, 0.2f, 0f);

    private LineRenderer lineRenderer;
    private TextMesh distanceTextInstance;
    private float currentDistance;

    public System.Action<float> OnDistanceChanged;

    public float CurrentDistance => currentDistance;

    private void Update()
    {
        UpdateDistance();
    }

    public void SetTargetPoint(GameObject target)
    {
        targetPoint = target;
        CreateOrUpdateLineRenderer();
        CreateOrUpdateDistanceText();
    }

    public void SetPlayer(GameObject playerObj)
    {
        player = playerObj;
        CreateOrUpdateLineRenderer();
        CreateOrUpdateDistanceText();
    }

    public void ClearReferences()
    {
        targetPoint = null;
        player = null;

        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }

        if (distanceTextInstance != null)
        {
            distanceTextInstance.gameObject.SetActive(false);
        }
    }

    private void CreateOrUpdateLineRenderer()
    {
        if (lineRendererPrefab != null && lineRenderer == null)
        {
            GameObject lineObj = Instantiate(lineRendererPrefab, transform);
            lineRenderer = lineObj.GetComponent<LineRenderer>();

            if (lineRenderer == null)
            {
                lineRenderer = lineObj.AddComponent<LineRenderer>();
            }
        }
        else if (lineRenderer == null)
        {
            GameObject lineObj = new GameObject("DistanceLine");
            lineObj.transform.SetParent(transform);
            lineRenderer = lineObj.AddComponent<LineRenderer>();
        }

        ConfigureLineRenderer();
    }

    private void ConfigureLineRenderer()
    {
        lineRenderer.widthMultiplier = lineWidth;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = lineColor;
        lineRenderer.endColor = lineColor;
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = false;
        lineRenderer.textureMode = LineTextureMode.Tile;

        Material lineMaterial = new Material(Shader.Find("Unlit/Transparent"));
        lineMaterial.color = lineColor;
        lineRenderer.material = lineMaterial;
    }

    private void CreateOrUpdateDistanceText()
    {
        if (distanceTextPrefab != null && distanceTextInstance == null)
        {
            distanceTextInstance = Instantiate(distanceTextPrefab, transform);
        }
        else if (distanceTextInstance == null)
        {
            GameObject textObj = new GameObject("DistanceText");
            textObj.transform.SetParent(transform);
            distanceTextInstance = textObj.AddComponent<TextMesh>();
            distanceTextInstance.characterSize = 0.1f;
            distanceTextInstance.fontSize = 32;
            distanceTextInstance.anchor = TextAnchor.MiddleCenter;
            distanceTextInstance.color = Color.white;
        }
    }

    private void UpdateDistance()
    {
        if (targetPoint == null || player == null)
        {
            if (lineRenderer != null)
                lineRenderer.enabled = false;

            if (distanceTextInstance != null)
                distanceTextInstance.gameObject.SetActive(false);

            return;
        }

        lineRenderer.enabled = true;
        distanceTextInstance.gameObject.SetActive(true);

        Vector3 targetPosition = targetPoint.transform.position;
        Vector3 playerPosition = player.transform.position;

        currentDistance = Vector3.Distance(targetPosition, playerPosition);

        UpdateLineRenderer(targetPosition, playerPosition);
        UpdateDistanceText(targetPosition, playerPosition);

        OnDistanceChanged?.Invoke(currentDistance);
    }

    private void UpdateLineRenderer(Vector3 startPos, Vector3 endPos)
    {
        if (lineRenderer == null)
            return;

        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, startPos);
        lineRenderer.SetPosition(1, endPos);
    }

    private void UpdateDistanceText(Vector3 startPos, Vector3 endPos)
    {
        if (distanceTextInstance == null)
            return;

        Vector3 midPosition = (startPos + endPos) / 2f + distanceTextOffset;
        distanceTextInstance.transform.position = midPosition;
        distanceTextInstance.transform.LookAt(Camera.main.transform);
        distanceTextInstance.transform.rotation = Camera.main.transform.rotation;

        distanceTextInstance.text = FormatDistance(currentDistance);
    }

    private string FormatDistance(float distance)
    {
        if (distance >= 1f)
        {
            return $"{distance:F2} m";
        }
        else
        {
            return $"{distance * 100:F0} cm";
        }
    }

    public void SetLineWidth(float width)
    {
        lineWidth = width;
        if (lineRenderer != null)
        {
            lineRenderer.widthMultiplier = lineWidth;
        }
    }

    public void SetLineColor(Color color)
    {
        lineColor = color;
        if (lineRenderer != null)
        {
            lineRenderer.startColor = lineColor;
            lineRenderer.endColor = lineColor;
            if (lineRenderer.material != null)
            {
                lineRenderer.material.color = lineColor;
            }
        }
    }
}
