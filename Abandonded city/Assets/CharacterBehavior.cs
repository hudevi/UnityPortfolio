using UnityEngine;
using UnityEngine.InputSystem; // New Input System

[RequireComponent(typeof(CharacterController))]
public class CharacterBehavior : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float sprintSpeed = 8f;
    public float jumpHeight = 1.5f;
    public float gravity = -9.81f;
    [Tooltip("Extra clearance needed above player to allow jumping")]
    public float ceilingCheckOffset = 0.1f;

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
    [Tooltip("Button action for sprinting (hold to sprint)")] public InputActionReference sprintAction;

    private CharacterController controller;
    private float verticalVelocity;
    private float yaw;
    private float pitch; // track vertical look separately

    public Animator animator; // Reference to the Animator component
    
    [Header("Animation Smoothing")]
    public float speedSmoothTime = 0.1f; // Time to smooth speed changes
    private float currentSpeed;
    private float speedVelocity; // Used by SmoothDamp
    private float currentMoveX;
    private float currentMoveZ;
    private float moveXVelocity; // Used by SmoothDamp for X axis
    private float moveZVelocity; // Used by SmoothDamp for Z axis
    
    [Header("Audio")]
    public AudioClip footstepSound;
    public float footstepVolume = 0.5f;
    private AudioSource audioSource;

    void Awake()
    {
        // Get the Animator and Rigidbody components
        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();

        // Get or add AudioSource component
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        // Configure AudioSource for footsteps (spatial audio)
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f; // 3D sound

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
        if (sprintAction != null && sprintAction.action != null) sprintAction.action.Enable();
    }

    void OnDisable()
    {
        // Disable actions to avoid leaks
        if (moveAction != null && moveAction.action != null) moveAction.action.Disable();
        if (lookAction != null && lookAction.action != null) lookAction.action.Disable();
        if (jumpAction != null && jumpAction.action != null) jumpAction.action.Disable();
        if (sprintAction != null && sprintAction.action != null) sprintAction.action.Disable();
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

        // Check if sprinting
        bool isSprinting = false;
        if (sprintAction != null && sprintAction.action != null)
        {
            isSprinting = sprintAction.action.ReadValue<float>() > 0.5f; // Support both button and axis inputs
        }

        // Apply different speeds to forward and strafe components
        Vector3 worldMove;
        if (isSprinting && localMove.z > 0) // Only sprint when moving forward
        {
            // Apply sprint speed only to forward component
            Vector3 forwardComponent = new Vector3(0, 0, localMove.z) * sprintSpeed;
            Vector3 strafeComponent = new Vector3(localMove.x, 0, 0) * moveSpeed;
            worldMove = transform.TransformDirection(forwardComponent + strafeComponent);
        }
        else
        {
            // Normal movement speed for all directions
            float currentMoveSpeed = moveSpeed;
            
            // Reduce speed when walking backwards
            if (localMove.z < 0)
            {
                currentMoveSpeed *= 0.5f;
            }
            
            worldMove = transform.TransformDirection(localMove) * currentMoveSpeed;
        }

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
            if (doJump && !IsCeilingAbove())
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

        // Update animator with smoothed speed and running state
        if (animator != null)
        {
            // For 2D Blend Tree: use forward/backward and left/right movement
            // When sprinting, only scale moveZ (forward) up to 1.5, keep X (strafe) at 1.0
            float targetMoveX = localMove.x; // Left/Right (no sprint multiplier)
            float targetMoveZ = localMove.z * (isSprinting ? 1.5f : 1f); // Forward/Backward (1.5 for run)
            
            // Smooth the movement values to prevent snappy animation transitions
            currentMoveX = Mathf.SmoothDamp(currentMoveX, targetMoveX, ref moveXVelocity, speedSmoothTime);
            currentMoveZ = Mathf.SmoothDamp(currentMoveZ, targetMoveZ, ref moveZVelocity, speedSmoothTime);
            
            // Update animator parameters for 2D Blend Tree
            // animator.SetFloat("moveX", currentMoveX); // Horizontal movement (A/D, left/right)
            animator.SetFloat("moveZ", currentMoveZ); // Vertical movement (W/S: 1.0=walk, 1.5=run)
            
            // Bool falling animation when not grounded
            animator.SetBool("falling", !controller.isGrounded);
        }

        // Optional: release cursor with Esc (kept using legacy KeyCode; works alongside new system)
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
    
    // Called by Animation Event
    public void PlayFootstepSound()
    {
        if (audioSource != null && footstepSound != null)
        {
            audioSource.PlayOneShot(footstepSound, footstepVolume);
        }
    }
    
    // Public method to reset camera rotation (for respawning, teleporting, etc.)
    public void ResetRotation(float newYaw, float newPitch = 0f)
    {
        yaw = newYaw;
        pitch = newPitch;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (cameraPivot != null)
        {
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }

    // Check if there's a ceiling above that would block the jump
    private bool IsCeilingAbove()
    {
        // Calculate the jump distance we need to check
        float jumpDistance = jumpHeight + ceilingCheckOffset;
        
        // Raycast from the top of the character controller upward
        Vector3 startPos = transform.position + Vector3.up * controller.height;
        
        // Check if there's anything above within jump height distance
        return Physics.Raycast(startPos, Vector3.up, jumpDistance);
    }
}
