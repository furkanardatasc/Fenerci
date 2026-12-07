using System;

namespace Fenerci
{
    /// <summary>
    /// Arka plan müziği, tamamen kodla sentezlenir (ses dosyası yok, telif derdi yok).
    /// Saf matematik: Unity API'si kullanmaz, bu yüzden arka plan iş parçacığında üretilebilir.
    /// Bütün parçalar döngüye sarılarak yazılır (indeks mod uzunluk), böylece döngü dikişsizdir.
    ///
    /// Keşif teması "Solgun Derinlik": Re minör, ~32 sn. Akor bulutları, bas uğultusu,
    /// uzak çanlar, su damlaları ve yankı.
    /// Boss teması: 112 BPM, ~17 sn. Davul, ısrarcı bas ostinatosu, gerilim akoru, metal parıltılar.
    /// </summary>
    public static class Music
    {
        public const int SR = 22050;
        const double TAU = Math.PI * 2;

        static double Hz(double midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);
        static int Wrap(int i, int n) => ((i % n) + n) % n;

        // ---------- enstrümanlar ----------

        /// <summary>Yumuşak akor: her nota 3 hafif akortsuz osilatör (sinüs + üçgen), yükselip alçalan zarf.</summary>
        static void Pad(float[] o, int[] notes, double start, double len, double fade, float amp, int bassNote = -1)
        {
            int n = o.Length;
            int s0 = (int)((start - fade) * SR), s1 = (int)((start + len + fade) * SR);
            double total = s1 - s0;
            double[] det = { -0.0035, 0.0, 0.004 };
            foreach (int note in notes)
            {
                foreach (double d in det)
                {
                    double inc = Hz(note) * (1 + d) / SR, ph = (note * 0.37 + d * 100) % 1.0;
                    if (ph < 0) ph += 1;
                    for (int i = s0; i < s1; i++)
                    {
                        double env = 0.5 - 0.5 * Math.Cos(TAU * (i - s0) / total);
                        ph += inc; if (ph >= 1) ph -= 1;
                        double w = 0.65 * Math.Sin(TAU * ph) + 0.35 * (1 - 4 * Math.Abs(ph - 0.5));
                        o[Wrap(i, n)] += (float)(w * env * amp);
                    }
                }
            }
            if (bassNote >= 0)
            {
                double inc = Hz(bassNote) / SR, ph = 0;
                for (int i = s0; i < s1; i++)
                {
                    double env = 0.5 - 0.5 * Math.Cos(TAU * (i - s0) / total);
                    ph += inc; if (ph >= 1) ph -= 1;
                    o[Wrap(i, n)] += (float)(Math.Sin(TAU * ph) * env * amp * 2.2);
                }
            }
        }

        static readonly double[] BellRatio = { 1, 2.0, 2.76, 5.4 }, BellAmp = { 1, 0.4, 0.25, 0.1 }, BellDecay = { 3.0, 2.0, 1.2, 0.6 };

        /// <summary>Uzak çan: uyumsuz kısmi tonlar, yavaş sönüm.</summary>
        static void Bell(float[] o, double at, double midi, float amp)
        {
            int n = o.Length, s0 = (int)(at * SR), len = (int)(4.0 * SR);
            double f = Hz(midi);
            for (int k = 0; k < BellRatio.Length; k++)
            {
                double inc = f * BellRatio[k] / SR;
                if (inc > 0.45) continue;
                double ph = 0;
                for (int i = 0; i < len; i++)
                {
                    double t = i / (double)SR;
                    ph += inc; if (ph >= 1) ph -= 1;
                    double e = Math.Exp(-t * 3.0 / BellDecay[k]) * Math.Min(1.0, t / 0.005);
                    o[Wrap(s0 + i, n)] += (float)(Math.Sin(TAU * ph) * BellAmp[k] * e * amp);
                }
            }
        }

        /// <summary>Su damlası: hızla alçalan kısa bir ton.</summary>
        static void Drip(float[] o, double at, float amp)
        {
            int n = o.Length, s0 = (int)(at * SR), len = (int)(0.12 * SR);
            double ph = 0;
            for (int i = 0; i < len; i++)
            {
                double t = i / (double)SR;
                double f = 2000 * Math.Pow(700.0 / 2000.0, t / 0.08);
                ph += f / SR; if (ph >= 1) ph -= 1;
                o[Wrap(s0 + i, n)] += (float)(Math.Sin(TAU * ph) * Math.Exp(-t * 40) * amp);
            }
        }

        /// <summary>Bant sınırlı testere (ilk birkaç harmonik), çabuk sönen telli ses.</summary>
        static void Pluck(float[] o, double at, double f, double decay, float amp, int harmonics = 8, double attack = 0.003)
        {
            int n = o.Length, s0 = (int)(at * SR), len = (int)(decay * 5 * SR);
            for (int k = 1; k <= harmonics; k++)
            {
                double inc = f * k / SR;
                if (inc > 0.45) break;
                double ph = 0, a = amp / k;
                for (int i = 0; i < len; i++)
                {
                    double t = i / (double)SR;
                    ph += inc; if (ph >= 1) ph -= 1;
                    double e = Math.Exp(-t / decay) * Math.Min(1.0, t / attack);
                    o[Wrap(s0 + i, n)] += (float)(Math.Sin(TAU * ph) * a * e);
                }
            }
        }

        /// <summary>Davul: hızla düşen sinüs + kısa gürültü tıkı.</summary>
        static void Kick(float[] o, double at, float amp, Random rnd)
        {
            int n = o.Length, s0 = (int)(at * SR), len = (int)(0.45 * SR);
            double ph = 0;
            for (int i = 0; i < len; i++)
            {
                double t = i / (double)SR;
                double f = 42 + (110 - 42) * Math.Exp(-t * 18);
                ph += f / SR; if (ph >= 1) ph -= 1;
                double v = Math.Sin(TAU * ph) * Math.Exp(-t * 9);
                if (t < 0.012) v += (rnd.NextDouble() * 2 - 1) * 0.3 * (1 - t / 0.012);
                o[Wrap(s0 + i, n)] += (float)(v * amp);
            }
        }

        // ---------- işlemler ----------

        /// <summary>Döngüye sarılı geri beslemeli yankı (birkaç geçişte oturur, dikişsiz).</summary>
        static void Delay(float[] x, double sec, float fb, float mix)
        {
            int n = x.Length, D = (int)(sec * SR);
            var y = new float[n];
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < n; i++) { int j = Wrap(i - D, n); y[i] = x[j] + fb * y[j]; }
            for (int i = 0; i < n; i++) x[i] += mix * y[i];
        }

        /// <summary>Tek kutuplu alçak geçiren filtre, döngüye sarılı.</summary>
        static void LowPass(float[] x, double cutoff)
        {
            int n = x.Length;
            float k = (float)(1 - Math.Exp(-TAU * cutoff / SR)), s = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++) { s += (x[i] - s) * k; if (pass == 1) x[i] = s; }
        }

        static void Normalize(float[] x, float peak)
        {
            float m = 1e-6f;
            foreach (var v in x) m = Math.Max(m, Math.Abs(v));
            float g = peak / m;
            for (int i = 0; i < x.Length; i++) x[i] *= g;
        }

        // ---------- parçalar ----------

        public static float[] Explore()
        {
            const double bar = 8.0;
            int n = (int)(SR * bar * 4);
            var o = new float[n];
            var rnd = new Random(7);

            // Dm(add9) → B♭maj7 → Gm9 → Asus4
            int[][] chords =
            {
                new[] { 50, 57, 62, 64, 65 },
                new[] { 46, 53, 57, 62 },
                new[] { 43, 50, 57, 58 },
                new[] { 45, 52, 57, 62 },
            };
            int[] bass = { 38, 34, 31, 33 };
            for (int c = 0; c < 4; c++) Pad(o, chords[c], c * bar, bar, 2.5, 0.016f, bass[c]);
            LowPass(o, 1400);

            // uzak çanlar (Re minör pentatonik)
            int[] pent = { 74, 77, 79, 81, 84, 86 };
            for (double t = 0.8; t < bar * 4; t += 1.7 + rnd.NextDouble() * 2.8)
            {
                Bell(o, t, pent[rnd.Next(pent.Length)], 0.05f);
                if (rnd.NextDouble() < 0.3) Bell(o, t + 0.2, pent[rnd.Next(pent.Length)] - 12, 0.03f);
            }
            // su damlaları
            for (double t = 3; t < bar * 4; t += 5 + rnd.NextDouble() * 5)
            {
                Drip(o, t, 0.03f);
                Drip(o, t + 0.37, 0.012f);
            }

            Delay(o, 0.62, 0.45f, 0.45f);
            Delay(o, 0.91, 0.3f, 0.3f);
            Normalize(o, 0.6f);
            return o;
        }

        public static float[] Boss()
        {
            double beat = 60.0 / 112.0;
            const int beats = 32; // 8 ölçü
            double L = beat * beats;
            int n = (int)(SR * L);
            var o = new float[n];
            var rnd = new Random(13);

            // gerilim akoru: D – A – E♭ – F (küçük ikili sürtünmesi). İki yarı pencere üst üste: sabit ses, dikişsiz döngü.
            int[] tension = { 50, 57, 63, 65 };
            Pad(o, tension, 0, L / 2, L / 4, 0.012f);
            Pad(o, tension, L / 2, L / 2, L / 4, 0.012f);

            // bas ostinatosu (sekizlik)
            int[] pat = { 0, 0, 12, 0, 1, 0, 12, 0, 0, 0, 12, 0, 3, 1, 0, -2 };
            for (int e = 0; e < beats * 2; e++)
                Pluck(o, e * beat / 2, Hz(38 + pat[e % 16]), 0.09, 0.11f);

            // ölçü başı vuruşları (D2 + A2, bakır benzeri)
            for (int b = 0; b < 8; b++)
            {
                Pluck(o, b * 4 * beat, Hz(38), 0.5, 0.07f, 10, 0.04);
                Pluck(o, b * 4 * beat, Hz(45), 0.5, 0.05f, 10, 0.04);
            }

            // davul
            for (int b = 0; b < beats; b++)
            {
                int inBar = b % 4, bar = b / 4;
                bool hit = inBar == 0 || inBar == 2 || bar >= 7;
                if (hit) Kick(o, b * beat, 0.55f, rnd);
                if (bar % 2 == 1 && inBar == 3) Kick(o, (b + 0.5) * beat, 0.4f, rnd);
            }

            // metal parıltılar
            for (int b = 0; b < 8; b += 2) Bell(o, (b * 4 + 3) * beat, rnd.NextDouble() < 0.5 ? 86 : 87, 0.025f);

            Delay(o, beat * 0.75, 0.3f, 0.25f);
            Normalize(o, 0.7f);
            return o;
        }
    }
}
