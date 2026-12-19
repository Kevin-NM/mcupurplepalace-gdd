using UnityEngine;

internal static class PaperChime
{
    const int Rate = 24000;
    internal static AudioClip Make(string name, float duration, bool mechanical, params int[] notes)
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
}
