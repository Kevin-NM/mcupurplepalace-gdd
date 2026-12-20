using UnityEngine;

namespace MingChuan.Level05_Gym
{
public sealed class GymDynamicPlatform : MonoBehaviour
{
    public enum PlatformMode { Moving, Crumble, Lift }
    public PlatformMode mode;
    public Vector3 FrameDelta { get; private set; }
    public float phase;
    public bool unlocked;
    Vector3 home;
    float age = -1;
    bool riding;
    Collider surface;

    void Awake()
    {
        home = transform.localPosition;
        surface = GetComponent<Collider>();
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
        surface.enabled = true;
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
