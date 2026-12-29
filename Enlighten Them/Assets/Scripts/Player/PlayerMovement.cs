using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 5f;

    [Header("Animation")]
    [SerializeField] private Animator anim;

    [Header("Visual Effects")]
    [SerializeField] private Transform glowQuad;

    private Rigidbody rb;
    private Vector2 movementInput;
    private Vector3 movementRight = Vector3.right;
    private Vector3 movementForward = Vector3.forward;
    private Quaternion initialVisualRotation;
    private Quaternion initialGlowRotation;

    private bool movementEnabled = true;
    private bool back;
    private int faceDir = 1;

    public bool IsMovementEnabled => movementEnabled;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (anim == null)
            anim = GetComponentInChildren<Animator>();

        if (anim != null)
            initialVisualRotation = anim.transform.localRotation;

        if (glowQuad != null)
            initialGlowRotation = glowQuad.localRotation;
    }

    private void Update()
    {
        ReadMovementInput();
        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        ApplyMovement();
    }

    private void ReadMovementInput()
    {
        if (!movementEnabled)
        {
            movementInput = Vector2.zero;
            return;
        }

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        movementInput = new Vector2(horizontal, vertical);

        // Prevent diagonal movement from being faster.
        if (movementInput.sqrMagnitude > 1f)
            movementInput.Normalize();
    }

    private void ApplyMovement()
    {
        if (!movementEnabled)
        {
            rb.velocity = Vector3.zero;
            return;
        }

        Vector3 direction = movementRight * movementInput.x +
            movementForward * movementInput.y;
        rb.velocity = direction * speed;
    }

    public void SetCameraOrientation(Vector3 cameraRight, Quaternion orbitRotation)
    {
        Vector3 groundRight = Vector3.ProjectOnPlane(cameraRight, Vector3.up);
        if (groundRight.sqrMagnitude > 0.0001f)
        {
            movementRight = groundRight.normalized;
            movementForward = Vector3.Cross(movementRight, Vector3.up);
        }

        // Apply the same world-space orbit to each visual's authored rotation.
        if (anim != null && anim.transform != transform)
            ApplyVisualOrbit(anim.transform, initialVisualRotation, orbitRotation);

        if (glowQuad != null && glowQuad != transform)
            ApplyVisualOrbit(glowQuad, initialGlowRotation, orbitRotation);
    }

    private static void ApplyVisualOrbit(
        Transform visual,
        Quaternion initialLocalRotation,
        Quaternion orbitRotation)
    {
        Quaternion parentRotation = visual.parent != null
            ? visual.parent.rotation
            : Quaternion.identity;
        visual.localRotation = Quaternion.Inverse(parentRotation) *
            orbitRotation * parentRotation * initialLocalRotation;
    }

    private void UpdateAnimation()
    {
        if (anim == null)
            return;

        bool isMoving =
            movementInput.sqrMagnitude > 0.001f;

        anim.SetBool("Move", isMoving);

        if (!isMoving)
            return;

        float horizontal = movementInput.x;
        float vertical = movementInput.y;

        if (Mathf.Abs(vertical) > 0.001f)
        {
            back = vertical > 0f;
            anim.SetBool("Back", back);
        }

        if (Mathf.Abs(horizontal) > 0.001f)
        {
            faceDir = horizontal > 0f ? 1 : -1;

            int visualDirection =
                back ? faceDir : -faceDir;

            Vector3 visualScale =
                anim.transform.localScale;

            visualScale.x =
                Mathf.Abs(visualScale.x) * visualDirection;

            anim.transform.localScale = visualScale;
        }
    }

    public void SetMovementEnabled(bool value)
    {
        movementEnabled = value;

        if (movementEnabled)
            return;

        movementInput = Vector2.zero;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (anim != null)
            anim.SetBool("Move", false);
    }

    private void OnDisable()
    {
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (anim != null)
            anim.SetBool("Move", false);
    }
}
