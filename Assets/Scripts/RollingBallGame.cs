using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class RollingBallGame : MonoBehaviour
{
    [SerializeField] private Vector3 cameraOffset = new(0f, 6f, -8f);
    [SerializeField] private float moveForce = 30f;
    [SerializeField] private float jumpImpulse = 6f;
    [SerializeField] private float maxSpeed = 10f;
    [SerializeField] private float groundCheckDistance = 0.7f;

    private InputAction moveAction;
    private InputAction jumpAction;
    private Rigidbody ballRigidbody;
    private Transform ballTransform;

    private void Awake()
    {
        EnsureSceneObjects();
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

    private void FixedUpdate()
    {
        if (ballRigidbody == null || moveAction == null)
        {
            return;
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

        if (jumpAction != null && jumpAction.WasPressedThisFrame() && IsGrounded())
        {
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

    private void EnsureSceneObjects()
    {
        GameObject ground = GameObject.Find("Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(20f, 1f, 20f);
            ApplyColor(ground, new Color(0.27f, 0.31f, 0.24f));
        }

        GameObject ball = GameObject.Find("PlayerBall");
        if (ball == null)
        {
            ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "PlayerBall";
            ball.transform.position = new Vector3(0f, 1f, 0f);
            ApplyColor(ball, new Color(0.89f, 0.45f, 0.22f));

            Rigidbody rb = ball.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.linearDamping = 0.4f;
            rb.angularDamping = 0.05f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        ballTransform = ball.transform;
        ballRigidbody = ball.GetComponent<Rigidbody>();
    }

    private bool IsGrounded()
    {
        if (ballTransform == null)
        {
            return false;
        }

        return Physics.SphereCast(ballTransform.position, 0.45f, Vector3.down, out _, groundCheckDistance);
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

    private static void ApplyColor(GameObject target, Color color)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            return;
        }

        Material material = new(shader)
        {
            color = color
        };

        renderer.sharedMaterial = material;
    }
}
