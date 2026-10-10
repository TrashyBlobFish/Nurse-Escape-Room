using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour
{
    // Component References
    [Header("Component References")]
    private Rigidbody rb;
    private PlayerInput playerInput;

    // Other References
    [Header("Other References")]
    [SerializeField] private Transform playerCamera;

    // Input Actions
    private InputAction lookAction; // Reference to the Move input action

    // Look Variables
    [Header("Look Settings")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float controllerSensitivity = 180f;
    [SerializeField] private float maxLookAngle = 90f; // How far up the player is allowed to look
    [SerializeField] private float minLookAngle = -90f; // How far down the player is allowed to look

    // Runtime Variables
    private float yaw;
    private float pitch;

    private void Awake()
    {
        // Assign the component references
        rb = GetComponent<Rigidbody>();
        playerInput = GetComponent<PlayerInput>();

        // Assign the input actions
        lookAction = playerInput.actions["Look"];

        // Initialize Yaw and Pitch
        yaw = transform.eulerAngles.y;
        pitch = 0f;
    }

    private void Start()
    {
        // Lock the cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        // Get the raw input vector from the Look action
        Vector2 rawLookInput = lookAction.ReadValue<Vector2>();

        Vector2 lookInput;

        if (playerInput.currentControlScheme == "Keyboard&Mouse")
        {
            lookInput = rawLookInput * mouseSensitivity;
        }
        else if (playerInput.currentControlScheme == "Gamepad")
        {
            lookInput = rawLookInput * controllerSensitivity * Time.deltaTime;
        }
        else
        {
            lookInput = Vector2.zero;
            Debug.Log("[PlayerLook] ERROR: No player input control scheme found.");
        }

        // Will be used to rotate the player horizontally
        yaw += lookInput.x;

        // Will be used to rotate the camera vertically
        pitch -= lookInput.y;

        // Clamp the pitch to prevent the player from looking too far up or down
        pitch = Mathf.Clamp(pitch, minLookAngle, maxLookAngle);

        // Apply vertical look rotation to the player camera
        playerCamera.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void FixedUpdate()
    {
        Quaternion targetRotation = Quaternion.Euler(0f, yaw, 0f);
        rb.MoveRotation(targetRotation);
    }
}
