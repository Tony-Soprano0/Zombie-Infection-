using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Editor-only: synthesises the game's music loops into WAV files (no copyrighted music is used).
/// Synthwave / darksynth style: driving bass, arpeggio, pads, kick/snare/hats.
/// Each track is a seamless loop: the loop length is a whole number of bars.
/// </summary>
public static class MusicGenerator
{
    const int Rate = 22050;

    public static void GenerateAll(string folder)
    {
        Directory.CreateDirectory(folder);
        // Am - F - C - G  (menu: slow and moody)
        Write(Path.Combine(folder, "music_menu.wav"), Render(92, new[] { 57, 53, 48, 55 }, 8, Style.Menu, 11));
        // Dm - Bb - F - C  (level: driving)
        Write(Path.Combine(folder, "music_level.wav"), Render(124, new[] { 50, 46, 53, 48 }, 16, Style.Level, 23));
        // Em - C - D - B  (boss: heavy and fast)
        Write(Path.Combine(folder, "music_boss.wav"), Render(142, new[] { 52, 48, 50, 47 }, 16, Style.Boss, 37));
        // Cm - Ab - Eb - Bb  (story: ambient)
        Write(Path.Combine(folder, "music_story.wav"), Render(70, new[] { 48, 44, 51, 46 }, 4, Style.Story, 5));
    }

    enum Style { Menu, Level, Boss, Story }

    static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    static float[] Render(float bpm, int[] chordRoots, int bars, Style style, int seed)
    {
        System.Random rng = new System.Random(seed);
        float beat = 60f / bpm;
        float step = beat / 4f;                     // 16th notes
        int totalSteps = bars * 16;
        int length = Mathf.RoundToInt(totalSteps * step * Rate);
        float[] buf = new float[length];

        for (int s = 0; s < totalSteps; s++)
        {
            int bar = s / 16;
            int inBar = s % 16;
            int root = chordRoots[bar % chordRoots.Length];
            bool minor = (bar % chordRoots.Length) == 0 || style == Style.Boss;
            int third = minor ? 3 : 4;
            int[] chord = { root, root + third, root + 7, root + 12 };
            int start = Mathf.RoundToInt(s * step * Rate);

            // ---- Drums ----
            if (style != Style.Story)
            {
                bool kick = style == Style.Menu ? (inBar == 0 || inBar == 10) : (inBar % 4 == 0);
                if (style == Style.Boss && (inBar == 6 || inBar == 14)) kick = true;
                if (kick) AddKick(buf, start, 0.85f);
                if (inBar == 4 || inBar == 12) AddSnare(buf, start, style == Style.Menu ? 0.35f : 0.5f, rng);
                if (style != Style.Menu || inBar % 4 == 2)
                    if (inBar % 2 == 0 || style == Style.Boss) AddHat(buf, start, inBar % 4 == 2 ? 0.14f : 0.07f, rng);
            }

            // ---- Bass ----
            if (style == Style.Story)
            {
                if (inBar == 0) AddTone(buf, start, step * 16, Freq(root - 12), 0.22f, Wave.Sine, 0.3f, 0.8f);
            }
            else
            {
                bool play = style == Style.Menu ? (inBar % 4 == 0 || inBar == 14) : (inBar % 2 == 0);
                if (style == Style.Boss) play = true;
                if (play)
                {
                    int n = root - 12 + ((style == Style.Level && inBar % 8 == 6) ? 12 : 0);
                    AddTone(buf, start, step * (style == Style.Menu ? 3.5f : 0.9f), Freq(n), style == Style.Boss ? 0.2f : 0.18f, Wave.Saw, 0.005f, 0.05f, lowpass: 0.12f);
                }
            }

            // ---- Arpeggio ----
            if (style == Style.Level || style == Style.Boss || (style == Style.Menu && bar >= 2))
            {
                int[] pattern = { 0, 1, 2, 3, 2, 1, 2, 3 };
                int note = chord[pattern[inBar % 8]] + 12;
                float vol = style == Style.Menu ? 0.06f : 0.075f;
                if (style == Style.Level && bar % 8 >= 4) note += (inBar % 8 == 7) ? 2 : 0;
                AddTone(buf, start, step * 0.9f, Freq(note), vol, Wave.Square, 0.003f, 0.08f, lowpass: 0.25f);
                // simple echo
                int echo = start + Mathf.RoundToInt(step * 3 * Rate);
                if (echo < length) AddTone(buf, echo, step * 0.9f, Freq(note), vol * 0.35f, Wave.Square, 0.003f, 0.08f, lowpass: 0.15f);
            }

            // ---- Pad (whole bar) ----
            if (inBar == 0)
            {
                float padVol = style == Style.Story ? 0.06f : style == Style.Menu ? 0.05f : 0.03f;
                foreach (int n in new[] { chord[0], chord[1], chord[2] })
                    AddTone(buf, start, step * 16, Freq(n), padVol, Wave.Saw, 0.6f, 0.6f, lowpass: 0.04f, detune: true);
            }

            // ---- Lead melody for story / menu (sparse) ----
            if ((style == Style.Story && inBar == 8 && bar % 2 == 1) || (style == Style.Menu && (inBar == 6 || inBar == 12) && bar % 2 == 1))
            {
                int n = chord[rng.Next(0, 3)] + 24;
                AddTone(buf, start, step * 6, Freq(n), 0.05f, Wave.Triangle, 0.05f, 0.5f);
            }
        }

        // Normalise + soft clip.
        float peak = 0.0001f;
        foreach (float v in buf) peak = Mathf.Max(peak, Mathf.Abs(v));
        float gain = 0.85f / peak;
        for (int i = 0; i < length; i++) buf[i] = (float)Math.Tanh(buf[i] * gain * 1.2f) * 0.85f;
        // Tiny fade at the ends so the loop point never clicks.
        int fade = Rate / 200;
        for (int i = 0; i < fade; i++) { float k = i / (float)fade; buf[i] *= k; buf[length - 1 - i] *= k; }
        return buf;
    }

    enum Wave { Sine, Square, Saw, Triangle }

    static void AddTone(float[] buf, int start, float seconds, float freq, float vol, Wave wave, float attack, float release, float lowpass = 1f, bool detune = false)
    {
        int n = Mathf.RoundToInt(seconds * Rate);
        float phase = 0f, phase2 = 0f, lp = 0f;
        for (int i = 0; i < n && start + i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Min(1f, t / Mathf.Max(0.0005f, attack));
            float tail = seconds - t;
            if (tail < release) env *= Mathf.Max(0f, tail / release);
            phase += freq / Rate; if (phase > 1f) phase -= 1f;
            phase2 += freq * 1.006f / Rate; if (phase2 > 1f) phase2 -= 1f;
            float v = Osc(wave, phase);
            if (detune) v = (v + Osc(wave, phase2)) * 0.5f;
            lp += (v - lp) * lowpass;          // one-pole low-pass: softens harsh waves
            buf[start + i] += lp * vol * env;
        }
    }

    static float Osc(Wave w, float p)
    {
        switch (w)
        {
            case Wave.Square: return p < 0.5f ? 1f : -1f;
            case Wave.Saw: return 2f * p - 1f;
            case Wave.Triangle: return 1f - 4f * Mathf.Abs(p - 0.5f);
            default: return Mathf.Sin(p * Mathf.PI * 2f);
        }
    }

    static void AddKick(float[] buf, int start, float vol)
    {
        int n = Rate / 5;
        float phase = 0f;
        for (int i = 0; i < n && start + i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float f = 50f + 110f * Mathf.Exp(-t * 30f);
            phase += f / Rate;
            buf[start + i] += Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Exp(-t * 14f) * vol;
        }
    }

    static void AddSnare(float[] buf, int start, float vol, System.Random rng)
    {
        int n = Rate / 6;
        float lp = 0f;
        for (int i = 0; i < n && start + i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += (noise - lp) * 0.5f;
            float body = Mathf.Sin(t * 190f * Mathf.PI * 2f) * Mathf.Exp(-t * 30f);
            buf[start + i] += (lp * Mathf.Exp(-t * 18f) * 0.8f + body * 0.5f) * vol;
        }
    }

    static void AddHat(float[] buf, int start, float vol, System.Random rng)
    {
        int n = Rate / 25;
        float prev = 0f;
        for (int i = 0; i < n && start + i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            float hp = noise - prev;       // crude high-pass
            prev = noise;
            buf[start + i] += hp * Mathf.Exp(-t * 80f) * vol;
        }
    }

    static void Write(string path, float[] samples)
    {
        using (var fs = new FileStream(path, FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            int dataBytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + dataBytes);
            w.Write(new[] { 'W', 'A', 'V', 'E' });
            w.Write(new[] { 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);          // PCM
            w.Write((short)1);          // mono
            w.Write(Rate);
            w.Write(Rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' });
            w.Write(dataBytes);
            foreach (float s in samples) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
        }
    }
}
