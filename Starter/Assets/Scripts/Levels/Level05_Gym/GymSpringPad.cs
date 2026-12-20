using UnityEngine;

namespace MingChuan.Level05_Gym
{
public sealed class GymSpringPad : MonoBehaviour
{
    public float bounceVelocity = 13.5f, superBonus = 1.25f;
    public bool finale;
    public Transform cap;
    float pressed = -1;

    public float Bounce(bool boost)
    {
        pressed = Time.time;
        // Height is proportional to the square of takeoff speed.
        return bounceVelocity * (boost || finale ? Mathf.Sqrt(superBonus) : 1);
    }

    void Update()
    {
        float t = Mathf.Clamp01((Time.time - pressed) / .2f);
        cap.localPosition = Vector3.down * (.18f * Mathf.Sin(t * Mathf.PI));
    }
}
}
