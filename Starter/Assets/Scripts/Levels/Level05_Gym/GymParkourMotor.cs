using UnityEngine;
using UnityEngine.InputSystem;

namespace MingChuan.Level05_Gym
{
[RequireComponent(typeof(CharacterController))]
public sealed class GymParkourMotor : MonoBehaviour
{
    CharacterController body;
    Camera eye;
    float pitch, vertical, grace, buffered, boost;
    bool firstPerson;
    GymRunnerView follow;
    public Transform Ground { get; private set; }
    public System.Action<bool> Bounced;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        body.height = 1.7f;
        body.radius = .31f;
        body.center = Vector3.up * .85f;
        body.skinWidth = .035f;
        body.stepOffset = .18f;
        body.minMoveDistance = 0;
        eye = new GameObject("Runner").AddComponent<Camera>();
        eye.transform.SetParent(transform, false);
        eye.transform.localPosition = Vector3.up * 1.5f;
        eye.nearClipPlane = .045f;
        eye.farClipPlane = 145;
        eye.fieldOfView = 82;
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = new Color32(26,21,58,255);
        follow = gameObject.AddComponent<GymRunnerView>();
        follow.Build(GetComponentInParent<GymCourseBuilder>(),eye);
    }

    public void TeleportToCheckpoint(Transform cp)
    {
        body.enabled = false;
        transform.SetPositionAndRotation(cp.position, cp.rotation);
        body.enabled = true;
        pitch = firstPerson ? 16 : 27;
        follow.Snap();
        Ground = null;
        vertical = grace = buffered = boost = 0;
    }

    public void LaunchVertical(float velocityY)
    {
        vertical = velocityY;
        grace = buffered = 0;
        Ground = null;
    }

    public void Accelerate() => boost = .32f;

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
            pitch = Mathf.Clamp(pitch - delta.y * .1f, firstPerson ? -80 : 16, firstPerson ? 80 : 44);
        }
        buffered = k.spaceKey.wasPressedThisFrame ? .12f : buffered - dt;
        grace = Ground ? .12f : grace - dt;
        boost -= dt;
        Vector3 carry = Vector3.zero;
        if (Ground && Ground.TryGetComponent(out GymDynamicPlatform platform))
            carry = platform.FrameDelta;
        if (buffered > 0 && grace > 0) LaunchVertical(8.2f);
        Vector3 input = new(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
        follow.input = input;
        Vector3 speed = transform.TransformDirection(Vector3.ClampMagnitude(input,1)) *
            (Ground ? 9.6f : 7.2f) * (boost > 0 ? 1.16f : 1);
        speed.y = Ground ? -2 : vertical - 11 * dt;
        vertical = Ground ? -2 : vertical - 22 * dt;
        Ground = null;
        body.Move(carry + speed * dt);
        if (!Ground) return;
        vertical = 0;
        if (Ground.TryGetComponent(out GymDynamicPlatform deck)) deck.Stand();
        if (Ground.TryGetComponent(out GymSpringPad pad))
        {
            bool super = buffered > 0 || pad.finale;
            LaunchVertical(pad.Bounce(super));
            Bounced?.Invoke(super);
        }
    }

    void LateUpdate() => follow.Render(firstPerson,pitch,Ground);
}
}
