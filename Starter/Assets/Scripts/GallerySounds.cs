using UnityEngine;

// Short, original mono cues. Generate once, independently of the local music track.
internal sealed class GallerySounds : System.IDisposable
{
    readonly AudioSource source;
    readonly AudioClip shutter, start, print, win, tick;
    double nextShutter, nextActivation;

    public GallerySounds(GameObject host)
    {
        source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = .26f;
        shutter = PaperChime.Make("Double shutter", .18f, true, 1350, 860);
        start = PaperChime.Make("Wind up", .34f, false, 440, 660);
        tick = PaperChime.Make("Score", .25f, false, 523, 659);
        print = PaperChime.Make("New print", .67f, false, 659, 784, 1047);
        win = PaperChime.Make("Full gallery", 1.68f, false, 523, 659, 784, 988, 1175, 1568, 1319);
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
