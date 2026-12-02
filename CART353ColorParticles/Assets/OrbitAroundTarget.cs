using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OrbitAroundTarget : MonoBehaviour
{
    [Header("Target & Distance")]
    public Transform target;
    public float distance = 14f;
    public float minDistance = 4f;
    public float maxDistance = 30f;
    public float zoomSpeed = 5f;

    [Header("Rotation")]
    public float yawSpeed = 180f;
    public float pitchSpeed = 120f;
    public float minPitch = -80f;
    public float maxPitch = 80f;
    public float smoothTime = 0.08f;

    [Header("Initial Angles")]
    public float startYaw = 35f;
    public float startPitch = 20f;

    private float _currentYaw;
    private float _currentPitch;
    private float _currentDistance;

    private float _targetYaw;
    private float _targetPitch;
    private float _targetDistance;

    private float _yawVelocity;
    private float _pitchVelocity;
    private float _distanceVelocity;

    private Vector2 _lastPointerPos;
    private bool _isDragging;

    private void Start()
    {
        _currentYaw = _targetYaw = startYaw;
        _currentPitch = _targetPitch = Mathf.Clamp(startPitch, minPitch, maxPitch);
        _currentDistance = _targetDistance = Mathf.Clamp(distance, minDistance, maxDistance);
        ApplyTransform();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        HandlePointerInput();
        HandleZoomInput();

        _currentYaw = Mathf.SmoothDampAngle(_currentYaw, _targetYaw, ref _yawVelocity, smoothTime);
        _currentPitch = Mathf.SmoothDamp(_currentPitch, _targetPitch, ref _pitchVelocity, smoothTime);
        _currentDistance = Mathf.SmoothDamp(_currentDistance, _targetDistance, ref _distanceVelocity, smoothTime);

        ApplyTransform();
    }

    private void HandlePointerInput()
    {
        // Mouse left-drag or single touch drag
        if (Input.GetMouseButtonDown(0))
        {
            _isDragging = true;
            _lastPointerPos = Input.mousePosition;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            _isDragging = false;
        }

        if (_isDragging && Input.GetMouseButton(0))
        {
            Vector2 currentPos = Input.mousePosition;
            Vector2 delta = currentPos - _lastPointerPos;
            _lastPointerPos = currentPos;

            // Normalize roughly to screen height so sensitivity stays consistent across resolutions
            float normX = delta.x / Mathf.Max(Screen.height, 1);
            float normY = delta.y / Mathf.Max(Screen.height, 1);

            _targetYaw += normX * yawSpeed * 3f;
            _targetPitch -= normY * pitchSpeed * 3f;
            _targetPitch = Mathf.Clamp(_targetPitch, minPitch, maxPitch);
        }
    }

    private void HandleZoomInput()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            _targetDistance -= scroll * zoomSpeed;
            _targetDistance = Mathf.Clamp(_targetDistance, minDistance, maxDistance);
        }
    }

    private void ApplyTransform()
    {
        Quaternion rotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
        Vector3 offset = rotation * new Vector3(0f, 0f, -_currentDistance);
        transform.position = target.position + offset;
        transform.LookAt(target.position);
    }
}