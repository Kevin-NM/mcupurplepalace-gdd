using UnityEngine;

namespace MingChuan.Level05_Gym
{
/// 會動的平台：左右移動、踩踏崩塌、升降，以及隨跳躍翻面的紅藍板。
public sealed class GymDynamicPlatform : MonoBehaviour
{
    public enum PlatformMode { Moving, Crumble, Lift, Flip }
    public PlatformMode mode;
    public Vector3 FrameDelta { get; private set; }
    public float phase;
    public bool unlocked, blue;
    Vector3 home;
    float age = -1, turn = 1;
    bool riding, solid = true;
    Collider surface;
    Transform skin;

    internal bool Solid
    {
        get => solid;
        set { solid = value; surface.enabled = value; }
    }

    void Awake()
    {
        home = transform.localPosition;
        surface = GetComponent<Collider>();
        skin = transform.GetChild(0);
    }

    public void Stand()
    {
        if (mode == PlatformMode.Crumble && age < 0) age = 0;
        if (mode == PlatformMode.Lift && unlocked) riding = true;
    }

    public void ResetPlatform()
    {
        riding = false;
        age = -1;
        if (mode != PlatformMode.Flip) surface.enabled = true;
        transform.localPosition = home;
        FrameDelta = Vector3.zero;
    }

    public bool Tick(float dt)
    {
        Vector3 old = transform.localPosition;
        Vector3 pos = home;
        bool broke = false;
        if (mode == PlatformMode.Moving)
            pos.x += Mathf.Sin(Time.time * 1.65f + phase) * 2.2f;
        else if (mode == PlatformMode.Lift)
            pos.y = Mathf.MoveTowards(old.y, home.y + (riding ? 2.5f : 0), dt * 2);
        else if (mode == PlatformMode.Flip)
        {
            // 收起時立成薄片，先讓玩家看見下一塊在哪裡。
            turn = Mathf.MoveTowards(turn, solid ? 1 : 0, dt * 5.5f);
            float t = Mathf.SmoothStep(0, 1, turn);
            skin.localRotation = Quaternion.Euler(0, 0, (blue ? -90 : 90) * (1 - t));
            skin.localScale = new Vector3(Mathf.Lerp(.42f, 1, t), Mathf.Lerp(.35f, 1, t), Mathf.Lerp(.72f, 1, t));
        }
        else if (age >= 0)
        {
            age += dt;
            if (age >= 3.4f) ResetPlatform();
            else if (age < .9f) pos.x += .055f * Mathf.Sin(65 * age);
            else
            {
                broke = surface.enabled;
                surface.enabled = false;
                pos.y -= Mathf.Min(12, 22 * (age - .9f) * (age - .9f));
            }
        }
        transform.localPosition = pos;
        FrameDelta = pos - old;
        return broke;
    }
}
}
