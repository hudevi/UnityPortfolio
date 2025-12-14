using UnityEngine;
using UnityEngine.InputSystem; // New Input System

[RequireComponent(typeof(CharacterController))]
public class CharacterBehavior : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float jumpHeight = 1.5f;
    public float gravity = -9.81f;

    [Header("Mouse Look")]
    public float mouseSensitivity = 200f;
    public bool lockCursor = true;
    public bool invertY = false;
    [Tooltip("Assign the player camera (child). If left null, will auto-find a Camera in children.")]
    public Transform cameraPivot;

    [Header("Input (New System)")]
    [Tooltip("Vector2: x=AD/LeftRight, y=WS/UpDown")] public InputActionReference moveAction;
    [Tooltip("Vector2: x=Mouse/Gamepad X, y=Mouse/Gamepad Y")] public InputActionReference lookAction;
    [Tooltip("Button action for jumping")] public InputActionReference jumpAction;

    private CharacterController controller;
    private float verticalVelocity;
    private float yaw;
    private float pitch; // track vertical look separately

    public Animator animator; // Reference to the Animator component

    void Awake()
    {
        // Get the Animator and Rigidbody components
        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();

        if (cameraPivot == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraPivot = cam.transform;
        }
    }

    void Start()
    {
        yaw = transform.eulerAngles.y;

        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void OnEnable()
    {
        // Ensure actions are enabled when this component is active
        if (moveAction != null && moveAction.action != null) moveAction.action.Enable();
        if (lookAction != null && lookAction.action != null) lookAction.action.Enable();
        if (jumpAction != null && jumpAction.action != null) jumpAction.action.Enable();
    }

    void OnDisable()
    {
        // Disable actions to avoid leaks
        if (moveAction != null && moveAction.action != null) moveAction.action.Disable();
        if (lookAction != null && lookAction.action != null) lookAction.action.Disable();
        if (jumpAction != null && jumpAction.action != null) jumpAction.action.Disable();
    }

    void Update()
    {
        // Mouse/Stick look from New Input System (classic FPS: yaw on body, pitch on camera)
        Vector2 lookDelta = Vector2.zero;
        if (lookAction != null && lookAction.action != null)
        {
            lookDelta = lookAction.action.ReadValue<Vector2>();
        }

        float mouseX = lookDelta.x * mouseSensitivity * Time.deltaTime; // frame-rate independence similar to old code
        float mouseY = lookDelta.y * mouseSensitivity * Time.deltaTime;
        yaw += mouseX;
        float ySign = invertY ? 1f : -1f; // standard FPS: moving input up gives negative pitch (look up)
        pitch += ySign * mouseY;
        pitch = Mathf.Clamp(pitch, -90f, 90f);

        // Apply yaw to the character (horizontal only)
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        // Apply pitch to the camera pivot (local)
        if (cameraPivot != null)
        {
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        // Move input (WASD/LeftStick) via New Input System
        Vector2 moveVec = Vector2.zero;
        if (moveAction != null && moveAction.action != null)
        {
            moveVec = moveAction.action.ReadValue<Vector2>();
        }
        Vector3 localMove = new Vector3(moveVec.x, 0f, moveVec.y);
        if (localMove.sqrMagnitude > 1f) localMove.Normalize();

        Vector3 worldMove = transform.TransformDirection(localMove) * moveSpeed;

        // Gravity & Jump
        if (controller.isGrounded)
        {
            verticalVelocity = -1f; // keep grounded
            bool doJump = false;
            if (jumpAction != null && jumpAction.action != null)
            {
                // Prefer "triggered" for button press events across devices
                doJump = jumpAction.action.triggered;
            }
            if (doJump)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        // Apply motion
        Vector3 motion = worldMove * Time.deltaTime;
        motion.y = verticalVelocity * Time.deltaTime;
        controller.Move(motion);

        // Update animator with speed
        if (animator != null)
        {
            float speed = motion.magnitude;
            animator.SetFloat("speed", speed);
        }

        // Optional: release cursor with Esc (kept using legacy KeyCode; works alongside new system)
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
