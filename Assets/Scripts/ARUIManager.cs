using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ARUIManager : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField] private ARPlacementManager placementManager;
    [SerializeField] private ARDistanceManager distanceManager;
    [SerializeField] private ObstacleManager obstacleManager;

    [Header("UI Buttons")]
    [SerializeField] private Button resetButton;
    [SerializeField] private Button targetModeButton;
    [SerializeField] private Button playerModeButton;
    [SerializeField] private Button obstacleModeButton;
    [SerializeField] private Button clearObstaclesButton;
    [SerializeField] private Button undoObstacleButton;

    [Header("UI Text")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private TMP_Text modeText;
    [SerializeField] private TMP_Text obstacleCountText;

    [Header("UI Settings")]
    [SerializeField] private Color selectedButtonColor = new Color(0.2f, 0.8f, 1f, 1f);
    [SerializeField] private Color defaultButtonColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] private Color obstacleButtonColor = new Color(1f, 0.4f, 0.4f, 1f);

    private void Awake()
    {
        if (placementManager == null)
            placementManager = FindObjectOfType<ARPlacementManager>();

        if (distanceManager == null)
            distanceManager = FindObjectOfType<ARDistanceManager>();

        if (obstacleManager == null)
            obstacleManager = FindObjectOfType<ObstacleManager>();

        InitializeButtons();
        UpdateUI();
    }

    private void OnEnable()
    {
        if (placementManager != null)
        {
            placementManager.OnTargetPointPlaced += HandleTargetPointPlaced;
            placementManager.OnPlayerPlaced += HandlePlayerPlaced;
            placementManager.OnObstaclePlaced += HandleObstaclePlaced;
        }

        if (distanceManager != null)
        {
            distanceManager.OnDistanceUpdated += HandleDistanceUpdated;
            distanceManager.OnPathDistanceUpdated += HandlePathDistanceUpdated;
        }

        if (obstacleManager != null)
        {
            obstacleManager.OnObstaclesChanged += HandleObstaclesChanged;
        }
    }

    private void OnDisable()
    {
        if (placementManager != null)
        {
            placementManager.OnTargetPointPlaced -= HandleTargetPointPlaced;
            placementManager.OnPlayerPlaced -= HandlePlayerPlaced;
            placementManager.OnObstaclePlaced -= HandleObstaclePlaced;
        }

        if (distanceManager != null)
        {
            distanceManager.OnDistanceUpdated -= HandleDistanceUpdated;
            distanceManager.OnPathDistanceUpdated -= HandlePathDistanceUpdated;
        }

        if (obstacleManager != null)
        {
            obstacleManager.OnObstaclesChanged -= HandleObstaclesChanged;
        }
    }

    private void InitializeButtons()
    {
        if (resetButton != null)
        {
            resetButton.onClick.AddListener(OnResetButtonClicked);
        }

        if (targetModeButton != null)
        {
            targetModeButton.onClick.AddListener(OnTargetModeButtonClicked);
        }

        if (playerModeButton != null)
        {
            playerModeButton.onClick.AddListener(OnPlayerModeButtonClicked);
        }

        if (obstacleModeButton != null)
        {
            obstacleModeButton.onClick.AddListener(OnObstacleModeButtonClicked);
        }

        if (clearObstaclesButton != null)
        {
            clearObstaclesButton.onClick.AddListener(OnClearObstaclesButtonClicked);
        }

        if (undoObstacleButton != null)
        {
            undoObstacleButton.onClick.AddListener(OnUndoObstacleButtonClicked);
        }
    }

    private void Update()
    {
        UpdateUI();
    }

    private void UpdateUI()
    {
        UpdateModeText();
        UpdateButtonStates();
        UpdateStatusText();
        UpdateObstacleCount();
    }

    private void UpdateModeText()
    {
        if (modeText == null || placementManager == null)
            return;

        ARPlacementManager.PlacementMode currentMode = placementManager.GetCurrentMode();

        switch (currentMode)
        {
            case ARPlacementManager.PlacementMode.TargetPoint:
                modeText.text = "当前模式：放置目标点";
                break;
            case ARPlacementManager.PlacementMode.Player:
                modeText.text = "当前模式：放置玩家";
                break;
            case ARPlacementManager.PlacementMode.Obstacle:
                modeText.text = "当前模式：放置障碍物";
                break;
        }
    }

    private void UpdateButtonStates()
    {
        if (placementManager == null)
            return;

        ARPlacementManager.PlacementMode currentMode = placementManager.GetCurrentMode();

        SetButtonColor(targetModeButton, currentMode == ARPlacementManager.PlacementMode.TargetPoint);
        SetButtonColor(playerModeButton, currentMode == ARPlacementManager.PlacementMode.Player);
        SetObstacleButtonColor(obstacleModeButton, currentMode == ARPlacementManager.PlacementMode.Obstacle);

        if (playerModeButton != null)
        {
            GameObject target = placementManager.GetTargetPoint();
            playerModeButton.interactable = target != null;
        }

        if (undoObstacleButton != null && obstacleManager != null)
        {
            undoObstacleButton.interactable = obstacleManager.ObstacleCount > 0;
        }

        if (clearObstaclesButton != null && obstacleManager != null)
        {
            clearObstaclesButton.interactable = obstacleManager.ObstacleCount > 0;
        }
    }

    private void SetButtonColor(Button button, bool isSelected)
    {
        if (button == null)
            return;

        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage != null)
        {
            buttonImage.color = isSelected ? selectedButtonColor : defaultButtonColor;
        }
    }

    private void SetObstacleButtonColor(Button button, bool isSelected)
    {
        if (button == null)
            return;

        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage != null)
        {
            buttonImage.color = isSelected ? selectedButtonColor : obstacleButtonColor;
        }
    }

    private void UpdateStatusText()
    {
        if (statusText == null || placementManager == null)
            return;

        GameObject target = placementManager.GetTargetPoint();
        GameObject player = placementManager.GetPlayer();

        if (target == null && player == null)
        {
            statusText.text = "扫描地面，点击放置目标点";
        }
        else if (target != null && player == null)
        {
            statusText.text = "目标点已放置，点击放置玩家";
        }
        else if (target != null && player != null)
        {
            int obstacleCount = obstacleManager != null ? obstacleManager.ObstacleCount : 0;
            if (obstacleCount > 0)
            {
                statusText.text = $"目标点/玩家已放置，障碍物：{obstacleCount}个";
            }
            else
            {
                statusText.text = "目标点/玩家已放置，可放置障碍物测试避障";
            }
        }
    }

    private void UpdateObstacleCount()
    {
        if (obstacleCountText == null || obstacleManager == null)
            return;

        obstacleCountText.text = $"障碍物：{obstacleManager.ObstacleCount}";
    }

    private void OnResetButtonClicked()
    {
        if (placementManager != null)
        {
            placementManager.ResetPlacement();
        }

        if (distanceManager != null)
        {
            distanceManager.Reset();
        }

        if (distanceText != null)
        {
            distanceText.text = "距离：--";
        }
    }

    private void OnTargetModeButtonClicked()
    {
        if (placementManager != null)
        {
            placementManager.SetPlacementMode(ARPlacementManager.PlacementMode.TargetPoint);
        }
    }

    private void OnPlayerModeButtonClicked()
    {
        if (placementManager != null)
        {
            placementManager.SetPlacementMode(ARPlacementManager.PlacementMode.Player);
        }
    }

    private void OnObstacleModeButtonClicked()
    {
        if (placementManager != null)
        {
            placementManager.SetPlacementMode(ARPlacementManager.PlacementMode.Obstacle);
        }
    }

    private void OnClearObstaclesButtonClicked()
    {
        if (obstacleManager != null)
        {
            obstacleManager.ClearAllObstacles();
        }
    }

    private void OnUndoObstacleButtonClicked()
    {
        if (obstacleManager != null)
        {
            obstacleManager.RemoveLastObstacle();
        }
    }

    private void HandleTargetPointPlaced(GameObject target)
    {
        UpdateUI();
    }

    private void HandlePlayerPlaced(GameObject player)
    {
        UpdateUI();
    }

    private void HandleObstaclePlaced(GameObject obstacle)
    {
        UpdateUI();
    }

    private void HandleObstaclesChanged()
    {
        UpdateUI();
    }

    private void HandleDistanceUpdated(float distance)
    {
        if (distanceText != null && obstacleManager == null)
        {
            distanceText.text = $"距离：{FormatDistance(distance)}";
        }
    }

    private void HandlePathDistanceUpdated(float pathDistance)
    {
        if (distanceText != null)
        {
            distanceText.text = $"路径距离：{FormatDistance(pathDistance)}";
        }
    }

    private string FormatDistance(float distance)
    {
        if (distance >= 1f)
        {
            return $"{distance:F2} 米";
        }
        else
        {
            return $"{distance * 100:F0} 厘米";
        }
    }
}
