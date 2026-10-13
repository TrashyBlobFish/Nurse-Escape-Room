using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : NetworkBehaviour
{
    // Component References
    [Header("Component References")]
    [SerializeField] private Camera playerCamera; // Reference to the player's camera
    private Rigidbody rb;
    private PlayerInput playerInput;
    private NetworkObject rootNetworkObject;

    // Input Actions
    private InputAction moveAction; // Reference to the Move input action

    // Movement Variables
    [Header("Movement Settings")]
    [SerializeField] private float maxTargetSpeed = 4f; // How fast the player should move at maximum input
    [SerializeField] private float accelerationForce = 15f; // How strongly the player accelerates to reach the target speed when going slower than the target speed
    [SerializeField] private float decelerationForce = 10f; // How strongly the player decelerates to reach the target speed when going faster than the target speed
    [SerializeField] private float sidewaysCorrectionForce = 20f; // How strongly the player corrects sideways drift when moving

    // Input Variables
    [Header("Input Settings")]
    private float inputDeadzone = 0.1f;
    private float horizontalInput;
    private float verticalInput;

    // Runtime Variables
    Vector3 moveDirection;

    private void Awake()
    {
        rootNetworkObject = GetComponent<NetworkObject>();
        rb = GetComponent<Rigidbody>();
        playerInput = GetComponent<PlayerInput>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            // Remote copies must not claim any input devices
            playerInput.enabled = false;
            if (playerCamera != null) playerCamera.gameObject.SetActive(false);
            return;
        }

        // Never let Unity switch this player to a gamepad or other device
        playerInput.neverAutoSwitchControlSchemes = true;

        // Pair this player with the keyboard and mouse only
        playerInput.SwitchCurrentControlScheme("Keyboard&Mouse", Keyboard.current, Mouse.current);

        // Grab the action after the scheme is set up
        moveAction = playerInput.actions["Move"];
    }

    private void Update()
    {
        if (!IsOwner) return;

        GetMoveInput();

        Debug.Log($"scheme: {playerInput.currentControlScheme} | map: {playerInput.currentActionMap?.name} | " +
                  $"raw: {moveAction.ReadValue<Vector2>()} | kinematic: {rb.isKinematic}");
    }

    private void FixedUpdate()
    {
        if (!IsOwner) return;

        MovePlayer();
    }

    private void GetMoveInput()
    {
        // Get the raw input vector from the Move action
        Vector2 raw = moveAction.ReadValue<Vector2>();

        if (raw.magnitude < inputDeadzone)
        {
            raw = Vector2.zero; // Ignore small inputs in the deadzone
        }
        else
        {
            raw = raw.normalized * ((raw.magnitude - inputDeadzone) / (1 - inputDeadzone)); // Instead of just ignoring input below deadzone which would cause a sudden jump to partial speed when crossing the deadzone, apply a "scaled deadzone" so movement ramps smoothly from 0 to 1 starting at the deadzone threshold
        }

        horizontalInput = raw.x;
        verticalInput   = raw.y;
    }

    private void MovePlayer()
    {
        // Calculate movement direction and input strength
        Vector2 moveInputVector = new Vector2(horizontalInput, verticalInput); // Construct the move input vector from horizontalInput and verticalInput (with deadzone already applied)
        float inputMagnitude = Mathf.Clamp01(moveInputVector.magnitude); // Get the magnitude of the moveInputVector, clamped to 0-1
        moveDirection = transform.forward * verticalInput + transform.right * horizontalInput; // Calculate the direction the player should move in based on the input and player facing direction

        // Calculate the current target speed based on input magnitude (supports analog input like joysticks) - faster when input is stronger, and slower when input is weaker - equal to maxTargetSpeed at maximum input
        float currentTargetSpeed = maxTargetSpeed * inputMagnitude;

        // Get current velocity in XZ (ignore Y for ground movement)
        Vector3 currentVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (inputMagnitude > inputDeadzone) // Player is trying to move
        {
            // Normalize move direction for consistent speed regardless of diagonal movement
            Vector3 targetDirection = moveDirection.normalized;

            // Calculate current speed in the target direction
            float currentForwardSpeed = Vector3.Dot(currentVelocity, targetDirection);

            // Calculate speed difference
            float speedDifference = currentTargetSpeed - currentForwardSpeed;

            // Apply acceleration or deceleration force in the movement direction
            if (speedDifference > 0) // Need to speed up
            {
                Vector3 accelerationVector = targetDirection * accelerationForce * speedDifference; // Calculate the vector in which to accelerate the player
                rb.AddForce(accelerationVector, ForceMode.Acceleration); // Apply that acceleration
            }
            else if (speedDifference < 0) // Need to slow down
            {
                Vector3 decelerationVector = targetDirection * decelerationForce * speedDifference; // Calculate the vector in which to decelerate the player
                rb.AddForce(decelerationVector, ForceMode.Acceleration); // Apply that deceleration
            }

            // Cancel sideways drift - apply force to counteract movement perpendicular to intended direction
            Vector3 rightDirection = Vector3.Cross(Vector3.up, targetDirection);
            float sidewaysSpeed = Vector3.Dot(currentVelocity, rightDirection);
            if (Mathf.Abs(sidewaysSpeed) > 0.1f) // Apply sideways correction only if drifting more than a small threshold
            {
                Vector3 sidewaysCorrectionVector = -rightDirection * sidewaysSpeed * sidewaysCorrectionForce;
                rb.AddForce(sidewaysCorrectionVector, ForceMode.Acceleration);
            }
        }
        else // No input - apply deceleration
        {
            float currentSpeed = currentVelocity.magnitude;
            if (currentSpeed > 0.1f) // Only apply forces if moving faster than threshold
            {
                // Apply deceleration proportional to current speed for smoother stopping
                Vector3 decelerationVector = -currentVelocity.normalized * decelerationForce * currentSpeed;
                rb.AddForce(decelerationVector, ForceMode.Acceleration);
            }
        }
    }
}