using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    /// <summary>
    /// Tüm sesler kodla sentezlenir (dosya yok). Ortam uğultusu "müzik" kanalında döngüde çalar.
    /// Ses seviyeleri: genel = AudioListener.volume, müzik ve efekt = kaynak sesleri.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const int SR = 44100;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        // müzik: keşif ve boss parçaları, aralarında yumuşak geçiş
        AudioSource explore, boss;
        float bossMix, bossTarget, fadeIn;
        float[] exploreData, bossData;
        System.Threading.Tasks.Task musicJob;
        bool musicReady, musicFailed;

        public static Sfx I { get; private set; }

        void Awake()
        {
            I = this;
            for (int i = 0; i < 10; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool.Add(s);
            }
            explore = gameObject.AddComponent<AudioSource>();
            boss = gameObject.AddComponent<AudioSource>();
            explore.loop = boss.loop = true;
            explore.playOnAwake = boss.playOnAwake = false;
            // müzik arka planda üretilir; açılış takılmasın
            musicJob = System.Threading.Tasks.Task.Run(() =>
            {
                exploreData = Music.Explore();
                bossData = Music.Boss();
            });
            Build();
            Settings.Changed += ApplyVolumes;
        }

        void OnDestroy() { Settings.Changed -= ApplyVolumes; }

        void Update()
        {
            if (!musicReady && !musicFailed && musicJob != null && musicJob.IsCompleted)
            {
                if (musicJob.IsFaulted) { musicFailed = true; Debug.LogException(musicJob.Exception); }
                else
                {
                    explore.clip = MakeClip("explore", exploreData);
                    boss.clip = MakeClip("boss", bossData);
                    exploreData = bossData = null;
                    explore.Play();
                    if (bossTarget > 0f) boss.Play();
                    musicReady = true;
                }
            }
            float dt = Time.unscaledDeltaTime;
            fadeIn = Mathf.MoveTowards(fadeIn, musicReady ? 1f : 0f, dt * 0.4f);
            bossMix = Mathf.MoveTowards(bossMix, bossTarget, dt * (bossTarget > bossMix ? 1.2f : 0.5f));
            ApplyVolumes();
            if (musicReady && bossMix <= 0f && boss.isPlaying) boss.Stop();
        }

        void ApplyVolumes()
        {
            if (!explore) return;
            explore.volume = Settings.Music * fadeIn * (1f - bossMix);
            boss.volume = Settings.Music * fadeIn * bossMix;
        }

        static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Music.SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Boss savaşı başlayınca boss müziğine geç, bitince keşif müziğine dön.</summary>
        public void SetTension(bool on)
        {
            bossTarget = on ? 1f : 0f;
            if (on && musicReady && !boss.isPlaying) { boss.time = 0; boss.Play(); }
        }

        public void Play(string name, float vol = 1f)
        {
            if (!clips.TryGetValue(name, out var clip)) return;
            AudioSource src = null;
            foreach (var s in pool) if (!s.isPlaying) { src = s; break; }
            if (src == null) src = pool[0];
            src.clip = clip;
            src.volume = Settings.Sfx * vol;
            src.pitch = Random.Range(0.95f, 1.05f);
            src.Play();
        }

        // ---------- sentez ----------
        static float[] Buf(float dur) => new float[Mathf.CeilToInt(SR * dur)];

        static void Tone(float[] o, string type, float f0, float f1, float dur, float vol)
        {
            double ph = 0;
            int n = Mathf.Min(o.Length, Mathf.CeilToInt(SR * dur));
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float f = f0 * Mathf.Pow(f1 / f0, t / dur);
                ph += f / SR;
                float p = (float)(ph - System.Math.Floor(ph));
                float w;
                switch (type)
                {
                    case "square": w = p < 0.5f ? 1f : -1f; break;
                    case "saw": w = 2f * p - 1f; break;
                    case "tri": w = 1f - 4f * Mathf.Abs(p - 0.5f); break;
                    default: w = Mathf.Sin(p * Mathf.PI * 2f); break;
                }
                float env = vol * Mathf.Pow(0.0001f / vol, t / dur);
                o[i] += w * env;
            }
        }

        static void Noise(float[] o, float dur, float vol, float freq, float q = 1f)
        {
            int n = Mathf.Min(o.Length, Mathf.CeilToInt(SR * dur));
            float w0 = 2f * Mathf.PI * freq / SR, alpha = Mathf.Sin(w0) / (2f * q);
            float a0 = 1f + alpha, a1 = -2f * Mathf.Cos(w0), a2 = 1f - alpha;
            float b0 = alpha, b2 = -alpha;
            float x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            var rng = new System.Random(n);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float x = (float)(rng.NextDouble() * 2 - 1);
                float y = (b0 * x + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                float env = vol * Mathf.Pow(0.0001f / vol, t / dur);
                o[i] += y * env * 3f;
            }
        }

        void Add(string name, float dur, System.Action<float[]> gen)
        {
            var d = Buf(dur);
            gen(d);
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
            var clip = AudioClip.Create(name, d.Length, 1, SR, false);
            clip.SetData(d, 0);
            clips[name] = clip;
        }

        void Build()
        {
            Add("jump", 0.14f, d => Tone(d, "square", 220, 440, 0.12f, 0.15f));
            Add("land", 0.1f, d => Noise(d, 0.08f, 0.4f, 300));
            Add("swing", 0.12f, d => { Noise(d, 0.1f, 0.5f, 4800, 1.5f); Tone(d, "tri", 2600, 1300, 0.09f, 0.1f); });
            Add("hit", 0.14f, d => { Tone(d, "square", 180, 60, 0.12f, 0.3f); Noise(d, 0.1f, 0.6f, 900); });
            Add("kill", 0.32f, d => { Tone(d, "saw", 300, 50, 0.3f, 0.3f); Noise(d, 0.25f, 0.6f, 600); });
            Add("hurt", 0.42f, d => { Tone(d, "saw", 400, 60, 0.4f, 0.45f); Noise(d, 0.3f, 0.8f, 400); });
            Add("dash", 0.2f, d => { Noise(d, 0.18f, 0.6f, 1200, 0.5f); Tone(d, "tri", 200, 700, 0.15f, 0.12f); });
            Add("spark", 0.1f, d => Tone(d, "sine", 1300, 1800, 0.08f, 0.12f));
            Add("pickup", 0.62f, d => { Tone(d, "sine", 523, 1046, 0.5f, 0.3f); Tone(d, "tri", 784, 1568, 0.6f, 0.15f); });
            Add("rest", 1.02f, d => { Tone(d, "sine", 392, 392.1f, 0.8f, 0.25f); Tone(d, "sine", 587, 587.1f, 1.0f, 0.18f); });
            Add("pogo", 0.1f, d => Tone(d, "square", 300, 600, 0.08f, 0.15f));
            Add("roar", 1.2f, d => { Tone(d, "saw", 90, 45, 1.1f, 0.5f); Noise(d, 1.0f, 0.7f, 250, 0.7f); });
            Add("slam", 0.5f, d => { Tone(d, "sine", 80, 35, 0.45f, 0.8f); Noise(d, 0.35f, 0.9f, 200); });
            Add("ui", 0.06f, d => Tone(d, "tri", 900, 1200, 0.05f, 0.12f));
            Add("heal", 0.7f, d => { Tone(d, "sine", 440, 880, 0.6f, 0.25f); Tone(d, "tri", 660, 1320, 0.5f, 0.1f); });
            Add("cast", 0.35f, d => { Noise(d, 0.3f, 0.7f, 1500, 0.6f); Tone(d, "saw", 300, 900, 0.25f, 0.12f); });
            Add("flap", 0.2f, d => { Noise(d, 0.15f, 0.5f, 700, 0.8f); Tone(d, "sine", 260, 520, 0.12f, 0.08f); });
            Add("break", 0.6f, d => { Noise(d, 0.5f, 0.9f, 350, 0.6f); Tone(d, "sine", 90, 40, 0.4f, 0.4f); });
            Add("crumble", 0.45f, d => { Noise(d, 0.4f, 0.5f, 500, 0.7f); Noise(d, 0.2f, 0.3f, 1800, 1.2f); });
            Add("spit", 0.25f, d => { Noise(d, 0.12f, 0.5f, 1200, 1.5f); Tone(d, "sine", 400, 200, 0.15f, 0.12f); });
            Add("spike", 0.3f, d => { Noise(d, 0.25f, 0.8f, 600, 0.8f); Tone(d, "saw", 160, 60, 0.2f, 0.15f); });
            Add("clang", 0.25f, d => { Tone(d, "square", 1400, 1300, 0.2f, 0.18f); Tone(d, "tri", 2300, 2200, 0.15f, 0.12f); Noise(d, 0.06f, 0.6f, 5000, 2f); });
        }

    }
}
