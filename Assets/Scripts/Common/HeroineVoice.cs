using UnityEngine;

public enum VoiceKind { Attack, Charged, Hurt, Death }

/// <summary>
/// Voz de la Heroína sintetizada por código: grito de ataque («¡Hya!»), grito de golpe cargado, quejido al recibir
/// daño y lamento al morir. Es una voz aguda con formantes de vocal "a", más armónicos y un poco de aire al inicio.
/// </summary>
public static class HeroineVoice
{
    private static readonly AudioClip[] clips = new AudioClip[4];

    public static AudioClip Get(VoiceKind kind)
    {
        int i = (int)kind;
        if (clips[i] == null) clips[i] = Synthesize(kind);
        return clips[i];
    }

    private static AudioClip Synthesize(VoiceKind kind)
    {
        const int rate = 44100;
        float length, f0Start, f0End, f1, f2, breath, vibrato;
        switch (kind)
        {
            case VoiceKind.Charged: length = 0.42f; f0Start = 485f; f0End = 600f; f1 = 920f; f2 = 1560f; breath = 0.25f; vibrato = 0.012f; break;
            case VoiceKind.Hurt: length = 0.32f; f0Start = 540f; f0End = 390f; f1 = 840f; f2 = 1350f; breath = 0.07f; vibrato = 0.02f; break;
            case VoiceKind.Death: length = 0.75f; f0Start = 495f; f0End = 240f; f1 = 760f; f2 = 1240f; breath = 0.05f; vibrato = 0.03f; break;
            default: length = 0.24f; f0Start = 460f; f0End = 380f; f1 = 890f; f2 = 1510f; breath = 0.2f; vibrato = 0.01f; break;
        }

        int samples = Mathf.RoundToInt(rate * length);
        var data = new float[samples];
        var rng = new System.Random(11 + (int)kind);
        const int harmonics = 24;
        var phases = new float[harmonics];
        float noise = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float k = t / length;
            float f0 = Mathf.Lerp(f0Start, f0End, k) * (1f + vibrato * Mathf.Sin(t * 2f * Mathf.PI * 6f));

            float s = 0f;
            for (int h = 1; h <= harmonics; h++)
            {
                float f = f0 * h;
                if (f > 5000f) break;
                phases[h - 1] = Mathf.Repeat(phases[h - 1] + f / rate, 1f);
                // Realce de los formantes F1 y F2 (campanas) sobre una caída natural de los armónicos
                float d1 = (f - f1) / 220f, d2 = (f - f2) / 320f;
                float gain = (Mathf.Exp(-d1 * d1) + 0.7f * Mathf.Exp(-d2 * d2) + 0.04f) / Mathf.Sqrt(h);
                s += Mathf.Sin(phases[h - 1] * 2f * Mathf.PI) * gain;
            }
            s *= 0.45f;

            // Aire al comienzo ("h" de «hya»): ruido filtrado hacia agudos
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            float hp = raw - noise;
            noise = Mathf.Lerp(noise, raw, 0.35f);
            s += hp * breath * Mathf.Exp(-t * 22f);

            float attack = Mathf.Clamp01(t / 0.03f);
            float release = Mathf.Clamp01((length - t) / (length * 0.45f));
            data[i] = Mathf.Clamp(s * attack * release * 0.6f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("VozHeroina_" + kind, samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Reproduce la voz en una fuente de audio aparte (para no heredar el tono de la espada).</summary>
    public static void Play(Component owner, VoiceKind kind, float volume = 0.65f)
    {
        if (owner == null) return;
        Transform child = owner.transform.Find("Voz");
        AudioSource src;
        if (child == null)
        {
            var go = new GameObject("Voz");
            go.transform.SetParent(owner.transform, false);
            src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
        }
        else src = child.GetComponent<AudioSource>();
        src.pitch = 1f + Random.Range(-0.04f, 0.04f);
        src.PlayOneShot(Get(kind), volume);
    }
}
