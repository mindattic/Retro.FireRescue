using System.Collections.Generic;
using UnityEngine;

namespace FireRescue
{
    /// <summary>
    /// One-voice square-wave beeper. Every sound is baked at start-up; a new sound cuts the old one
    /// unless the old one has the higher priority and is still playing.
    /// </summary>
    public sealed class Buzzer
    {
        const int Rate = 44100;
        readonly AudioSource src;
        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        Sfx current;
        public bool Muted;

        public Buzzer(GameObject host)
        {
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.volume = 0.30f;
            src.spatialBlend = 0f;

            clips[Sfx.Tick] = Bake("tick", 0.25f, 30f, (520f, 0.022f));
            clips[Sfx.Move] = Bake("move", 0.35f, 22f, (700f, 0.03f));
            clips[Sfx.Bounce] = Bake("bounce", 0.6f, 9f, (988f, 0.035f), (1319f, 0.05f));
            clips[Sfx.Rescue] = Bake("rescue", 0.6f, 6f, (1568f, 0.07f), (0f, 0.03f), (1568f, 0.07f), (0f, 0.03f), (2093f, 0.12f));
            clips[Sfx.Miss] = Bake("miss", 0.8f, 2.5f, (196f, 0.12f), (165f, 0.12f), (131f, 0.30f));
            clips[Sfx.Milestone] = Bake("milestone", 0.65f, 4f, (1047f, 0.08f), (1319f, 0.08f), (1568f, 0.08f), (2093f, 0.25f));
            clips[Sfx.Start] = Bake("start", 0.55f, 5f, (784f, 0.09f), (988f, 0.09f), (1175f, 0.09f), (1568f, 0.20f));
            clips[Sfx.GameOver] = Bake("gameover", 0.7f, 2f, (392f, 0.18f), (330f, 0.18f), (262f, 0.18f), (196f, 0.45f));
            clips[Sfx.Pause] = Bake("pause", 0.4f, 12f, (880f, 0.05f), (0f, 0.03f), (660f, 0.06f));
            clips[Sfx.LastMiss] = Bake("lastmiss", 0.7f, 2.5f, (196f, 0.12f), (131f, 0.22f), (0f, 0.06f), (1175f, 0.08f), (0f, 0.05f), (1175f, 0.08f), (0f, 0.05f), (1175f, 0.12f));
            clips[Sfx.Back] = Bake("back", 0.4f, 12f, (660f, 0.05f), (440f, 0.08f));
            clips[Sfx.Select] = Bake("select", 0.35f, 18f, (880f, 0.04f));
            // Arcade mode: pitch slides (a frequency of 0 is a rest).
            clips[Sfx.Boing] = Sweep("boing", 0.5f, 5f, (240f, 620f, 0.09f), (620f, 520f, 0.06f));
            clips[Sfx.BoingHeavy] = Sweep("boingheavy", 0.6f, 4f, (120f, 320f, 0.13f), (320f, 260f, 0.07f));
            clips[Sfx.BoingLight] = Sweep("boinglight", 0.45f, 6f, (520f, 1250f, 0.07f), (1250f, 1100f, 0.04f));
            clips[Sfx.Bark] = Sweep("bark", 0.6f, 5f, (430f, 250f, 0.06f), (0f, 0f, 0.04f), (450f, 260f, 0.07f));
            clips[Sfx.Meow] = Sweep("meow", 0.5f, 2.5f, (560f, 900f, 0.09f), (900f, 540f, 0.17f));
            clips[Sfx.Squawk] = Sweep("squawk", 0.5f, 3f, (1600f, 1150f, 0.07f), (0f, 0f, 0.02f), (1500f, 1000f, 0.10f));
        }

        static int Priority(Sfx s)
        {
            switch (s)
            {
                case Sfx.Tick: return 0;
                case Sfx.Move: return 1;
                case Sfx.Bounce: return 2;
                case Sfx.Pause:
                case Sfx.Back:
                case Sfx.Select: return 2;
                case Sfx.Boing:
                case Sfx.BoingHeavy:
                case Sfx.BoingLight:
                case Sfx.Bark:
                case Sfx.Meow: return 2;
                case Sfx.Squawk: return 3;
                case Sfx.Rescue: return 3;
                case Sfx.Miss:
                case Sfx.LastMiss: return 4;
                case Sfx.Start: return 4;
                case Sfx.Milestone: return 5;
                default: return 6;
            }
        }

        public void Play(Sfx s)
        {
            if (Muted) return;
            if (src.isPlaying && Priority(current) > Priority(s)) return;
            current = s;
            src.Stop();
            src.clip = clips[s];
            src.Play();
        }

        /// <summary>Square-wave slides from f0 to f1 over each note, with a ring-off decay; f0 of 0 is a rest.</summary>
        static AudioClip Sweep(string name, float volume, float decay, params (float f0, float f1, float dur)[] notes)
        {
            var samples = new List<float>();
            foreach ((float f0, float f1, float dur) in notes)
            {
                int n = Mathf.CeilToInt(Rate * dur);
                int fade = Mathf.Min(n, Mathf.CeilToInt(Rate * 0.003f));
                float phase = 0f;
                for (int i = 0; i < n; i++)
                {
                    if (f0 <= 0f) { samples.Add(0f); continue; }
                    float t = i / (float)Rate;
                    float env = Mathf.Exp(-decay * t / Mathf.Max(0.05f, dur));
                    if (i >= n - fade) env *= (n - i) / (float)fade;
                    phase += Mathf.Lerp(f0, f1, i / (float)n) / Rate;
                    if (phase >= 1f) phase -= 1f;
                    samples.Add((phase < 0.5f ? 1f : -1f) * env * volume);
                }
            }
            AudioClip clip = AudioClip.Create(name, samples.Count, 1, Rate, false);
            clip.SetData(samples.ToArray(), 0);
            return clip;
        }

        /// <summary>Concatenated square-wave notes, each with a ring-off decay; frequency 0 is a rest.</summary>
        static AudioClip Bake(string name, float volume, float decay, params (float freq, float dur)[] notes)
        {
            var samples = new List<float>();
            foreach ((float freq, float dur) in notes)
            {
                int n = Mathf.CeilToInt(Rate * dur);
                int fade = Mathf.Min(n, Mathf.CeilToInt(Rate * 0.003f));
                float phase = 0f, step = freq / Rate;
                for (int i = 0; i < n; i++)
                {
                    if (freq <= 0f) { samples.Add(0f); continue; }
                    float t = i / (float)Rate;
                    float env = Mathf.Exp(-decay * t * 4f / Mathf.Max(0.05f, dur * 4f));
                    if (i >= n - fade) env *= (n - i) / (float)fade;
                    float wave = phase < 0.5f ? 1f : -1f;
                    phase += step;
                    if (phase >= 1f) phase -= 1f;
                    samples.Add(wave * env * volume);
                }
            }
            AudioClip clip = AudioClip.Create(name, samples.Count, 1, Rate, false);
            clip.SetData(samples.ToArray(), 0);
            return clip;
        }
    }
}
