using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Look")]
    [SerializeField] Transform cameraPivot;
    [SerializeField] float mouseSensitivity = 2f;
    [SerializeField] float maxLookAngle = 85f;

    [Header("Movement")]
    [SerializeField] float walkSpeed = 4f;
    [SerializeField] float sprintSpeed = 7f;
    [SerializeField] float gravity = -20f;
    [SerializeField] KeyCode sprintKey = KeyCode.LeftShift;

    [Header("Stamina")]
    [SerializeField] float maxStamina = 100f;
    [SerializeField] float sprintCostPerSecond = 25f;
    [SerializeField] float staminaRegenPerSecond = 20f;
    [SerializeField] float regenDelay = 1f;
    [SerializeField] float minStaminaToSprint = 20f;

    [Header("Dash")]
    [SerializeField] KeyCode dashKey = KeyCode.Space;
    [SerializeField] float dashSpeed = 18f;
    [SerializeField] float dashDuration = 0.18f;
    [SerializeField] float dashCooldown = 1.5f;
    [SerializeField] float dashStaminaCost = 20f;

    CharacterController controller;
    float pitch;
    float verticalVelocity;
    float lastStaminaUse = -999f;
    bool outOfBreath;
    float dashTimeLeft;
    float dashCooldownLeft;
    Vector3 dashDirection;
    float noiseUntil;

    public float Stamina { get; private set; }
    public float MaxStamina => maxStamina;
    public bool IsSprinting { get; private set; }
    public bool IsDashing => dashTimeLeft > 0f;
    public float DashCooldownLeft => dashCooldownLeft;

    public bool IsMakingNoise => IsSprinting || IsDashing || Time.time < noiseUntil;

    public void MakeNoise(float duration)
    {
        noiseUntil = Mathf.Max(noiseUntil, Time.time + duration);
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        Stamina = maxStamina;

        if (cameraPivot == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraPivot = cam.transform;
        }
    }

    void OnEnable()
    {
        SetCursorLocked(true);
    }

    void OnDisable()
    {
        IsSprinting = false;
        dashTimeLeft = 0f;
        SetCursorLocked(false);
    }

    void Update()
    {
        HandleCursor();
        if (Cursor.lockState == CursorLockMode.Locked) Look();
        Move();
    }

    public void Teleport(Vector3 position, Quaternion rotation)
    {
        CharacterController cc = GetComponent<CharacterController>();
        cc.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
        cc.enabled = true;
        verticalVelocity = 0f;
        pitch = 0f;
        if (cameraPivot != null) cameraPivot.localRotation = Quaternion.identity;
    }

    void Look()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(0f, mouseX, 0f);

        pitch = Mathf.Clamp(pitch - mouseY, -maxLookAngle, maxLookAngle);
        if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Move()
    {
        float dt = Time.deltaTime;

        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        Vector3 wishDir = transform.right * input.x + transform.forward * input.y;
        if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
        bool moving = wishDir.sqrMagnitude > 0.01f;

        UpdateSprint(moving, dt);
        UpdateDash(moving ? wishDir : transform.forward, dt);

        Vector3 horizontal;
        if (IsDashing)
        {
            horizontal = dashDirection * dashSpeed;
            dashTimeLeft -= dt;
        }
        else
        {
            horizontal = wishDir * (IsSprinting ? sprintSpeed : walkSpeed);
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * dt;

        controller.Move((horizontal + Vector3.up * verticalVelocity) * dt);
    }

    void UpdateSprint(bool moving, float dt)
    {
        if (Stamina <= 0f) outOfBreath = true;
        else if (outOfBreath && Stamina >= minStaminaToSprint) outOfBreath = false;

        IsSprinting = Input.GetKey(sprintKey) && moving && !outOfBreath && !IsDashing;

        if (IsSprinting)
        {
            Stamina = Mathf.Max(0f, Stamina - sprintCostPerSecond * dt);
            lastStaminaUse = Time.time;
        }
        else if (Time.time - lastStaminaUse >= regenDelay)
        {
            Stamina = Mathf.Min(maxStamina, Stamina + staminaRegenPerSecond * dt);
        }
    }

    void UpdateDash(Vector3 direction, float dt)
    {
        dashCooldownLeft = Mathf.Max(0f, dashCooldownLeft - dt);

        bool canDash = dashCooldownLeft <= 0f && !IsDashing && Stamina >= dashStaminaCost;
        if (Input.GetKeyDown(dashKey) && canDash)
        {
            dashDirection = direction.normalized;
            dashTimeLeft = dashDuration;
            dashCooldownLeft = dashCooldown;
            Stamina -= dashStaminaCost;
            lastStaminaUse = Time.time;
        }
    }

    void HandleCursor()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) SetCursorLocked(false);
        else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) SetCursorLocked(true);
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
