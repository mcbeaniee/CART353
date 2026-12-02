using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class DungeonPlayerController : MonoBehaviour
{
    public enum MovementBasis
    {
        WorldAxes,
        LastActiveCameraFlat
    }

    [Header("Input System Actions")]
    [Tooltip("Vector2 action (e.g., Player/Move)")]
    public InputActionReference moveAction;
    [Tooltip("Button action (e.g., Player/Sprint)")]
    public InputActionReference sprintAction;

    [Header("Movement")]
    public float walkSpeed = 4.5f;
    public float sprintSpeed = 7.0f;
    public float turnSpeed = 720f; // Degrees per second
    public float gravity = -20f;
    public MovementBasis movementBasis = MovementBasis.WorldAxes;

    [Header("Camera Integration")]
    public bool registerAsCameraTarget = true;

    private CharacterController _controller;
    private Vector2 _moveInput;
    private bool _sprintHeld;
    private float _verticalVelocity;
    private Transform _cachedCameraTransform;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }

    private void OnEnable()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveAction.action.Enable();
        }

        if (sprintAction != null && sprintAction.action != null)
        {
            sprintAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveAction.action.Disable();
        }

        if (sprintAction != null && sprintAction.action != null)
        {
            sprintAction.action.Disable();
        }
    }

    private void Start()
    {
        if (registerAsCameraTarget && FixedCameraManager.Instance != null && FixedCameraManager.Instance.playerTarget == null)
        {
            FixedCameraManager.Instance.playerTarget = transform;
        }
    }

    private void Update()
    {
        Vector2 rawMove = moveAction != null && moveAction.action != null
            ? moveAction.action.ReadValue<Vector2>()
            : Vector2.zero;

        _moveInput = rawMove;
        if (_moveInput.sqrMagnitude > 1f)
        {
            _moveInput.Normalize();
        }

        _sprintHeld = sprintAction != null && sprintAction.action != null && sprintAction.action.IsPressed();

        if (movementBasis == MovementBasis.LastActiveCameraFlat)
        {
            CacheEnabledCamera();
        }
    }

    private void FixedUpdate()
    {
        Vector3 moveDirection = ComputeMoveDirection();

        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f; // Keeps grounded contact stable on dungeon floors
        }

        _verticalVelocity += gravity * Time.fixedDeltaTime;

        float speed = _sprintHeld ? sprintSpeed : walkSpeed;
        Vector3 horizontalVelocity = moveDirection * speed;

        if (horizontalVelocity.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(horizontalVelocity, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.fixedDeltaTime
            );
        }

        Vector3 finalMotion = horizontalVelocity + Vector3.up * _verticalVelocity;
        _controller.Move(finalMotion * Time.fixedDeltaTime);
    }

    private Vector3 ComputeMoveDirection()
    {
        if (_moveInput.sqrMagnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        if (movementBasis == MovementBasis.LastActiveCameraFlat && _cachedCameraTransform != null)
        {
            Vector3 camForward = _cachedCameraTransform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude > 0.0001f)
            {
                camForward.Normalize();
                Vector3 camRight = new Vector3(camForward.z, 0f, -camForward.x);
                return (camForward * _moveInput.y + camRight * _moveInput.x).normalized;
            }
        }

        // Default: W/Up = +Z, S/Down = -Z, D/Right = +X, A/Left = -X
        return new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
    }

    private void CacheEnabledCamera()
    {
        Camera[] allCams = Camera.allCameras;
        for (int i = 0; i < allCams.Length; i++)
        {
            if (allCams[i] != null && allCams[i].isActiveAndEnabled)
            {
                _cachedCameraTransform = allCams[i].transform;
                return;
            }
        }
    }
}