using UnityEngine;
using System.Collections.Generic;

/// 原創「午餐鐘」：預先混合十六小節，遊玩期間只需兩個 AudioSource。
public sealed class DiningMusic : System.IDisposable
{
    const int Rate = 22050, Beat = 10000;
    readonly AudioSource band, fx;
    readonly AudioClip loop, pick, served, mistake, victory, closing;
    bool paused;

    public DiningMusic(GameObject host)
    {
        band = host.AddComponent<AudioSource>();
        fx = host.AddComponent<AudioSource>();
        band.playOnAwake = fx.playOnAwake = false;
        band.loop = true;
        band.volume = .41f;
        fx.volume = .40f;
        var score = new Score();
        band.clip = loop = score.LunchBell();
        pick = score.Chime("Pick", 1100, 79, 86);
        served = score.Chime("Ding", 1550, 76, 79, 84, 88);
        mistake = score.Chime("Oops", 2050, 60, 54, 49);
        victory = score.Chime("Lunch served", 2400, 72, 76, 79, 84, 0, 81, 84, 86, 88, 0, 91);
        closing = score.Chime("Closing time", 3100, 69, 67, 64, 0, 62, 61, 57);
    }

    public void Open()
    {
        if (PalaceMusic.HasDiningTrack || !band || band.isPlaying) return;
        if (paused) band.UnPause();
        else band.Play();
        paused = false;
    }

    public void Close()
    {
        if (band && band.isPlaying)
        {
            band.Pause();
            paused = true;
        }
        if (fx) fx.Stop();
    }

    double nextPick;
    public void Select()
    {
        double now = AudioSettings.dspTime;
        if (now < nextPick) return;
        nextPick = now + .12;
        fx.PlayOneShot(pick, .65f);
    }

    public void Serve() => Feedback(served);
    public void Fail() => Feedback(mistake);

    void Feedback(AudioClip clip)
    {
        fx.Stop();
        fx.PlayOneShot(clip);
    }
    public void Win() => Finish(victory);
    public void Lose() => Finish(closing);

    void Finish(AudioClip clip)
    {
        paused = false;
        band.Stop();
        Feedback(clip);
    }

    public void Dispose()
    {
        Close();
        if (band) Object.Destroy(band);
        if (fx) Object.Destroy(fx);
        foreach (var clip in new[] { loop, pick, served, mistake, victory, closing })
            if (clip) Object.Destroy(clip);
    }

    sealed class Score
    {
        enum Voice { Wood, Reed, Strings, Bass, Kick, Rim, Brush }
        readonly Dictionary<(Voice,int),float[]> samples = new();
        float[] buffer;

        // 同一音高只計算一次。低音鼓降調、鼓邊與刷鈸混入短促雜訊。
        void Hit(int at, Voice voice, int midi, float gain)
        {
            if (!samples.TryGetValue((voice,midi), out var wave))
            {
                int length = voice switch {
                    Voice.Reed => 11700, Voice.Wood => 9300, Voice.Strings => 3850, Voice.Bass => 7400,
                    Voice.Kick => 3600, Voice.Rim => 1800, _ => 1350
                };
                wave = new float[length];
                float step = Mathf.PI * 2 * 440 * Mathf.Pow(2,(midi-69)/12f) / Rate;
                var noise = new System.Random(173);
                float prev = 0;
                for (int i=0;i<length;i++)
                {
                    float x = i/(float)length, p = i*step;
                    float envelope = (1-x)*(1-x)*Mathf.Min(1,i/55f);
                    float n = (float)noise.NextDouble() - .5f;
                    wave[i] = envelope * (voice switch {
                        Voice.Wood => Mathf.Sin(p) + .34f*Mathf.Sin(3.96f*p)*Mathf.Exp(-18*x),
                        Voice.Reed => Mathf.Min(1,i/370f) * (.82f*Mathf.Sin(p + .04f*Mathf.Sin(16*x))
                            + .31f*Mathf.Sin(3*p) + .1f*Mathf.Sin(5*p)),
                        Voice.Strings => Mathf.Sin(p) + .4f*Mathf.Sin(2*p) + .22f*Mathf.Sin(3*p),
                        Voice.Bass => Mathf.Sin(p) + .22f*Mathf.Sin(2*p),
                        Voice.Kick => Mathf.Sin(p + 12*(1-Mathf.Exp(-14*x))),
                        Voice.Rim => .6f*Mathf.Sin(p) + n,
                        _ => n-prev
                    });
                    prev = n;
                }
                samples.Add((voice,midi),wave);
            }
            for (int i=0;i<wave.Length;i++) buffer[(at+i)%buffer.Length] += wave[i]*gain;
        }

        AudioClip Export(string title)
        {
            var clip = AudioClip.Create(title,buffer.Length,1,Rate,false);
            clip.SetData(buffer,0);
            return clip;
        }

        public AudioClip Chime(string title,int spacing,params int[] melody)
        {
            buffer = new float[spacing*melody.Length+Rate/2];
            for (int i=0;i<melody.Length;i++)
                if (melody[i]>0) Hit(i*spacing,Voice.Wood,melody[i],.24f);
            return Export(title);
        }

        public AudioClip LunchBell()
        {
            buffer = new float[64*Beat];
            // 低音、反拍撥弦三和弦、八分音符旋律（0 為休止）。
            int[,] bars = {
                {36,60,64,67, 76,0,79,81,0,79,76,0},
                {45,60,64,69, 72,76,0,0,69,0,0,72},
                {38,62,65,69, 74,0,77,81,0,77,74,0},
                {43,59,62,65, 71,74,0,79,0,0,0,74},
                {40,59,64,67, 76,0,79,83,0,81,79,0},
                {45,60,64,69, 84,0,0,81,76,0,0,0},
                {41,60,65,69, 77,76,74,72,0,69,0,0},
                {43,59,62,65, 71,0,74,0,79,0,0,0},
                {41,60,65,69, 0,81,0,84,0,81,77,0},
                {40,59,64,67, 79,0,76,0,0,72,0,0},
                {38,62,65,69, 0,77,0,81,0,77,74,0},
                {36,60,64,67, 76,0,72,0,0,67,0,0},
                {41,60,65,69, 69,72,77,0,81,0,84,0},
                {38,62,65,69, 81,0,77,74,0,0,72,0},
                {43,59,62,65, 71,0,74,77,0,79,83,0},
                {36,60,64,67, 84,0,79,0,72,0,0,0}
            };
            for (int b=0;b<16;b++)
            for (int j=0;j<8;j++)
            {
                int t = (4*b+j/2)*Beat + (j%2)*5700;
                // 每四小節收句，留下半拍到一拍，木琴與簧管輪流接話。
                if (b%4==3 && j>=6) continue;
                if (j%4==0)
                {
                    Hit(t,Voice.Kick,34,.18f);
                    Hit(t,Voice.Bass,bars[b,0]+(j==4?7:0),.18f);
                }
                if (b%4!=3 && j%4==2) Hit(t,Voice.Rim,79,.10f);
                if (j%2==1)
                {
                    Hit(t,Voice.Brush,0,.09f);
                    if (j==1 || j==5)
                        for (int k=1;k<=3;k++) Hit(t+k*90,Voice.Strings,bars[b,k],.055f);
                }
                int note = bars[b,4+j];
                if (note==0) continue;
                bool answer = (b%2==1) != (j>=4);
                Hit(t,answer ? Voice.Reed : Voice.Wood,note,answer ? .14f : .18f);
            }
            return Export("Lunch Bell");
        }
    }
}
