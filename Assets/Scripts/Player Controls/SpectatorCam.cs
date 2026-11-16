using UnityEngine;
using UnityEngine.InputSystem;

public class SpectatorCam : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 10f;

    [Header("Look")]
    public float mouseSensitivity = 0.1f;
    public float maxLookAngle = 89f;

    private float yaw;
    private float pitch;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;

        LockCursor(true);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;

        // Escape frees the cursor, left click locks it again
        if (keyboard.escapeKey.wasPressedThisFrame) LockCursor(false);
        if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);

        // Only look and move while the cursor is locked
        if (Cursor.lockState != CursorLockMode.Locked) return;

        // Mouse look
        Vector2 delta = mouse.delta.ReadValue();
        yaw += delta.x * mouseSensitivity;
        pitch -= delta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        // WASD movement (relative to where the camera faces)
        Vector3 move = Vector3.zero;
        if (keyboard.wKey.isPressed) move += transform.forward;
        if (keyboard.sKey.isPressed) move -= transform.forward;
        if (keyboard.dKey.isPressed) move += transform.right;
        if (keyboard.aKey.isPressed) move -= transform.right;

        // Space up, Shift down (world space)
        if (keyboard.spaceKey.isPressed) move += Vector3.up;
        if (keyboard.leftShiftKey.isPressed) move += Vector3.down;

        transform.position += move.normalized * moveSpeed * Time.deltaTime;
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
