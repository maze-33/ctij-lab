using UnityEngine;

public static class ProceduralAudio
{
    const int SampleRate = 44100;

    static AudioClip heartbeat;
    static AudioClip screech;
    static AudioClip draw;
    static AudioClip swoosh;
    static AudioClip gurgle;
    static AudioClip splat;
    static AudioClip gunshot;
    static AudioClip click;

    public static AudioClip Heartbeat()
    {
        if (heartbeat != null) return heartbeat;

        float[] data = new float[(int)(SampleRate * 0.45f)];
        AddThump(data, 0f, 1f);
        AddThump(data, 0.17f, 0.7f);
        heartbeat = Create("Heartbeat", data);
        return heartbeat;
    }

    public static AudioClip Screech()
    {
        if (screech != null) return screech;

        float length = 0.7f;
        float[] data = new float[(int)(SampleRate * length)];
        System.Random random = new System.Random(7);
        float phase = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float k = t / length;
            float frequency = Mathf.Lerp(1500f, 500f, k) + Mathf.Sin(t * 70f) * 60f;
            phase += 2f * Mathf.PI * frequency / SampleRate;

            float envelope = Mathf.Clamp01(t / 0.03f) * (1f - k) * (1f - k);
            float tone = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2.01f) * 0.25f;
            float noise = ((float)random.NextDouble() * 2f - 1f) * 0.35f;
            data[i] = (tone + noise) * envelope * 0.8f;
        }

        screech = Create("Screech", data);
        return screech;
    }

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

    public static AudioClip Gunshot()
    {
        if (gunshot != null) return gunshot;

        float length = 0.35f;
        float[] data = new float[(int)(SampleRate * length)];
        System.Random random = new System.Random(13);
        float low = 0f;
        float phase = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            low += (noise - low) * 0.25f;
            phase += 2f * Mathf.PI * Mathf.Lerp(120f, 50f, t / length) / SampleRate;

            float crack = noise * Mathf.Exp(-t * 60f);
            float body = low * Mathf.Exp(-t * 14f);
            float boom = Mathf.Sin(phase) * Mathf.Exp(-t * 18f);
            data[i] = Mathf.Clamp(crack * 0.6f + body * 0.9f + boom * 0.8f, -1f, 1f);
        }

        gunshot = Create("Gunshot", data);
        return gunshot;
    }

    public static AudioClip Click()
    {
        if (click != null) return click;

        float[] data = new float[(int)(SampleRate * 0.25f)];
        AddClick(data, 0f);
        AddClick(data, 0.12f);
        click = Create("Click", data);
        return click;
    }

    static void AddClick(float[] data, float start)
    {
        int offset = (int)(start * SampleRate);
        System.Random random = new System.Random(offset + 1);

        for (int i = 0; i < 1500 && offset + i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float ring = Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.6f;
            float noise = ((float)random.NextDouble() * 2f - 1f) * 0.4f;
            data[offset + i] += (ring + noise) * Mathf.Exp(-t * 180f) * 0.7f;
        }
    }

    static void AddThump(float[] data, float start, float strength)
    {
        int offset = (int)(start * SampleRate);
        int length = (int)(0.16f * SampleRate);
        float phase = 0f;

        for (int i = 0; i < length && offset + i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float frequency = Mathf.Lerp(65f, 38f, t / 0.16f);
            phase += 2f * Mathf.PI * frequency / SampleRate;

            float envelope = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 28f);
            data[offset + i] += Mathf.Sin(phase) * envelope * strength;
        }
    }

    static AudioClip Create(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
