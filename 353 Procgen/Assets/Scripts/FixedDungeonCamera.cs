using UnityEngine;

public class FixedDungeonCamera : MonoBehaviour
{
    [Header("Camera & Purview Settings")]
    public Camera cam;
    public float maxViewDistance = 16f;
    [Range(0f, 0.25f)] public float viewportPadding = 0.02f;
    public int priority = 0;
    public LayerMask occlusionMask;

    private void Awake()
    {
        if (cam == null)
        {
            cam = GetComponent<Camera>();
        }

        if (cam != null)
        {
            cam.enabled = false;
        }
    }

    private void OnEnable()
    {
        FixedCameraManager.Instance?.RegisterCamera(this);
    }

    private void OnDisable()
    {
        FixedCameraManager.Instance?.UnregisterCamera(this);
    }

    public bool CanSeeTarget(Vector3 targetWorldPos, out float distance)
    {
        distance = float.MaxValue;
        if (cam == null)
        {
            return false;
        }

        Vector3 origin = cam.transform.position;
        Vector3 toTarget = targetWorldPos - origin;
        distance = toTarget.magnitude;

        if (distance <= 0.001f || distance > maxViewDistance)
        {
            return false;
        }

        Vector3 viewport = cam.WorldToViewportPoint(targetWorldPos);
        if (viewport.z <= 0f)
        {
            return false;
        }

        float minBound = -viewportPadding;
        float maxBound = 1f + viewportPadding;
        if (viewport.x < minBound || viewport.x > maxBound ||
            viewport.y < minBound || viewport.y > maxBound)
        {
            return false;
        }

        // Ray/line check: if something on occlusionMask blocks the line, player is out of purview
        if (Physics.Linecast(origin, targetWorldPos, occlusionMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    public void SetActiveCamera(bool active)
    {
        if (cam != null && cam.enabled != active)
        {
            cam.enabled = active;
        }
    }
}