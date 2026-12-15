using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class Runner : MonoBehaviour
{
    public float walkSpeed = 7f, sprintSpeed = 10f, groundAccel = 70f, airAccel = 22f;
    public float jumpVelocity = 7.5f, fallGravity = 2.2f, coyoteTime = 0.12f, jumpBuffer = 0.14f;
    public float sensitivity = 0.09f;

    public Transform Eye { get; private set; }
    public bool Grounded { get; private set; }
    public bool InputEnabled { get; set; }

    Rigidbody body;
    Camera cam;
    float pitch, fallSpeed, lastGrounded, lastJumpPress = -1f, knockTimer, bob;
    Vector3 groundVelocity;
    bool wasGrounded, launched;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Eye = transform.Find("Eye");
        cam = Eye.GetComponentInChildren<Camera>(true);
        sensitivity = PlayerPrefs.GetFloat("Spinwake.Sensitivity", sensitivity);
    }

    public void Place(Transform spawn)
    {
        body.position = spawn.position;
        transform.position = spawn.position;
        transform.rotation = Quaternion.Euler(0f, spawn.eulerAngles.y, 0f);
        body.linearVelocity = Vector3.zero;
        pitch = 0f;
        Eye.localRotation = Quaternion.identity;
        knockTimer = 0f;
    }

    public void Launch(float velocity)
    {
        Vector3 v = body.linearVelocity;
        v.y = velocity;
        body.linearVelocity = v;
        launched = true;
        Grounded = false;
        lastGrounded = -1f;
        Sfx.Bounce();
    }

    public void Knock(Vector3 impulse)
    {
        body.linearVelocity = impulse;
        knockTimer = 0.45f;
        Sfx.Hit();
    }

    void Update()
    {
        if (!InputEnabled) return;
        var mouse = Mouse.current;
        var pad = Gamepad.current;
        Vector2 look = mouse != null ? mouse.delta.ReadValue() * sensitivity : Vector2.zero;
        if (pad != null) look += pad.rightStick.ReadValue() * 160f * Time.deltaTime;

        pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
        Eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        transform.Rotate(0f, look.x, 0f);

        var k = Keyboard.current;
        if ((k != null && k.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame))
            lastJumpPress = Time.time;

        float speed = new Vector2(body.linearVelocity.x, body.linearVelocity.z).magnitude;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 75f + Mathf.Clamp01((speed - walkSpeed) / 4f) * 8f, Time.deltaTime * 6f);
        bob = Grounded ? bob + speed * Time.deltaTime * 1.8f : Mathf.Lerp(bob, 0f, Time.deltaTime * 4f);
        cam.transform.localPosition = new Vector3(0f, Mathf.Sin(bob) * 0.04f * Mathf.Clamp01(speed / walkSpeed), 0f);
    }

    void FixedUpdate()
    {
        CheckGround();
        if (!InputEnabled) return;

        var k = Keyboard.current;
        var pad = Gamepad.current;
        Vector2 move = Vector2.zero;
        if (k != null)
            move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
        if (pad != null) move += pad.leftStick.ReadValue();
        move = Vector2.ClampMagnitude(move, 1f);
        bool sprint = (k != null && k.leftShiftKey.isPressed) || (pad != null && pad.leftStickButton.isPressed);

        Vector3 wish = transform.TransformDirection(new Vector3(move.x, 0f, move.y)) * (sprint ? sprintSpeed : walkSpeed);
        Vector3 v = body.linearVelocity;
        Vector3 planar = new Vector3(v.x, 0f, v.z) - (Grounded ? new Vector3(groundVelocity.x, 0f, groundVelocity.z) : Vector3.zero);
        float accel = knockTimer > 0f ? 4f : Grounded ? groundAccel : airAccel;
        knockTimer -= Time.fixedDeltaTime;
        planar = Vector3.MoveTowards(planar, wish, accel * Time.fixedDeltaTime);
        if (Grounded) planar += new Vector3(groundVelocity.x, 0f, groundVelocity.z);
        v.x = planar.x;
        v.z = planar.z;

        bool canJump = Time.time - lastGrounded <= coyoteTime;
        if (canJump && Time.time - lastJumpPress <= jumpBuffer)
        {
            v.y = jumpVelocity + Mathf.Max(0f, groundVelocity.y);
            lastJumpPress = -1f;
            lastGrounded = -1f;
            Grounded = false;
            Sfx.Jump();
            Fx.Puff(body.position, 6);
        }

        bool holdingJump = (k != null && k.spaceKey.isPressed) || (pad != null && pad.buttonSouth.isPressed);
        if (v.y <= 0f) launched = false;
        if (v.y < 0f || (!holdingJump && !launched)) v += Physics.gravity * ((fallGravity - 1f) * Time.fixedDeltaTime);
        body.linearVelocity = v;
    }

    void CheckGround()
    {
        groundVelocity = Vector3.zero;
        Grounded = false;
        if (body.linearVelocity.y < 0.5f && Physics.SphereCast(body.position + Vector3.up * 0.5f, 0.38f, Vector3.down, out RaycastHit hit, 0.2f,
                ~0, QueryTriggerInteraction.Ignore) && hit.rigidbody != body)
        {
            Grounded = true;
            lastGrounded = Time.time;
            var mover = hit.collider.GetComponentInParent<IMover>();
            if (mover != null) groundVelocity = mover.VelocityAt(hit.point);
            if (!wasGrounded && fallSpeed < -5f)
            {
                Sfx.Land();
                Fx.Puff(hit.point, 10);
            }
            fallSpeed = 0f;
        }
        else fallSpeed = Mathf.Min(fallSpeed, body.linearVelocity.y);
        wasGrounded = Grounded;
    }
}
