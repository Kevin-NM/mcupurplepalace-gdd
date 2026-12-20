using UnityEngine;
using UnityEngine.InputSystem;

namespace MingChuan.Level05_Gym
{
/// 跑跳控制：加減速、輕按小跳、土狼時間與跳躍預輸入。
[RequireComponent(typeof(CharacterController))]
public sealed class GymParkourMotor : MonoBehaviour
{
    CharacterController body;
    Camera eye;
    float pitch, vertical, grace, buffered, boost, stagger;
    bool firstPerson, jumping;
    Vector3 pace, shove;
    GymRunnerView follow;
    public Transform Ground { get; private set; }
    public System.Action<bool> Bounced;
    public System.Action Jumped, Landed;
    internal GymRunnerView View => follow;
    internal bool Falling => vertical < 0;

    internal void Build(GymCourseBuilder course)
    {
        body = GetComponent<CharacterController>();
        body.height = 1.7f;
        body.radius = .31f;
        body.center = Vector3.up * .85f;
        body.skinWidth = .035f;
        body.stepOffset = .18f;
        body.minMoveDistance = 0;
        eye = course.View("Runner", 50, 190, "GymGrade", transform);
        follow = gameObject.AddComponent<GymRunnerView>();
        follow.Build(course, eye);
    }

    public void TeleportToCheckpoint(Transform cp)
    {
        body.enabled = false;
        transform.SetPositionAndRotation(cp.position, cp.rotation);
        body.enabled = true;
        pitch = firstPerson ? 16 : 27;
        follow.Snap();
        Ground = null;
        pace = shove = Vector3.zero;
        vertical = grace = buffered = boost = stagger = 0;
    }

    public void LaunchVertical(float velocityY)
    {
        vertical = velocityY;
        grace = buffered = 0;
        Ground = null;
    }

    public void Accelerate() => boost = .32f;

    /// 被大籃球撞開，短暫失去控制。
    internal void Knock(Vector3 push)
    {
        if (stagger > 0) return;
        stagger = .55f;
        shove = push;
        LaunchVertical(6);
        follow.Hurt();
    }
    internal bool Staggered => stagger > 0;

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y > .7f && vertical <= 0) Ground = hit.collider.transform;
    }

    public void Tick(float dt)
    {
        var k = Keyboard.current;
        if (k == null || dt <= 0) return;
        if (k.vKey.wasPressedThisFrame)
        {
            firstPerson = !firstPerson;
            pitch = firstPerson ? 16 : 27;
            follow.Snap();
        }
        Vector2 delta = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
        if (delta.sqrMagnitude < 160000)
        {
            transform.Rotate(0, delta.x * .1f, 0);
            pitch = Mathf.Clamp(pitch - delta.y * .1f, firstPerson ? -80 : 12, firstPerson ? 80 : 52);
        }
        buffered = k.spaceKey.wasPressedThisFrame ? .12f : buffered - dt;
        bool wasGrounded = Ground;
        grace = Ground ? .12f : grace - dt;
        boost -= dt;
        stagger -= dt;
        Vector3 carry = Vector3.zero;
        if (Ground && Ground.TryGetComponent(out GymDynamicPlatform platform))
            carry = platform.FrameDelta;
        if (buffered > 0 && grace > 0)
        {
            LaunchVertical(8.4f);
            jumping = true;
            follow.Leap(.55f);
            Jumped?.Invoke();
        }
        // 提早放開就是小跳，彈簧彈射不受影響。
        if (jumping && vertical > 3.2f && !k.spaceKey.isPressed) vertical = 3.2f;
        if (vertical <= 0) jumping = false;
        Vector3 input = new(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
        input = Vector3.ClampMagnitude(input, 1);
        follow.input = input;
        Vector3 goal = transform.TransformDirection(input) * ((Ground ? 9.2f : 7.5f) * (boost > 0 ? 1.16f : 1));
        pace = stagger > 0 ? Vector3.Lerp(shove, Vector3.zero, 1 - stagger / .55f)
            : Vector3.MoveTowards(pace, goal, dt * (Ground ? input.sqrMagnitude > 0 ? 55 : 75 : 38));
        Vector3 speed = pace;
        speed.y = Ground ? -2 : vertical - 11 * dt;
        float fall = vertical;
        vertical = Ground ? -2 : vertical - 22 * dt;
        Ground = null;
        body.Move(carry + speed * dt);
        follow.rise = Ground ? 0 : vertical;
        if (!Ground) return;
        vertical = 0;
        if (!wasGrounded) { follow.Land(-fall); Landed?.Invoke(); }
        if (Ground.TryGetComponent(out GymDynamicPlatform deck)) deck.Stand();
        if (Ground.TryGetComponent(out GymSpringPad pad))
        {
            bool super = buffered > 0 || pad.finale;
            LaunchVertical(pad.Bounce(super));
            jumping = false;
            follow.Leap(super ? 1.1f : .8f);
            Bounced?.Invoke(super);
        }
    }

    void LateUpdate() => follow.Render(firstPerson,pitch,Ground);
}
}
