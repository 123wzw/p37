using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class DashedLineRenderer : MonoBehaviour
{
    [Header("Dash Settings")]
    [SerializeField] private float dashLength = 0.05f;
    [SerializeField] private float gapLength = 0.03f;
    [SerializeField] private int maxDashCount = 1000;

    [Header("References")]
    [SerializeField] private GameObject startPoint;
    [SerializeField] private GameObject endPoint;

    [Header("Visual Settings")]
    [SerializeField] private Color dashColor = new Color(1f, 0.5f, 0f, 0.9f);
    [SerializeField] private float lineWidth = 0.01f;

    private LineRenderer lineRenderer;

    public float DashLength
    {
        get => dashLength;
        set => dashLength = value;
    }

    public float GapLength
    {
        get => gapLength;
        set => gapLength = value;
    }

    public Color DashColor
    {
        get => dashColor;
        set
        {
            dashColor = value;
            UpdateLineColor();
        }
    }

    public float LineWidth
    {
        get => lineWidth;
        set
        {
            lineWidth = value;
            if (lineRenderer != null)
            {
                lineRenderer.widthMultiplier = lineWidth;
            }
        }
    }

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        ConfigureLineRenderer();
    }

    private void Update()
    {
        UpdateDashedLine();
    }

    public void SetPoints(GameObject start, GameObject end)
    {
        startPoint = start;
        endPoint = end;
    }

    public void SetPoints(Vector3 startPos, Vector3 endPos)
    {
        if (startPoint == null)
        {
            startPoint = new GameObject("StartPoint");
            startPoint.transform.SetParent(transform);
        }
        if (endPoint == null)
        {
            endPoint = new GameObject("EndPoint");
            endPoint.transform.SetParent(transform);
        }

        startPoint.transform.position = startPos;
        endPoint.transform.position = endPos;
    }

    private void ConfigureLineRenderer()
    {
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = false;
        lineRenderer.widthMultiplier = lineWidth;
        lineRenderer.textureMode = LineTextureMode.Tile;

        Material dashMaterial = CreateDashMaterial();
        lineRenderer.material = dashMaterial;

        UpdateLineColor();
    }

    private Material CreateDashMaterial()
    {
        Shader dashShader = Shader.Find("Unlit/AlphaMask");
        if (dashShader == null)
        {
            dashShader = Shader.Find("Unlit/Transparent");
        }

        Material material = new Material(dashShader);

        Texture2D dashTexture = CreateDashTexture();
        material.mainTexture = dashTexture;

        return material;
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

    private void UpdateLineColor()
    {
        if (lineRenderer != null)
        {
            lineRenderer.startColor = dashColor;
            lineRenderer.endColor = dashColor;

            if (lineRenderer.material != null)
            {
                lineRenderer.material.color = dashColor;
            }
        }
    }

    private void UpdateDashedLine()
    {
        if (startPoint == null || endPoint == null)
        {
            lineRenderer.enabled = false;
            return;
        }

        lineRenderer.enabled = true;

        Vector3 startPos = startPoint.transform.position;
        Vector3 endPos = endPoint.transform.position;

        float totalLength = Vector3.Distance(startPos, endPos);

        if (totalLength < 0.001f)
        {
            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, startPos);
            lineRenderer.SetPosition(1, endPos);
            return;
        }

        Vector3 direction = (endPos - startPos).normalized;
        float segmentLength = dashLength + gapLength;
        int segmentCount = Mathf.Min(Mathf.CeilToInt(totalLength / segmentLength), maxDashCount);

        lineRenderer.positionCount = segmentCount * 2;

        float currentLength = 0f;
        int pointIndex = 0;

        for (int i = 0; i < segmentCount; i++)
        {
            float dashStart = i * segmentLength;
            float dashEnd = dashStart + dashLength;

            if (dashStart >= totalLength)
                break;

            dashEnd = Mathf.Min(dashEnd, totalLength);

            Vector3 dashStartPos = startPos + direction * dashStart;
            Vector3 dashEndPos = startPos + direction * dashEnd;

            lineRenderer.SetPosition(pointIndex++, dashStartPos);
            lineRenderer.SetPosition(pointIndex++, dashEndPos);

            currentLength = dashEnd + gapLength;
        }

        lineRenderer.positionCount = pointIndex;

        float tileScale = 1f / segmentLength;
        lineRenderer.material.mainTextureScale = new Vector2(tileScale, 1f);
    }

    public void RegenerateDashTexture()
    {
        if (lineRenderer != null && lineRenderer.material != null)
        {
            Texture2D newTexture = CreateDashTexture();
            lineRenderer.material.mainTexture = newTexture;
        }
    }

    public void Hide()
    {
        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
    }

    public void Show()
    {
        if (lineRenderer != null)
        {
            lineRenderer.enabled = true;
        }
    }
}
