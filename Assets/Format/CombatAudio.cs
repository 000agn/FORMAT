using System.Collections.Generic;
using UnityEngine;

internal static class CombatAudio
{
    internal enum Cue { Shot, Hit, Hurt, Pickup, WaveStart, WaveClear, Drone, Alert, Boom, Swing, EnemyShot, Whiz, IncomingImpact, MagazineClick, SlideClick }
    private static readonly Dictionary<Cue, AudioClip> clips = new();
    private static AudioSource local;

    internal static void Play(Cue cue, float volume = .45f)
    {
        if (!local)
        {
            var host = new GameObject("Combat feedback audio");
            local = host.AddComponent<AudioSource>();
        }
        local.PlayOneShot(Clip(cue), volume);
    }

    internal static void At(Cue cue, Vector3 position, float volume) =>
        AudioSource.PlayClipAtPoint(Clip(cue), position, volume);

    internal static AudioClip Clip(Cue cue)
    {
        if (clips.TryGetValue(cue, out AudioClip clip) && clip) return clip;
        var (length, frequency, noise, fall) = cue switch
        {
            Cue.Shot => (.19f, 156f, .75f, 24f),
            Cue.Hit => (.055f, 940f, .14f, 43f),
            Cue.Hurt => (.22f, 111f, .24f, 12f),
            Cue.Pickup => (.16f, 670f, .015f, 16f),
            Cue.WaveStart => (.43f, 245f, .035f, 6f),
            Cue.WaveClear => (.47f, 510f, .02f, 6f),
            Cue.Drone => (1f, 110f, 0f, 0f),
            Cue.Alert => (.27f, 304f, .18f, 9f),
            Cue.Boom => (.72f, 62f, .46f, 6f),
            Cue.EnemyShot => (.24f, 225f, .68f, 18f),
            Cue.Whiz => (.13f, 1450f, .22f, 22f),
            Cue.IncomingImpact => (.16f, 91f, .55f, 23f),
            Cue.MagazineClick => (.084f, 506f, .58f, 37f),
            Cue.SlideClick => (.11f, 690f, .74f, 28f),
            _ => (.19f, 175f, .62f, 17f)
        };
        const int rate = 22050;
        var samples = new float[Mathf.RoundToInt(rate * length)];
        var random = new System.Random((int)cue + 81);
        float filtered = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float signal = (float)random.NextDouble() * 2 - 1;
            filtered = Mathf.Lerp(filtered, signal, cue == Cue.Shot ? .65f : .22f);
            float hz = cue == Cue.Pickup || cue == Cue.WaveClear ? frequency * (t > length * .32f ? 1.48f : 1) : frequency;
            float phase = 2 * Mathf.PI * hz * t;
            if (cue == Cue.Hurt || cue == Cue.Boom || cue == Cue.Whiz) phase *= 1f - .43f * t / length;
            float tone = Mathf.Sin(phase) * .64f + Mathf.Sin(phase * 2) * .23f + Mathf.Sin(phase * 3) * .13f;
            float envelope = cue == Cue.Drone ? .43f : Mathf.Min(t * 420, 1) * Mathf.Exp(-t * fall) * Mathf.Clamp01((length - t) * 35);
            samples[i] = (tone * (1-noise) + filtered * noise) * envelope;
        }
        clip = AudioClip.Create(cue.ToString(), samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clips[cue] = clip;
    }
}
