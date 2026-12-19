using UnityEngine;

// Short, original mono cues. Generate once, independently of the local music track.
internal sealed class GallerySounds : System.IDisposable
{
    const int Rate = 24000;
    readonly AudioSource source;
    readonly AudioClip shutter, start, print, win, tick;
    double nextShutter, nextActivation;

    public GallerySounds(GameObject host)
    {
        source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = .26f;
        shutter = Make("Double shutter", .18f, true, 1350, 860);
        start = Make("Wind up", .34f, false, 440, 660);
        tick = Make("Score", .25f, false, 523, 659);
        print = Make("New print", .67f, false, 659, 784, 1047);
        win = Make("Full gallery", 1.68f, false, 523, 659, 784, 988, 1175, 1568, 1319);
    }

    static AudioClip Make(string name, float duration, bool mechanical, params int[] notes)
    {
        var samples = new float[(int)(duration * Rate)];
        var random = new System.Random(31);
        for (int n = 0; n < notes.Length; n++)
        {
            int offset = (int)(Rate * n * (mechanical ? .064f : duration / (notes.Length + 2)));
            for (int i = offset; i < samples.Length; i++)
            {
                float t = (i - offset) / (float)Rate;
                float phase = 2 * Mathf.PI * notes[n] * t;
                float body = mechanical ? .8f * (float)(random.NextDouble() - .5) + .3f * Mathf.Sin(phase)
                    : .42f * Mathf.Sin(phase) + .085f * Mathf.Sin(phase * 2.01f);
                float envelope = Mathf.Min(Mathf.Min(1, t * 600), (samples.Length - i) / 240f);
                samples[i] += body * envelope * Mathf.Exp(-t * (mechanical ? 105 : 14));
            }
        }
        var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public void Activate()
    {
        double now = AudioSettings.dspTime;
        if (now < nextActivation) return;
        nextActivation = now + .18;
        source.PlayOneShot(start);
    }
    public void Shot(bool success, bool finale)
    {
        // Prevent overlapping clicks if captures are triggered outside the input loop.
        double now = AudioSettings.dspTime;
        if (now >= nextShutter)
        {
            nextShutter = now + .18;
            source.PlayOneShot(shutter, .72f);
        }
        else if (!success) return;
        source.clip = finale ? win : success ? print : tick;
        source.PlayDelayed(.16f);
    }

    public void Stop() => source.Stop();
    public void Dispose()
    {
        Object.Destroy(source);
        foreach (var clip in new[] { shutter, start, tick, print, win }) Object.Destroy(clip);
    }
}
