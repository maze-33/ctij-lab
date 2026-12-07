using UnityEngine;

public static class ProceduralAudio
{
    const int SampleRate = 44100;

    static AudioClip draw;
    static AudioClip swoosh;
    static AudioClip gurgle;
    static AudioClip splat;

    public static AudioClip Draw()
    {
        if (draw != null) return draw;

        float length = 0.5f;
        float[] data = new float[(int)(SampleRate * length)];
        System.Random random = new System.Random(11);

        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float ring = Mathf.Sin(2f * Mathf.PI * 2900f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 4370f * t) * 0.3f;
            float scrape = ((float)random.NextDouble() * 2f - 1f) * Mathf.Clamp01(1f - t / 0.12f) * 0.5f;
            float envelope = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 7f);
            data[i] = (ring + scrape) * envelope * 0.5f;
        }

        draw = Create("Draw", data);
        return draw;
    }

    public static AudioClip Swoosh()
    {
        if (swoosh != null) return swoosh;

        float length = 0.3f;
        float[] data = new float[(int)(SampleRate * length)];
        System.Random random = new System.Random(5);
        float low = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float k = t / length;
            float noise = (float)random.NextDouble() * 2f - 1f;
            float cutoff = Mathf.Lerp(0.05f, 0.35f, Mathf.Sin(k * Mathf.PI));
            low += (noise - low) * cutoff;
            data[i] = low * Mathf.Sin(k * Mathf.PI) * 1.6f;
        }

        swoosh = Create("Swoosh", data);
        return swoosh;
    }

    public static AudioClip Gurgle()
    {
        if (gurgle != null) return gurgle;

        float length = 0.7f;
        float[] data = new float[(int)(SampleRate * length)];
        System.Random random = new System.Random(3);
        float phase = 0f;
        float low = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float k = t / length;
            float frequency = Mathf.Lerp(90f, 220f, k) * (1f + 0.3f * Mathf.Sin(t * 2f * Mathf.PI * 14f));
            phase += 2f * Mathf.PI * frequency / SampleRate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            low += (noise - low) * 0.08f;

            float bubbles = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 9f);
            float envelope = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((length - t) / 0.08f);
            data[i] = (Mathf.Sin(phase) * 0.5f + low * 1.5f) * bubbles * envelope * 0.7f;
        }

        gurgle = Create("Gurgle", data);
        return gurgle;
    }

    public static AudioClip Splat()
    {
        if (splat != null) return splat;

        float length = 0.4f;
        float[] data = new float[(int)(SampleRate * length)];
        System.Random random = new System.Random(9);
        float low = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            low += (noise - low) * Mathf.Lerp(0.5f, 0.05f, t / length);
            float hiss = noise * 0.15f * Mathf.Exp(-t * 4f);
            data[i] = (low * 1.4f * Mathf.Exp(-t * 12f) + hiss) * Mathf.Clamp01(t / 0.004f);
        }

        splat = Create("Splat", data);
        return splat;
    }

    static AudioClip Create(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
