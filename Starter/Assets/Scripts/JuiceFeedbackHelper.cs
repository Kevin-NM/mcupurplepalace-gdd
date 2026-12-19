using UnityEngine;

public sealed class JuiceFeedbackHelper : MonoBehaviour
{
    Vector3 scale, offset;
    float punch, shake, amount, strength;
    float lastNote = -10;
    int note;
    AudioSource voice;

    static JuiceFeedbackHelper For(Component target) =>
        target.TryGetComponent(out JuiceFeedbackHelper helper) ? helper :
        target.gameObject.AddComponent<JuiceFeedbackHelper>();

    public static void PunchScale(Transform target, float amount = .22f)
    {
        if (!target) return;
        var h = For(target);
        if (h.punch <= 0) h.scale = target.localScale;
        h.amount = amount;
        h.punch = .32f;
    }

    public static void MicroShake(Camera camera = null, float strength = .025f)
    {
        if (!camera) camera = Camera.main;
        if (!camera) return;
        var h = For(camera);
        h.strength = strength;
        h.shake = .16f;
    }

    public static void PlayComboSFX(AudioSource source, AudioClip clip)
    {
        if (!source || !clip) return;
        var h = For(source);
        if (!h.voice)
        {
            h.voice = source.gameObject.AddComponent<AudioSource>();
            h.voice.playOnAwake = false;
        }
        h.voice.outputAudioMixerGroup = source.outputAudioMixerGroup;
        h.voice.spatialBlend = source.spatialBlend;
        h.voice.volume = source.volume;
        h.voice.mute = source.mute;
        h.note = Time.time - h.lastNote < .85f ? Mathf.Min(8, h.note + 1) : 0;
        h.lastNote = Time.time;
        h.voice.pitch = source.pitch * Mathf.Pow(2, h.note / 12f);
        h.voice.PlayOneShot(clip);
    }

    void LateUpdate()
    {
        if (punch > 0)
        {
            punch = Mathf.Max(0, punch - Time.deltaTime);
            float t = punch / .32f;
            transform.localScale = scale * (1 + amount * t * Mathf.Sin((1-t)*Mathf.PI*2));
        }
        if (shake > 0)
        {
            shake = Mathf.Max(0, shake - Time.deltaTime);
            Vector3 next = new Vector3(Mathf.Sin(shake*153), Mathf.Sin(shake*97), 0) * (strength*shake/.16f);
            transform.localPosition += next - offset;
            offset = next;
        }
    }

    void OnDisable()
    {
        if (punch > 0) transform.localScale = scale;
        transform.localPosition -= offset;
        offset = Vector3.zero;
        punch = shake = 0;
    }
}
