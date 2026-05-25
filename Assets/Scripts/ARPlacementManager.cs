using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class ARPlacementManager : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField] private ARRaycastManager arRaycastManager;
    [SerializeField] private ARPlaneManager arPlaneManager;
    [SerializeField] private ARAnchorManager arAnchorManager;
    [SerializeField] private ObstacleManager obstacleManager;

    [Header("Placement Prefabs")]
    [SerializeField] private GameObject targetPointPrefab;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject obstaclePrefab;

    [Header("Placement Settings")]
    [SerializeField] private float objectScale = 1f;
    [SerializeField] private float obstacleScale = 1f;
    [SerializeField] private float minPlaneSize = 0.1f;
    [SerializeField] private bool useAnchor = true;

    [Header("Stability Settings")]
    [SerializeField] private float positionLerpSpeed = 8f;
    [SerializeField] private float rotationLerpSpeed = 8f;
    [SerializeField] private float positionThreshold = 0.005f;
    [SerializeField] private float raycastInterval = 0.1f;
    [SerializeField] private int stableFrameCount = 5;

    private GameObject placedTargetPoint;
    private GameObject placedPlayer;

    private ARAnchor targetPointAnchor;
    private ARAnchor playerAnchor;

    private DistanceCalculator distanceCalculator;
    private ARDistanceManager arDistanceManager;

    private bool isStabilizing = false;
    private Vector3 targetStablePosition;
    private Quaternion targetStableRotation;
    private int currentStableFrames = 0;
    private float lastRaycastTime = 0f;

    public enum PlacementMode
    {
        TargetPoint,
        Player,
        Obstacle
    }

    private PlacementMode currentMode = PlacementMode.TargetPoint;

    public System.Action<GameObject> OnTargetPointPlaced;
    public System.Action<GameObject> OnPlayerPlaced;
    public System.Action<GameObject> OnObstaclePlaced;
    public System.Action<bool> OnStabilityChanged;

    private void Awake()
    {
        if (arRaycastManager == null)
            arRaycastManager = GetComponent<ARRaycastManager>();

        if (arPlaneManager == null)
            arPlaneManager = GetComponent<ARPlaneManager>();

        if (arAnchorManager == null)
            arAnchorManager = GetComponent<ARAnchorManager>();

        if (obstacleManager == null)
            obstacleManager = GetComponent<ObstacleManager>();

        distanceCalculator = GetComponent<DistanceCalculator>();
        arDistanceManager = GetComponent<ARDistanceManager>();
    }

    private void Update()
    {
        HandleTouchInput();
        UpdateStableObjects();
    }

    private void HandleTouchInput()
    {
        if (Input.touchCount == 0)
            return;

        Touch touch = Input.GetTouch(0);

        if (touch.phase != TouchPhase.Began)
            return;

        if (IsTouchOverUI(touch.position))
            return;

        if (Time.time - lastRaycastTime < raycastInterval)
            return;

        lastRaycastTime = Time.time;

        List<ARRaycastHit> hits = new List<ARRaycastHit>();

        TrackableType trackableTypes = TrackableType.Planes | TrackableType.PlaneEstimated;

        if (arRaycastManager.Raycast(touch.position, hits, trackableTypes))
        {
            ARRaycastHit bestHit = FindBestHit(hits);

            if (bestHit.trackable is ARPlane plane && IsPlaneValid(plane))
            {
                PlaceObject(bestHit);
            }
        }
    }

    private ARRaycastHit FindBestHit(List<ARRaycastHit> hits)
    {
        ARRaycastHit bestHit = hits[0];
        float bestDistance = float.MaxValue;

        foreach (var hit in hits)
        {
            if (hit.distance < bestDistance)
            {
                bestDistance = hit.distance;
                bestHit = hit;
            }
        }

        return bestHit;
    }

    private bool IsPlaneValid(ARPlane plane)
    {
        if (plane == null)
            return false;

        if (plane.size.x < minPlaneSize || plane.size.y < minPlaneSize)
            return false;

        if (plane.alignment != PlaneAlignment.HorizontalUp &&
            plane.alignment != PlaneAlignment.NotAxisAligned)
            return false;

        return true;
    }

    private bool IsTouchOverUI(Vector2 touchPosition)
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = touchPosition
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        return results.Count > 0;
    }

    private void PlaceObject(ARRaycastHit hit)
    {
        Vector3 position = hit.pose.position;
        Quaternion rotation = hit.pose.rotation;

        switch (currentMode)
        {
            case PlacementMode.TargetPoint:
                PlaceTargetPoint(position, rotation, hit);
                break;
            case PlacementMode.Player:
                PlacePlayer(position, rotation, hit);
                break;
            case PlacementMode.Obstacle:
                PlaceObstacle(position, rotation, hit);
                break;
        }
    }

    private void PlaceTargetPoint(Vector3 position, Quaternion rotation, ARRaycastHit hit)
    {
        if (placedTargetPoint != null)
        {
            Destroy(placedTargetPoint);
            placedTargetPoint = null;
        }

        if (targetPointAnchor != null)
        {
            Destroy(targetPointAnchor.gameObject);
            targetPointAnchor = null;
        }

        if (targetPointPrefab != null)
        {
            GameObject anchorObject = CreateAnchorObject(position, rotation, hit);

            placedTargetPoint = Instantiate(
                targetPointPrefab,
                position,
                rotation
            );

            placedTargetPoint.transform.localScale = Vector3.one * objectScale;

            if (useAnchor && anchorObject != null)
            {
                placedTargetPoint.transform.SetParent(anchorObject.transform, true);
                targetPointAnchor = anchorObject.GetComponent<ARAnchor>();
            }

            StartStabilization(placedTargetPoint, position, rotation);

            OnTargetPointPlaced?.Invoke(placedTargetPoint);
            currentMode = PlacementMode.Player;

            UpdateDistanceReferences();
        }
    }

    private void PlacePlayer(Vector3 position, Quaternion rotation, ARRaycastHit hit)
    {
        if (placedPlayer != null)
        {
            Destroy(placedPlayer);
            placedPlayer = null;
        }

        if (playerAnchor != null)
        {
            Destroy(playerAnchor.gameObject);
            playerAnchor = null;
        }

        if (playerPrefab != null)
        {
            GameObject anchorObject = CreateAnchorObject(position, rotation, hit);

            placedPlayer = Instantiate(
                playerPrefab,
                position,
                rotation
            );

            placedPlayer.transform.localScale = Vector3.one * objectScale;

            if (useAnchor && anchorObject != null)
            {
                placedPlayer.transform.SetParent(anchorObject.transform, true);
                playerAnchor = anchorObject.GetComponent<ARAnchor>();
            }

            StartStabilization(placedPlayer, position, rotation);

            OnPlayerPlaced?.Invoke(placedPlayer);

            UpdateDistanceReferences();
        }
    }

    private void PlaceObstacle(Vector3 position, Quaternion rotation, ARRaycastHit hit)
    {
        if (obstacleManager == null)
        {
            Debug.LogWarning("ObstacleManager is not assigned!");
            return;
        }

        GameObject obstacle = obstacleManager.AddObstacle(position, rotation);

        if (obstacle != null)
        {
            obstacle.transform.localScale = Vector3.one * obstacleScale;

            if (useAnchor)
            {
                GameObject anchorObject = CreateAnchorObject(position, rotation, hit);
                if (anchorObject != null)
                {
                    obstacle.transform.SetParent(anchorObject.transform, true);
                }
            }

            StartStabilization(obstacle, position, rotation);

            OnObstaclePlaced?.Invoke(obstacle);
        }
    }

    private GameObject CreateAnchorObject(Vector3 position, Quaternion rotation, ARRaycastHit hit)
    {
        if (arAnchorManager == null || !useAnchor)
            return null;

        GameObject anchorObj = new GameObject("ARAnchor_Object");
        anchorObj.transform.position = position;
        anchorObj.transform.rotation = rotation;

        ARAnchor anchor = anchorObj.AddComponent<ARAnchor>();

        if (hit.trackable != null)
        {
            anchorObj.transform.SetParent(hit.trackable.transform, true);
        }

        return anchorObj;
    }

    private void StartStabilization(GameObject obj, Vector3 targetPos, Quaternion targetRot)
    {
        if (obj == null)
            return;

        isStabilizing = true;
        targetStablePosition = targetPos;
        targetStableRotation = targetRot;
        currentStableFrames = 0;

        StartCoroutine(StabilizeCoroutine(obj));
    }

    private IEnumerator StabilizeCoroutine(GameObject obj)
    {
        while (currentStableFrames < stableFrameCount && obj != null)
        {
            if (obj == null)
                yield break;

            Vector3 currentPos = obj.transform.position;
            Quaternion currentRot = obj.transform.rotation;

            Vector3 lerpedPos = Vector3.Lerp(currentPos, targetStablePosition, positionLerpSpeed * Time.deltaTime);
            Quaternion lerpedRot = Quaternion.Slerp(currentRot, targetStableRotation, rotationLerpSpeed * Time.deltaTime);

            float positionDiff = Vector3.Distance(currentPos, lerpedPos);

            if (positionDiff < positionThreshold)
            {
                currentStableFrames++;
            }
            else
            {
                currentStableFrames = 0;
            }

            obj.transform.position = lerpedPos;
            obj.transform.rotation = lerpedRot;

            OnStabilityChanged?.Invoke(false);

            yield return null;
        }

        if (obj != null)
        {
            obj.transform.position = targetStablePosition;
            obj.transform.rotation = targetStableRotation;
        }

        isStabilizing = false;
        OnStabilityChanged?.Invoke(true);
    }

    private void UpdateStableObjects()
    {
        if (!isStabilizing)
            return;
    }

    private void UpdateDistanceReferences()
    {
        if (distanceCalculator != null)
        {
            distanceCalculator.SetTargetPoint(placedTargetPoint);
            distanceCalculator.SetPlayer(placedPlayer);
        }

        if (arDistanceManager != null)
        {
            arDistanceManager.SetTargetPoint(placedTargetPoint);
            arDistanceManager.SetPlayer(placedPlayer);
        }
    }

    public void SetPlacementMode(PlacementMode mode)
    {
        currentMode = mode;
    }

    public PlacementMode GetCurrentMode()
    {
        return currentMode;
    }

    public GameObject GetTargetPoint()
    {
        return placedTargetPoint;
    }

    public GameObject GetPlayer()
    {
        return placedPlayer;
    }

    public ObstacleManager GetObstacleManager()
    {
        return obstacleManager;
    }

    public bool IsStabilizing => isStabilizing;

    public void ResetPlacement()
    {
        StopAllCoroutines();

        if (placedTargetPoint != null)
        {
            Destroy(placedTargetPoint);
            placedTargetPoint = null;
        }

        if (placedPlayer != null)
        {
            Destroy(placedPlayer);
            placedPlayer = null;
        }

        if (targetPointAnchor != null)
        {
            Destroy(targetPointAnchor.gameObject);
            targetPointAnchor = null;
        }

        if (playerAnchor != null)
        {
            Destroy(playerAnchor.gameObject);
            playerAnchor = null;
        }

        if (obstacleManager != null)
        {
            obstacleManager.ClearAllObstacles();
        }

        isStabilizing = false;
        currentStableFrames = 0;
        currentMode = PlacementMode.TargetPoint;

        if (distanceCalculator != null)
        {
            distanceCalculator.ClearReferences();
        }

        if (arDistanceManager != null)
        {
            arDistanceManager.Reset();
        }
    }
}
