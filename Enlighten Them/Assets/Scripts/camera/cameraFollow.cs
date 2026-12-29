using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("玩家下面的 CameraTarget 空物体")]
    [SerializeField] private Transform target;

    [Header("Position")]
    [Tooltip("启动时自动记录相机和目标之间的距离")]
    [SerializeField] private bool captureOffsetOnStart = true;

    [SerializeField] private Vector3 offset;

    [Header("Smoothing")]
    [Min(0.01f)]
    [SerializeField] private float smoothTime = 0.15f;

    [Tooltip("限制相机追赶速度。数值越高，限制越不明显")]
    [Min(0f)]
    [SerializeField] private float maxFollowSpeed = 100f;

    [Header("Orbit")]
    [SerializeField] private bool enableOrbit;
    [SerializeField, Range(0f, 90f)] private float maxOrbitAngle = 90f;
    [SerializeField, Min(0f)] private float orbitSensitivity = 4f;
    [SerializeField] private KeyCode resetViewKey = KeyCode.R;
    [SerializeField, Min(0.01f)] private float resetSmoothTime = 0.2f;

    private PlayerMovement targetMovement;
    private Quaternion defaultRotation;
    private Vector3 followPosition;
    private Vector3 followVelocity;
    private float orbitAngle;
    private float resetVelocity;
    private bool isOrbitDragging;
    private bool isResettingView;
    private bool orbitInputWasAvailable;

    private void Start()
    {
        if (target == null)
        {
            Debug.LogError(
                "CameraFollow has no target assigned.",
                this
            );

            enabled = false;
            return;
        }

        if (captureOffsetOnStart)
        {
            offset = transform.position - target.position;
        }

        targetMovement = target.GetComponentInParent<PlayerMovement>();
        defaultRotation = transform.rotation;
        followPosition = transform.position - offset;
        orbitInputWasAvailable = CanReadOrbitInput();
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        if (enableOrbit)
            UpdateOrbit();

        followPosition = Vector3.SmoothDamp(
            followPosition,
            target.position,
            ref followVelocity,
            smoothTime,
            maxFollowSpeed
        );

        ApplyView();
    }

    private bool CanReadOrbitInput()
    {
        return Application.isFocused &&
            (targetMovement == null || targetMovement.IsMovementEnabled);
    }

    private void UpdateOrbit()
    {
        bool canReadInput = CanReadOrbitInput();
        if (!canReadInput || !orbitInputWasAvailable)
        {
            isOrbitDragging = false;
            isResettingView = false;
            resetVelocity = 0f;
            orbitInputWasAvailable = canReadInput;
            return;
        }

        if (Input.GetKeyDown(resetViewKey))
        {
            isOrbitDragging = false;
            isResettingView = true;
            resetVelocity = 0f;
        }
        else if (Input.GetMouseButtonDown(1))
        {
            isOrbitDragging = true;
            isResettingView = false;
        }

        if (!Input.GetMouseButton(1))
            isOrbitDragging = false;

        if (isOrbitDragging)
        {
            float mouseDelta = Input.GetAxisRaw("Mouse X");
            orbitAngle = Mathf.Clamp(
                orbitAngle + mouseDelta * orbitSensitivity,
                -maxOrbitAngle,
                maxOrbitAngle
            );
        }

        if (isResettingView)
        {
            orbitAngle = Mathf.SmoothDamp(
                orbitAngle, 0f, ref resetVelocity, resetSmoothTime
            );

            if (Mathf.Abs(orbitAngle) <= 0.05f)
            {
                orbitAngle = 0f;
                isResettingView = false;
            }
        }
    }

    private void ApplyView()
    {
        if (!enableOrbit)
        {
            transform.position = followPosition + offset;
            return;
        }

        Quaternion orbitRotation = Quaternion.AngleAxis(orbitAngle, Vector3.up);
        transform.SetPositionAndRotation(
            followPosition + orbitRotation * offset,
            orbitRotation * defaultRotation
        );

        if (targetMovement != null)
            targetMovement.SetCameraOrientation(transform.right, orbitRotation);
    }

    public void SnapToTarget()
    {
        if (target == null)
            return;

        followVelocity = Vector3.zero;
        followPosition = target.position;
        ApplyView();
    }
}
