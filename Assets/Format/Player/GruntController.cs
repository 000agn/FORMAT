using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class GruntController : MonoBehaviour
{
    [SerializeField] private GruntMovementSettings settings;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField, Min(0.001f)] private float mouseSensitivity = 0.08f;
    [SerializeField, Range(1f, 89f)] private float pitchLimit = 85f;
    [SerializeField] private EscalatorLane[] escalators = System.Array.Empty<EscalatorLane>();

    private const float GroundStickSpeed = -2f;

    private CharacterController controller;
    private InputActionAsset runtimeActions;
    private InputActionMap gameplay;
    private InputAction move;
    private InputAction look;
    private InputAction jump;
    private InputAction sprint;

    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float pitch;
    float shake;
    Material tracer;

    internal void ShotFeedback(Vector3 origin, Vector3 target)
    {
        shake = Mathf.Max(shake,.14f);
        if (!tracer)
        {
            tracer = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            tracer.color = new Color(1,.81f,.43f);
        }
        var line = new GameObject("Round").AddComponent<LineRenderer>();
        line.sharedMaterial = tracer;
        line.startWidth = .003f;
        line.endWidth = .016f;
        line.SetPosition(0,origin);
        line.SetPosition(1,target);
        Destroy(line.gameObject,.044f);
    }

    private void LateUpdate()
    {
        if (shake <= 0) return;
        shake = Mathf.MoveTowards(shake,0,Time.deltaTime*2.8f);
        viewCamera.transform.localRotation = Quaternion.Euler(pitch,0,shake*Mathf.Sin(Time.time*108));
    }
    private bool discardNextLook;

    public bool HasGameplayControl { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool SelectingClass { get; private set; }
    public int Health { get; private set; } = 100;
    internal float LastDamage => lastRobotHit;
    internal float MoveSpeed => horizontalVelocity.magnitude;
    internal void Heal(int amount) => Health = Mathf.Min(100, Health + amount);
    private float lastRobotHit = float.NegativeInfinity;

    internal void TakeRobotDamage(int amount, bool projectile = false)
    {
        if (SelectingClass || Health <= 0 || Time.time - lastRobotHit < .45f)
            return;
        shake = .54f;
        lastRobotHit = Time.time;
        if (projectile) CombatAudio.Play(CombatAudio.Cue.IncomingImpact, .47f);
        CombatAudio.Play(CombatAudio.Cue.Hurt, .52f);
        Health = Mathf.Max(0, Health - amount);
        if (Health == 0) EndMission();
    }

    internal void EndMission()
    {
        Health = 0;
        HasGameplayControl = false;
        SetCursorLocked(false);
    }

    public void SetClassSelection(bool open)
    {
        SelectingClass = open;
        HasGameplayControl = false;
        SetCursorLocked(!open);
    }

    public InputAction FindGameplayAction(string actionName)
    {
        return gameplay?.FindAction(actionName);
    }

    public void AddPitchKick(float degrees)
    {
        pitch = Mathf.Clamp(pitch - degrees, -pitchLimit, pitchLimit);
        viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Awake()
    {
        if (settings == null || viewCamera == null || inputActions == null)
        {
            Debug.LogError("Assign Settings, View Camera and Input Actions on GruntController.", this);
            enabled = false;
            return;
        }

        controller = GetComponent<CharacterController>();
        runtimeActions = Instantiate(inputActions);
        gameplay = runtimeActions.FindActionMap("Gameplay");
        if (gameplay != null && gameplay.FindAction("Interact") == null)
            gameplay.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
        if (gameplay != null && gameplay.FindAction("AlternateInteract") == null)
            gameplay.AddAction("AlternateInteract", InputActionType.Button, "<Keyboard>/f");
        move = gameplay?.FindAction("Move");
        look = gameplay?.FindAction("Look");
        jump = gameplay?.FindAction("Jump");
        sprint = gameplay?.FindAction("Sprint");

        if (move == null || look == null || jump == null || sprint == null)
        {
            Debug.LogError("Assign GruntControls or an action asset with Gameplay/Move, Look, Jump and Sprint.", this);
            enabled = false;
            return;
        }

        pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, viewCamera.transform.localEulerAngles.x),
            -pitchLimit, pitchLimit);
    }

    private void OnEnable()
    {
        gameplay.Enable();
        SetCursorLocked(true);
    }

    private void OnDisable()
    {
        if (tracer) Destroy(tracer);
        HasGameplayControl = false;
        gameplay?.Disable();
        if (Cursor.lockState == CursorLockMode.Locked)
            SetCursorLocked(false);
    }

    private void OnDestroy()
    {
        if (runtimeActions != null)
            Destroy(runtimeActions);
    }

    private void Update()
    {
        HasGameplayControl = UpdateCursor();
        if (HasGameplayControl)
            UpdateLook();

        UpdateMovement(HasGameplayControl, Time.deltaTime);
    }

    private bool UpdateCursor()
    {
        if (SelectingClass || Health <= 0)
            return false;

        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            SetCursorLocked(false);
            return false;
        }

        if (Cursor.lockState == CursorLockMode.Locked)
            return true;

        if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            SetCursorLocked(true);

        return false;
    }

    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
        discardNextLook = locked;
    }

    private void UpdateLook()
    {
        if (discardNextLook)
        {
            discardNextLook = false;
            return;
        }

        Vector2 mouseDelta = look.ReadValue<Vector2>() * mouseSensitivity;
        transform.Rotate(0f, mouseDelta.x, 0f, Space.Self);
        pitch = Mathf.Clamp(pitch - mouseDelta.y, -pitchLimit, pitchLimit);
        viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void UpdateMovement(bool hasControl, float deltaTime)
    {
        bool grounded = controller.isGrounded;
        Vector2 input = hasControl ? move.ReadValue<Vector2>() : Vector2.zero;
        input = Vector2.ClampMagnitude(input, 1f);

        IsSprinting = input.sqrMagnitude > 0.001f && sprint.IsPressed();
        float speed = IsSprinting ? settings.sprintSpeed : settings.moveSpeed;
        Vector3 targetVelocity = (transform.right * input.x + transform.forward * input.y) * speed;
        float acceleration = settings.airAcceleration;
        if (grounded)
            acceleration = input == Vector2.zero ? settings.groundDeceleration : settings.groundAcceleration;

        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * deltaTime);

        if (grounded && verticalVelocity <= 0f)
        {
            verticalVelocity = GroundStickSpeed;
            if (hasControl && jump.WasPressedThisFrame())
                verticalVelocity = Mathf.Sqrt(2f * settings.gravity * settings.jumpHeight);
        }

        float verticalDistance = (verticalVelocity - 0.5f * settings.gravity * deltaTime) * deltaTime;
        verticalVelocity -= settings.gravity * deltaTime;

        Vector3 transport = Vector3.zero;
        if (verticalVelocity <= 0f)
        {
            foreach (EscalatorLane lane in escalators)
            {
                if (lane != null)
                    transport += lane.GetMotion(transform.position);
            }
        }

        Vector3 displacement = (horizontalVelocity + transport) * deltaTime + Vector3.up * verticalDistance;
        CollisionFlags collisions = controller.Move(displacement);
        if ((collisions & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            verticalVelocity = 0f;
        if ((collisions & CollisionFlags.Below) != 0 && verticalVelocity <= 0f)
            verticalVelocity = GroundStickSpeed;
    }
}
