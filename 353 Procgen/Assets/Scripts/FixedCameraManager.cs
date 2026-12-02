using System.Collections.Generic;
using UnityEngine;

public class FixedCameraManager : MonoBehaviour
{
    public static FixedCameraManager Instance { get; private set; }

    [Header("Player Target")]
    public Transform playerTarget;
    public Vector3 targetOffset = new Vector3(0f, 1.2f, 0f);

    [Header("No Signal UI & Fallback")]
    public GameObject noSignalOverlay;
    public Camera fallbackCamera;

    private readonly List<FixedDungeonCamera> _cameras = new List<FixedDungeonCamera>();
    private FixedDungeonCamera _currentCamera;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void RegisterCamera(FixedDungeonCamera cameraNode)
    {
        if (cameraNode != null && !_cameras.Contains(cameraNode))
        {
            _cameras.Add(cameraNode);
        }
    }

    public void UnregisterCamera(FixedDungeonCamera cameraNode)
    {
        _cameras.Remove(cameraNode);
        if (_currentCamera == cameraNode)
        {
            _currentCamera = null;
        }
    }

    private void LateUpdate()
    {
        if (playerTarget == null)
        {
            ShowNoSignal();
            return;
        }

        Vector3 aimPoint = playerTarget.position + targetOffset;
        FixedDungeonCamera bestCamera = null;
        int bestPriority = int.MinValue;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < _cameras.Count; i++)
        {
            FixedDungeonCamera candidate = _cameras[i];
            if (candidate == null || !candidate.isActiveAndEnabled)
            {
                continue;
            }

            if (candidate.CanSeeTarget(aimPoint, out float dist))
            {
                bool higherPriority = candidate.priority > bestPriority;
                bool samePriorityCloser = candidate.priority == bestPriority && dist < bestDistance;

                if (higherPriority || samePriorityCloser)
                {
                    bestCamera = candidate;
                    bestPriority = candidate.priority;
                    bestDistance = dist;
                }
            }
        }

        if (bestCamera != null)
        {
            SwitchToCamera(bestCamera);
        }
        else
        {
            ShowNoSignal();
        }
    }

    private void SwitchToCamera(FixedDungeonCamera nextCam)
    {
        if (_currentCamera != null && _currentCamera != nextCam)
        {
            _currentCamera.SetActiveCamera(false);
        }

        _currentCamera = nextCam;
        _currentCamera.SetActiveCamera(true);

        if (fallbackCamera != null)
        {
            fallbackCamera.enabled = false;
        }

        if (noSignalOverlay != null && noSignalOverlay.activeSelf)
        {
            noSignalOverlay.SetActive(false);
        }
    }

    private void ShowNoSignal()
    {
        if (_currentCamera != null)
        {
            _currentCamera.SetActiveCamera(false);
            _currentCamera = null;
        }

        if (fallbackCamera != null && !fallbackCamera.enabled)
        {
            fallbackCamera.enabled = true;
        }

        if (noSignalOverlay != null && !noSignalOverlay.activeSelf)
        {
            noSignalOverlay.SetActive(true);
        }
    }
}