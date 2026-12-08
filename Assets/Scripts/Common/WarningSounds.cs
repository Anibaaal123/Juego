using UnityEngine;

/// <summary>Tipos de aviso sonoro: cada familia de ataques de los jefes suena distinto antes de golpear.</summary>
public enum WarningKind
{
    Melee,    // golpe cuerpo a cuerpo (se puede parar con parry): dos pitidos agudos
    Ranged,   // proyectiles y aliento: silbido que baja
    Ground,   // zona marcada en el suelo, ondas y lluvias: pulsos graves
    Rush,     // embestidas, estocadas y saltos: barrido que sube
    Heavy,    // golpe devastador: zumbido grave y largo
}

/// <summary>Avisos sonoros sintetizados por código (no usan archivos de audio).</summary>
public static class WarningSounds
{
    private static readonly AudioClip[] clips = new AudioClip[5];

    public static void Play(Component owner, WarningKind kind, float volume = 0.8f)
    {
        if (owner == null) return;
        AudioSource src = owner.GetComponent<AudioSource>();
        if (src == null) src = owner.gameObject.AddComponent<AudioSource>();
        src.PlayOneShot(Get(kind), volume);
    }

    public static AudioClip Get(WarningKind kind)
    {
        int i = (int)kind;
        if (clips[i] == null) clips[i] = Synthesize(kind);
        return clips[i];
    }

    private static AudioClip Synthesize(WarningKind kind)
    {
        const int rate = 44100;
        float length;
        switch (kind)
        {
            case WarningKind.Melee: length = 0.32f; break;
            case WarningKind.Ranged: length = 0.4f; break;
            case WarningKind.Ground: length = 0.5f; break;
            case WarningKind.Rush: length = 0.45f; break;
            default: length = 0.9f; break;
        }

        int samples = Mathf.RoundToInt(rate * length);
        var data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float k = t / length;
            float s = 0f;
            switch (kind)
            {
                case WarningKind.Melee:
                {
                    // Dos pitidos agudos cortos (880 Hz y 1175 Hz)
                    float f = t < 0.14f ? 880f : 1175f;
                    float local = t < 0.14f ? t : t - 0.17f;
                    float env = (local >= 0f && local < 0.12f) ? Mathf.Exp(-local * 18f) : 0f;
                    phase += f / rate;
                    s = Mathf.Sign(Mathf.Sin(phase * 2f * Mathf.PI)) * 0.25f * env;
                    break;
                }
                case WarningKind.Ranged:
                {
                    // Silbido que baja de 1500 a 500 Hz
                    float f = Mathf.Lerp(1500f, 500f, k);
                    phase += f / rate;
                    float env = Mathf.Clamp01(t / 0.02f) * (1f - k);
                    s = Mathf.Sin(phase * 2f * Mathf.PI) * 0.5f * env;
                    break;
                }
                case WarningKind.Ground:
                {
                    // Tres pulsos graves (110 Hz)
                    float pulse = Mathf.Repeat(t, 0.16f) / 0.16f;
                    float env = Mathf.Exp(-pulse * 4f) * (t < 0.48f ? 1f : 0f);
                    phase += 110f / rate;
                    s = (Mathf.Sin(phase * 2f * Mathf.PI) + 0.5f * Mathf.Sin(phase * 4f * Mathf.PI)) * 0.55f * env;
                    break;
                }
                case WarningKind.Rush:
                {
                    // Barrido que sube de 300 a 1400 Hz
                    float f = Mathf.Lerp(300f, 1400f, k * k);
                    phase += f / rate;
                    float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((length - t) / 0.06f);
                    float saw = Mathf.Repeat(phase, 1f) * 2f - 1f;
                    s = saw * 0.3f * env;
                    break;
                }
                default:
                {
                    // Zumbido grave que crece (70 Hz con armónicos y tremolo)
                    phase += Mathf.Lerp(70f, 95f, k) / rate;
                    float env = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((length - t) / 0.15f) * (0.5f + 0.5f * k);
                    float trem = 0.7f + 0.3f * Mathf.Sin(t * 2f * Mathf.PI * 16f);
                    float saw = Mathf.Repeat(phase, 1f) * 2f - 1f;
                    s = (saw * 0.45f + Mathf.Sin(phase * 2f * Mathf.PI) * 0.5f) * env * trem;
                    break;
                }
            }
            data[i] = Mathf.Clamp(s, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("Aviso_" + kind, samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
