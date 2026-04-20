using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class RollingBallGame : MonoBehaviour
{
    [SerializeField] private Rigidbody ballRigidbody;
    [SerializeField] private Vector3 cameraOffset = new(0f, 6f, -8f);
    [SerializeField] private float moveForce = 30f;
    [SerializeField] private float jumpImpulse = 6f;
    [SerializeField] private float maxSpeed = 10f;
    [SerializeField] private float groundCheckDistance = 0.7f;
    [SerializeField] private float coyoteTime = 0.15f;
    [SerializeField] private float jumpBufferTime = 0.15f;

    private InputAction moveAction;
    private InputAction jumpAction;
    private Transform ballTransform;
    private float lastGroundedTime = float.NegativeInfinity;
    private float jumpPressedTime = float.NegativeInfinity;

    private void Awake()
    {
        ResolveReferences();
        CacheActions();
        SnapCameraToBall();
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        jumpAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        jumpAction?.Disable();
    }

    private void Update()
    {
        if (jumpAction != null && jumpAction.WasPressedThisFrame())
        {
            jumpPressedTime = Time.time;
        }
    }

    private void FixedUpdate()
    {
        if (ballRigidbody == null || moveAction == null)
        {
            return;
        }

        bool isGrounded = IsGrounded();
        if (isGrounded)
        {
            lastGroundedTime = Time.time;
        }

        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 moveInput = new(input.x, 0f, input.y);

        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = transform.right;
        right.y = 0f;
        right.Normalize();

        Vector3 force = (forward * moveInput.z + right * moveInput.x) * moveForce;

        if (force.sqrMagnitude > 0f)
        {
            Vector3 planarVelocity = new(ballRigidbody.linearVelocity.x, 0f, ballRigidbody.linearVelocity.z);
            bool underTopSpeed = planarVelocity.magnitude < maxSpeed;
            bool reversingDirection = Vector3.Dot(planarVelocity, force.normalized) < 0f;

            if (underTopSpeed || reversingDirection)
            {
                ballRigidbody.AddForce(force, ForceMode.Acceleration);
            }
        }

        bool canUseBufferedJump = Time.time - jumpPressedTime <= jumpBufferTime;
        bool canUseCoyoteTime = Time.time - lastGroundedTime <= coyoteTime;

        if (canUseBufferedJump && canUseCoyoteTime)
        {
            jumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;

            Vector3 velocity = ballRigidbody.linearVelocity;
            if (velocity.y < 0f)
            {
                velocity.y = 0f;
                ballRigidbody.linearVelocity = velocity;
            }

            ballRigidbody.AddForce(Vector3.up * jumpImpulse, ForceMode.Impulse);
        }
    }

    private void LateUpdate()
    {
        if (ballTransform == null)
        {
            return;
        }

        transform.position = ballTransform.position + cameraOffset;
        transform.LookAt(ballTransform.position + Vector3.up * 0.5f);
    }

    private void CacheActions()
    {
        moveAction = InputSystem.actions?.FindAction("Move");
        jumpAction = InputSystem.actions?.FindAction("Jump");
    }

    private void ResolveReferences()
    {
        if (ballRigidbody == null)
        {
            GameObject ball = GameObject.Find("PlayerBall");
            if (ball != null)
            {
                ballRigidbody = ball.GetComponent<Rigidbody>();
            }
        }

        if (ballRigidbody == null)
        {
            Debug.LogWarning("RollingBallGame could not find PlayerBall with a Rigidbody in the scene.", this);
            return;
        }

        ballTransform = ballRigidbody.transform;
    }

    private bool IsGrounded()
    {
        if (ballTransform == null)
        {
            return false;
        }

        Vector3 castOrigin = ballTransform.position + Vector3.up * 0.05f;
        return Physics.SphereCast(
            castOrigin,
            0.45f,
            Vector3.down,
            out _,
            groundCheckDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
    }

    private void SnapCameraToBall()
    {
        if (ballTransform == null)
        {
            return;
        }

        transform.position = ballTransform.position + cameraOffset;
        transform.LookAt(ballTransform.position + Vector3.up * 0.5f);
    }
}
