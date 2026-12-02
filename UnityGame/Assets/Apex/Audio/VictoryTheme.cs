using System;
using System.Collections.Generic;

namespace Apex.Audio
{
    /// <summary>
    /// Original victory anthem ("Apex Triumph", D major, 112 bpm, ~31 s), synthesised in code: brass melody,
    /// string pad and ostinato, bass, timpani, drums, cymbals and a Schroeder reverb. Thread-safe (pure maths),
    /// so it can be rendered off the main thread. Output is interleaved stereo at 44.1 kHz.
    /// </summary>
    public static class VictoryTheme
    {
        public const int SampleRate = 44100;
        private const float Bpm = 112f;
        private const float Beat = 60f / Bpm;
        private const float Bar = 4f * Beat;
        private const int Bars = 13;
        private const float Tail = 3.5f;

        private static float Midi(int m) => 440f * (float)Math.Pow(2.0, (m - 69) / 12.0);

        // chords (mid register) and roots per bar; bar 8 is half G / half A
        private static readonly int[] D = { 62, 66, 69 }, Bm = { 59, 62, 66 }, G = { 59, 62, 67 }, A = { 61, 64, 69 };
        private static readonly int[][] ChordOfBar = { D, D, D, Bm, G, A, D, A, G, D, G, A, D };
        private static readonly int[] RootOfBar = { 38, 38, 38, 35, 43, 45, 38, 45, 43, 38, 43, 45, 38 };

        // melody: bar, beat, length (beats), midi
        private static readonly float[,] Melody =
        {
            // horn call (bar 1)
            { 1, 0, 0.5f, 57 }, { 1, 0.5f, 0.5f, 62 }, { 1, 1, 0.5f, 66 }, { 1, 1.5f, 0.5f, 69 }, { 1, 2, 2, 74 },
            // theme A
            { 2, 0, 1.5f, 74 }, { 2, 1.5f, 0.5f, 69 }, { 2, 2, 1, 74 }, { 2, 3, 1, 76 },
            { 3, 0, 2, 78 }, { 3, 2, 1, 76 }, { 3, 3, 1, 74 },
            { 4, 0, 1.5f, 71 }, { 4, 1.5f, 0.5f, 73 }, { 4, 2, 1, 74 }, { 4, 3, 1, 76 },
            { 5, 0, 3, 69 }, { 5, 3, 0.5f, 73 }, { 5, 3.5f, 0.5f, 76 },
            // theme B
            { 6, 0, 1.5f, 74 }, { 6, 1.5f, 0.5f, 69 }, { 6, 2, 1, 74 }, { 6, 3, 1, 78 },
            { 7, 0, 2, 81 }, { 7, 2, 1, 79 }, { 7, 3, 1, 78 },
            { 8, 0, 1, 76 }, { 8, 1, 1, 78 }, { 8, 2, 1, 79 }, { 8, 3, 1, 76 },
            { 9, 0, 2, 74 }, { 9, 2, 1, 71 }, { 9, 3, 1, 74 },
            // climax
            { 10, 0, 1, 71 }, { 10, 1, 1, 74 }, { 10, 2, 2, 79 },
            { 11, 0, 1.5f, 81 }, { 11, 1.5f, 0.5f, 79 }, { 11, 2, 1, 78 }, { 11, 3, 1, 76 },
        };

        public static float[] Render()
        {
            int n = (int)((Bars * Bar + Tail) * SampleRate);
            var L = new float[n];
            var R = new float[n];

            for (int bar = 0; bar < Bars; bar++)
            {
                float t0 = bar * Bar;
                bool split = bar == 8;
                int[] chord = ChordOfBar[bar];
                float barLen = bar == Bars - 1 ? Bar + Tail - 0.5f : Bar;
                float padVel = bar < 2 ? 0.55f + 0.2f * bar : (bar < 6 ? 0.7f : 0.85f);

                // string pad (sustained chord, wide stereo)
                if (split)
                {
                    foreach (int m in G) Pad(L, R, t0, Bar * 0.5f, Midi(m), padVel);
                    foreach (int m in A) Pad(L, R, t0 + Bar * 0.5f, Bar * 0.5f, Midi(m), padVel);
                }
                else foreach (int m in chord) Pad(L, R, t0, barLen, Midi(m), padVel);

                // bass (celli / contrabass)
                if (split)
                {
                    Bass(L, R, t0, Bar * 0.5f, Midi(43));
                    Bass(L, R, t0 + Bar * 0.5f, Bar * 0.5f, Midi(45));
                }
                else Bass(L, R, t0, barLen, Midi(RootOfBar[bar]));

                // driving 16th-note ostinato (bars 2..11)
                if (bar >= 2 && bar <= 11)
                {
                    int[] pat = { 0, 2, 1, 2 };
                    for (int s = 0; s < 16; s++)
                    {
                        int[] c = split && s >= 8 ? A : (split ? G : chord);
                        int m = c[pat[s % 4]] + (s % 8 >= 4 ? 12 : 0);
                        float vel = (s % 4 == 0 ? 0.9f : 0.6f) * (bar >= 6 ? 1f : 0.8f);
                        Ostinato(L, R, t0 + s * Beat * 0.25f, Midi(m), vel, s % 2 == 0 ? -0.35f : 0.35f);
                    }
                }

                // percussion
                if (bar >= 2 && bar <= 11)
                {
                    float root = Midi(RootOfBar[bar] + (RootOfBar[bar] < 40 ? 12 : 0));
                    Timpani(L, R, t0, root, 0.9f);
                    Timpani(L, R, t0 + 2 * Beat, root, 0.7f);
                    Drum(L, R, t0, 1f);
                    if (bar >= 6)
                    {
                        Drum(L, R, t0 + 2.5f * Beat, 0.7f);
                        Drum(L, R, t0 + 3f * Beat, 0.85f);
                    }
                }
            }

            // timpani rolls (intro bar 1, climax bar 11) and cymbals
            Roll(L, R, 1 * Bar, Bar, Midi(50), 0.15f, 0.8f);
            Roll(L, R, 11 * Bar + 2 * Beat, 2 * Beat, Midi(57), 0.3f, 1f);
            Swell(L, R, 0f, 2 * Bar, 0.5f);
            Swell(L, R, 11 * Bar + 2 * Beat, 2 * Beat, 0.6f);
            foreach (int b in new[] { 2, 6, 10, 12 }) Crash(L, R, b * Bar, b == 12 ? 1f : 0.7f);

            // melody: brass, doubled an octave up by strings from theme B on
            for (int i = 0; i < Melody.GetLength(0); i++)
            {
                int bar = (int)Melody[i, 0];
                float start = bar * Bar + Melody[i, 1] * Beat;
                float len = Melody[i, 2] * Beat;
                float f = Midi((int)Melody[i, 3]);
                float vel = bar == 1 ? 0.75f : (bar < 6 ? 0.85f : 1f);
                Brass(L, R, start, len, f, vel, 0f);
                if (bar >= 6) Brass(L, R, start, len, f * 0.5f, vel * 0.55f, -0.25f);
                if (bar >= 6) Lead(L, R, start, len, f * 2f, vel * 0.35f);
            }

            // final tutti: D major chord with high D, held into the tail
            float end = 12 * Bar, hold = Bar + Tail - 0.6f;
            foreach (int m in new[] { 62, 66, 69, 74, 78, 81 }) Brass(L, R, end, hold, Midi(m), 0.85f, (m % 3 - 1) * 0.3f);
            Lead(L, R, end, hold, Midi(86), 0.4f);
            Timpani(L, R, end, Midi(50), 1f);
            Drum(L, R, end, 1.2f);

            Reverb(L, R, 0.24f);

            // master: soft clip, normalise, fade the reverb tail, interleave
            float peak = 1e-6f;
            for (int i = 0; i < n; i++)
            {
                L[i] = (float)Math.Tanh(L[i] * 0.9f);
                R[i] = (float)Math.Tanh(R[i] * 0.9f);
                peak = Math.Max(peak, Math.Max(Math.Abs(L[i]), Math.Abs(R[i])));
            }
            float k = 0.85f / peak;
            int fade = (int)(1.2f * SampleRate);
            var outp = new float[n * 2];
            for (int i = 0; i < n; i++)
            {
                float g = k * (i > n - fade ? (n - i) / (float)fade : 1f);
                outp[i * 2] = L[i] * g;
                outp[i * 2 + 1] = R[i] * g;
            }
            return outp;
        }

        // ------------------------------------------------------------------ instruments

        private static float Saw(double phase) => (float)(2.0 * (phase - Math.Floor(phase)) - 1.0);
        private static float Lp(float fc) => 1f - (float)Math.Exp(-2.0 * Math.PI * Math.Min(fc, 16000f) / SampleRate);

        private static void Add(float[] L, float[] R, int i, float s, float pan)
        {
            if (i < 0 || i >= L.Length) return;
            L[i] += s * (pan <= 0 ? 1f : 1f - pan);
            R[i] += s * (pan >= 0 ? 1f : 1f + pan);
        }

        private static void Brass(float[] L, float[] R, float start, float len, float f, float vel, float pan)
        {
            int i0 = (int)(start * SampleRate);
            float rel = 0.25f;
            int n = (int)((len + rel) * SampleRate);
            double p1 = 0, p2 = 0.33, p3 = 0.66;
            float y1 = 0, y2 = 0;
            for (int j = 0; j < n; j++)
            {
                float t = j / (float)SampleRate;
                float env = Math.Min(1f, t / 0.06f) * (t > len ? (float)Math.Exp(-(t - len) / 0.08f) : 1f);
                float swell = 0.85f + 0.15f * Math.Min(1f, t / 0.5f);
                float vib = 1f + (t > 0.3f ? 0.004f * (float)Math.Sin(2 * Math.PI * 5.5 * t) : 0f);
                double inc = f * vib / SampleRate;
                p1 += inc; p2 += inc * 1.0025; p3 += inc * 0.9975;
                float s = (Saw(p1) + Saw(p2) + Saw(p3)) / 3f;
                float bright = Math.Min(1f, t / 0.08f);
                float a = Lp(f * (1.2f + 4.5f * bright * vel));
                y1 += (s - y1) * a; y2 += (y1 - y2) * a;
                Add(L, R, i0 + j, y2 * env * swell * vel * 0.32f, pan);
            }
        }

        private static void Lead(float[] L, float[] R, float start, float len, float f, float vel)
        {
            int i0 = (int)(start * SampleRate);
            int n = (int)((len + 0.3f) * SampleRate);
            double p1 = 0, p2 = 0.5;
            float y = 0;
            float a = Lp(3200f);
            for (int j = 0; j < n; j++)
            {
                float t = j / (float)SampleRate;
                float env = Math.Min(1f, t / 0.12f) * (t > len ? (float)Math.Exp(-(t - len) / 0.12f) : 1f);
                float vib = 1f + 0.005f * (float)Math.Sin(2 * Math.PI * 5.2 * t) * Math.Min(1f, t / 0.4f);
                double inc = f * vib / SampleRate;
                p1 += inc * 1.003; p2 += inc * 0.997;
                y += ((Saw(p1) + Saw(p2)) * 0.5f - y) * a;
                Add(L, R, i0 + j, y * env * vel * 0.3f, 0.2f);
            }
        }

        private static void Pad(float[] L, float[] R, float start, float len, float f, float vel)
        {
            int i0 = (int)(start * SampleRate);
            int n = (int)((len + 0.5f) * SampleRate);
            var ph = new double[4];
            float[] det = { 0.996f, 1.0015f, 0.9985f, 1.004f };
            float yl = 0, yr = 0, a = Lp(1900f);
            for (int j = 0; j < n; j++)
            {
                float t = j / (float)SampleRate;
                float env = Math.Min(1f, t / 0.35f) * (t > len ? (float)Math.Exp(-(t - len) / 0.25f) : 1f);
                float vib = 1f + 0.003f * (float)Math.Sin(2 * Math.PI * 4.8 * t);
                for (int k = 0; k < 4; k++) ph[k] += f * det[k] * vib / SampleRate;
                float sl = (Saw(ph[0]) + Saw(ph[1])) * 0.5f, sr = (Saw(ph[2]) + Saw(ph[3])) * 0.5f;
                yl += (sl - yl) * a; yr += (sr - yr) * a;
                int i = i0 + j;
                if (i >= L.Length) break;
                L[i] += yl * env * vel * 0.12f;
                R[i] += yr * env * vel * 0.12f;
            }
        }

        private static void Ostinato(float[] L, float[] R, float start, float f, float vel, float pan)
        {
            int i0 = (int)(start * SampleRate);
            int n = (int)(0.22f * SampleRate);
            double p1 = 0, p2 = 0.4;
            float y = 0, a = Lp(2800f);
            for (int j = 0; j < n; j++)
            {
                float t = j / (float)SampleRate;
                float env = Math.Min(1f, t / 0.004f) * (float)Math.Exp(-t * 16f);
                p1 += f * 1.002 / SampleRate; p2 += f * 0.998 / SampleRate;
                y += ((Saw(p1) + Saw(p2)) * 0.5f - y) * a;
                Add(L, R, i0 + j, y * env * vel * 0.13f, pan);
            }
        }

        private static void Bass(float[] L, float[] R, float start, float len, float f)
        {
            int i0 = (int)(start * SampleRate);
            int n = (int)((len + 0.2f) * SampleRate);
            double p = 0;
            float y = 0, a = Lp(520f);
            for (int j = 0; j < n; j++)
            {
                float t = j / (float)SampleRate;
                float env = Math.Min(1f, t / 0.04f) * (t > len ? (float)Math.Exp(-(t - len) / 0.1f) : 1f);
                float pulse = 0.8f + 0.2f * (float)Math.Exp(-(t % (Beat * 0.5f)) * 8f);
                p += f / SampleRate;
                float s = Saw(p) * 0.6f + (float)Math.Sin(2 * Math.PI * p) * 0.8f;
                y += (s - y) * a;
                Add(L, R, i0 + j, y * env * pulse * 0.3f, 0f);
            }
        }

        private static uint _seed = 12345;
        private static float Noise()
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return (_seed & 0xFFFFFF) / (float)0xFFFFFF * 2f - 1f;
        }

        private static void Timpani(float[] L, float[] R, float start, float f, float vel)
        {
            int i0 = (int)(start * SampleRate);
            int n = (int)(1.6f * SampleRate);
            double p = 0;
            float nf = 0;
            for (int j = 0; j < n; j++)
            {
                float t = j / (float)SampleRate;
                p += f * (1f + 0.03f * (float)Math.Exp(-t * 20f)) / SampleRate;
                float body = (float)(Math.Sin(2 * Math.PI * p) + 0.35 * Math.Sin(2 * Math.PI * p * 1.5)) * (float)Math.Exp(-t * 2.6f);
                nf += (Noise() - nf) * 0.15f;
                float hit = nf * (float)Math.Exp(-t * 60f) * 0.8f;
                Add(L, R, i0 + j, (body + hit) * vel * 0.38f, -0.15f);
            }
        }

        private static void Roll(float[] L, float[] R, float start, float len, float f, float v0, float v1)
        {
            int hits = (int)(len / (Beat * 0.125f));
            for (int h = 0; h < hits; h++)
            {
                float u = h / (float)hits;
                Timpani(L, R, start + h * Beat * 0.125f, f, (v0 + (v1 - v0) * u * u) * 0.45f);
            }
        }

        private static void Drum(float[] L, float[] R, float start, float vel)
        {
            int i0 = (int)(start * SampleRate);
            int n = (int)(0.7f * SampleRate);
            double p = 0;
            float nf = 0;
            for (int j = 0; j < n; j++)
            {
                float t = j / (float)SampleRate;
                p += (48f + 70f * (float)Math.Exp(-t * 30f)) / SampleRate;
                float body = (float)Math.Sin(2 * Math.PI * p) * (float)Math.Exp(-t * 6f);
                nf += (Noise() - nf) * 0.3f;
                Add(L, R, i0 + j, (body + nf * (float)Math.Exp(-t * 40f) * 0.5f) * vel * 0.42f, 0f);
            }
        }

        private static void Crash(float[] L, float[] R, float start, float vel)
        {
            int i0 = (int)(start * SampleRate);
            int n = (int)(3f * SampleRate);
            float prevL = 0, prevR = 0;
            for (int j = 0; j < n; j++)
            {
                float t = j / (float)SampleRate;
                float env = (float)Math.Exp(-t * 1.4f) * Math.Min(1f, t / 0.003f);
                float nl = Noise(), nr = Noise();
                float hl = nl - prevL, hr = nr - prevR;   // crude high-pass
                prevL = nl; prevR = nr;
                int i = i0 + j;
                if (i >= L.Length) break;
                L[i] += hl * env * vel * 0.09f;
                R[i] += hr * env * vel * 0.09f;
            }
        }

        private static void Swell(float[] L, float[] R, float start, float len, float vel)
        {
            int i0 = (int)(start * SampleRate);
            int n = (int)(len * SampleRate);
            float prev = 0;
            for (int j = 0; j < n; j++)
            {
                float u = j / (float)n;
                float nz = Noise();
                float h = nz - prev;
                prev = nz;
                float env = u * u * u;
                int i = i0 + j;
                if (i >= L.Length) break;
                L[i] += h * env * vel * 0.08f;
                R[i] += -h * env * vel * 0.08f;
            }
        }

        // ------------------------------------------------------------------ reverb (Schroeder: 4 combs + 2 allpasses per channel)

        private static void Reverb(float[] L, float[] R, float wet)
        {
            ReverbChannel(L, wet, 0);
            ReverbChannel(R, wet, 23);
        }

        private static void ReverbChannel(float[] x, float wet, int spread)
        {
            int[] combLen = { 1557 + spread, 1617 + spread, 1491 + spread, 1422 + spread };
            int[] apLen = { 556 + spread, 441 + spread };
            var combs = new List<float[]>();
            foreach (int c in combLen) combs.Add(new float[c]);
            var cIdx = new int[4];
            var cLp = new float[4];
            var aps = new[] { new float[apLen[0]], new float[apLen[1]] };
            var aIdx = new int[2];
            const float fb = 0.82f, damp = 0.3f;
            for (int i = 0; i < x.Length; i++)
            {
                float inp = x[i] * 0.25f;
                float sum = 0;
                for (int c = 0; c < 4; c++)
                {
                    float y = combs[c][cIdx[c]];
                    cLp[c] = y * (1 - damp) + cLp[c] * damp;
                    combs[c][cIdx[c]] = inp + cLp[c] * fb;
                    cIdx[c] = (cIdx[c] + 1) % combs[c].Length;
                    sum += y;
                }
                for (int a = 0; a < 2; a++)
                {
                    float buf = aps[a][aIdx[a]];
                    float o = -sum + buf;
                    aps[a][aIdx[a]] = sum + buf * 0.5f;
                    aIdx[a] = (aIdx[a] + 1) % aps[a].Length;
                    sum = o;
                }
                x[i] = x[i] * (1 - wet * 0.5f) + sum * wet;
            }
        }
    }
}
