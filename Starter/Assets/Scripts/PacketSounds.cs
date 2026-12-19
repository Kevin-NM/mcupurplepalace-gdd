using UnityEngine;

// Short, non-spatial cues for the packet table. Rapid edits share one tick.
internal sealed class PacketSounds : System.IDisposable
{
    readonly AudioSource source;
    readonly AudioClip edit, send, crash, delivered;
    double nextEdit, nextSend;

    public PacketSounds(GameObject host)
    {
        source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = .21f;
        edit = PaperChime.Make("Tile", .085f, false, 659);
        send = PaperChime.Make("Dispatch", .30f, false, 523, 784);
        crash = PaperChime.Make("Reroute", .41f, false, 392, 294);
        delivered = PaperChime.Make("Delivered", .62f, false, 659, 784, 1047);
    }

    public void Edit()
    {
        double now = AudioSettings.dspTime;
        if (now < nextEdit) return;
        nextEdit = now + .09;
        source.PlayOneShot(edit, .6f);
    }

    public void Send()
    {
        double now = AudioSettings.dspTime;
        if (now < nextSend) return;
        nextSend = now + .30;
        source.PlayOneShot(send, .8f);
    }

    public void Crash() => source.PlayOneShot(crash);
    public void Delivered() => source.PlayOneShot(delivered);

    public void Dispose()
    {
        if (source) Object.Destroy(source);
        foreach (var clip in new[] { edit, send, crash, delivered }) Object.Destroy(clip);
    }
}
