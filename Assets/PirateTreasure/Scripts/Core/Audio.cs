using System.Collections.Generic;
using UnityEngine;

namespace PirateTreasure
{
    public enum Sfx { Slash, Gun, Hit, EnemyHit, EnemySlash, Hurt, Die, EnemyDie, BossDie, Coin, Potion, Reward, Treasure, Door, Locked, Roll, Spikes, Fall, Checkpoint, Click, Ambush, Roar, Victory, GameOver, LevelClear }
    public enum Music { None, Menu, Island, Cave, Fort, Skull }

    // Âm thanh tự tạo bằng code (không cần file âm thanh). Âm lượng theo Settings.
    public class Audio : MonoBehaviour
    {
        static Audio inst;
        const int Rate = 22050;
        AudioSource sfxSrc, musicSrc;
        readonly Dictionary<Sfx, AudioClip> sfx = new Dictionary<Sfx, AudioClip>();
        readonly Dictionary<Music, AudioClip> music = new Dictionary<Music, AudioClip>();
        Music currentMusic = Music.None;
        readonly Dictionary<Sfx, float> lastPlay = new Dictionary<Sfx, float>();

        public static void Create(GameObject host)
        {
            inst = host.AddComponent<Audio>();
            inst.sfxSrc = host.AddComponent<AudioSource>();
            inst.musicSrc = host.AddComponent<AudioSource>(); inst.musicSrc.loop = true;
            if (Object.FindAnyObjectByType<AudioListener>() == null) host.AddComponent<AudioListener>();
            inst.ApplyVolume();
        }

        public static void ApplySettings() { if (inst != null) inst.ApplyVolume(); }
        void ApplyVolume() { musicSrc.volume = Session.Settings.music * 0.45f; sfxSrc.volume = 1f; }

        public static void Play(Sfx s)
        {
            if (inst == null) return;
            if (inst.lastPlay.TryGetValue(s, out var t) && Time.unscaledTime - t < 0.05f) return;
            inst.lastPlay[s] = Time.unscaledTime;
            if (!inst.sfx.TryGetValue(s, out var c)) { c = Make(s); inst.sfx[s] = c; }
            inst.sfxSrc.PlayOneShot(c, Session.Settings.sfx * 0.7f);
        }

        public static void PlayMusic(Music m)
        {
            if (inst == null || inst.currentMusic == m) return;
            inst.currentMusic = m;
            if (m == Music.None) { inst.musicSrc.Stop(); return; }
            if (!inst.music.TryGetValue(m, out var c)) { c = MakeMusic(m); inst.music[m] = c; }
            inst.musicSrc.clip = c; inst.musicSrc.Play();
        }

        // ---------- tổng hợp âm thanh ----------
        static float Square(float ph) => (ph % 1f) < 0.5f ? 1f : -1f;
        static float Tri(float ph) { float x = ph % 1f; return 4f * Mathf.Abs(x - 0.5f) - 1f; }
        static float Noise() => Random.value * 2f - 1f;

        static AudioClip Clip(string name, float[] d) { var c = AudioClip.Create(name, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }

        // quét tần số f0 → f1 trong thời gian dur, dạng sóng w (0 vuông, 1 tam giác, 2 nhiễu)
        static float[] Sweep(float dur, float f0, float f1, int wave, float vol = 0.5f, float decay = 3f)
        {
            int n = (int)(dur * Rate); var d = new float[n]; float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n; float f = Mathf.Lerp(f0, f1, k); ph += f / Rate;
                float s = wave == 0 ? Square(ph) * 0.6f : wave == 1 ? Tri(ph) : Noise();
                d[i] = s * vol * Mathf.Exp(-decay * k) * Mathf.Min(1f, i / 60f);
            }
            return d;
        }

        static float[] Notes(float[] freqs, float each, int wave, float vol = 0.4f)
        {
            int per = (int)(each * Rate); var d = new float[per * freqs.Length];
            for (int n = 0; n < freqs.Length; n++)
            {
                float ph = 0;
                for (int i = 0; i < per; i++)
                {
                    ph += freqs[n] / Rate; float k = i / (float)per;
                    d[n * per + i] = (wave == 0 ? Square(ph) * 0.6f : Tri(ph)) * vol * (1f - k * 0.7f) * Mathf.Min(1f, i / 40f);
                }
            }
            return d;
        }

        static float[] Mix(float[] a, float[] b)
        {
            var d = new float[Mathf.Max(a.Length, b.Length)];
            for (int i = 0; i < d.Length; i++) d[i] = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] : 0);
            return d;
        }

        static AudioClip Make(Sfx s)
        {
            switch (s)
            {
                case Sfx.Slash: return Clip("slash", Sweep(0.14f, 2200, 400, 2, 0.35f, 4));
                case Sfx.EnemySlash: return Clip("eslash", Sweep(0.16f, 1500, 300, 2, 0.3f, 4));
                case Sfx.Gun: return Clip("gun", Mix(Sweep(0.22f, 900, 60, 2, 0.6f, 6), Sweep(0.12f, 220, 60, 0, 0.4f, 5)));
                case Sfx.Hit: return Clip("hit", Sweep(0.1f, 300, 80, 0, 0.45f, 5));
                case Sfx.EnemyHit: return Clip("ehit", Sweep(0.08f, 500, 150, 0, 0.3f, 5));
                case Sfx.Hurt: return Clip("hurt", Sweep(0.25f, 420, 120, 0, 0.4f, 3));
                case Sfx.Die: return Clip("die", Notes(new[] { 392f, 311f, 262f, 196f }, 0.16f, 0, 0.35f));
                case Sfx.EnemyDie: return Clip("edie", Sweep(0.3f, 300, 60, 0, 0.35f, 3));
                case Sfx.BossDie: return Clip("bdie", Mix(Sweep(1.2f, 200, 30, 2, 0.6f, 2), Notes(new[] { 220f, 175f, 147f, 110f }, 0.3f, 0, 0.3f)));
                case Sfx.Coin: return Clip("coin", Notes(new[] { 988f, 1319f }, 0.07f, 0, 0.3f));
                case Sfx.Potion: return Clip("potion", Notes(new[] { 523f, 659f, 784f, 1047f }, 0.06f, 1, 0.5f));
                case Sfx.Reward: return Clip("reward", Notes(new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.08f, 0, 0.3f));
                case Sfx.Treasure: return Clip("treasure", Notes(new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f, 1568f }, 0.11f, 0, 0.32f));
                case Sfx.Door: return Clip("door", Mix(Sweep(0.6f, 120, 60, 0, 0.35f, 1.5f), Sweep(0.6f, 800, 200, 2, 0.15f, 2)));
                case Sfx.Locked: return Clip("locked", Notes(new[] { 196f, 165f }, 0.1f, 0, 0.35f));
                case Sfx.Roll: return Clip("roll", Sweep(0.2f, 600, 150, 2, 0.25f, 3));
                case Sfx.Spikes: return Clip("spikes", Sweep(0.08f, 3000, 2000, 2, 0.15f, 6));
                case Sfx.Fall: return Clip("fall", Sweep(0.8f, 800, 80, 1, 0.5f, 1.5f));
                case Sfx.Checkpoint: return Clip("checkpoint", Notes(new[] { 659f, 784f, 988f }, 0.09f, 1, 0.5f));
                case Sfx.Click: return Clip("click", Sweep(0.04f, 1200, 900, 0, 0.25f, 5));
                case Sfx.Ambush: return Clip("ambush", Notes(new[] { 147f, 156f, 147f, 156f }, 0.12f, 0, 0.35f));
                case Sfx.Roar: return Clip("roar", Mix(Sweep(0.9f, 160, 60, 0, 0.45f, 1.5f), Sweep(0.9f, 500, 100, 2, 0.3f, 1.5f)));
                case Sfx.Victory: return Clip("victory", Notes(new[] { 523f, 523f, 659f, 784f, 659f, 784f, 1047f, 1047f }, 0.16f, 0, 0.32f));
                case Sfx.GameOver: return Clip("gameover", Notes(new[] { 392f, 370f, 349f, 330f, 262f }, 0.3f, 1, 0.5f));
                case Sfx.LevelClear: return Clip("clear", Notes(new[] { 392f, 523f, 659f, 784f, 1047f }, 0.12f, 0, 0.32f));
            }
            return Clip("empty", new float[100]);
        }

        // nhạc nền 8-bit lặp lại theo hợp âm thứ (giai điệu cướp biển)
        static AudioClip MakeMusic(Music m)
        {
            float bpm; int[] melody; int[] bass; float root; int lead;
            switch (m)
            {
                case Music.Cave: bpm = 84; root = 146.8f; lead = 1;
                    melody = new[] { 0, -1, 3, -1, 2, 0, -1, -1, 5, -1, 3, 2, 0, -1, -2, -1 }; bass = new[] { 0, 0, -4, -4, -2, -2, -5, -5 }; break;
                case Music.Fort: bpm = 118; root = 174.6f; lead = 0;
                    melody = new[] { 0, 0, 3, 5, 7, 5, 3, 0, 2, 2, 5, 7, 8, 7, 5, 3 }; bass = new[] { 0, 0, 3, 3, -2, -2, -4, -4 }; break;
                case Music.Skull: bpm = 132; root = 130.8f; lead = 0;
                    melody = new[] { 0, 1, 0, -1, 0, 3, 1, 0, 6, 5, 3, 1, 0, -1, 0, -1 }; bass = new[] { 0, 0, 1, 1, -2, -2, 0, 0 }; break;
                case Music.Menu: bpm = 100; root = 196f; lead = 1;
                    melody = new[] { 0, 3, 7, 3, 5, 3, 2, -1, 0, 3, 7, 10, 8, 7, 5, -1 }; bass = new[] { 0, 0, -4, -4, -2, -2, -5, -5 }; break;
                default: bpm = 112; root = 220f; lead = 0;
                    melody = new[] { 0, -1, 3, 5, 7, -1, 5, 3, 2, 3, 5, -1, 3, 2, 0, -1 }; bass = new[] { 0, 0, 5, 5, 3, 3, -2, -2 }; break;
            }
            float step = 60f / bpm / 2f;          // nốt móc đơn
            int bars = 4, stepsPerBar = 16;
            int total = (int)(step * stepsPerBar * bars * Rate);
            var d = new float[total];
            System.Func<int, float> freq = semi => root * Mathf.Pow(2f, semi / 12f);
            int sps = (int)(step * Rate);
            for (int bar = 0; bar < bars; bar++)
                for (int s = 0; s < stepsPerBar; s++)
                {
                    int idx = (bar * stepsPerBar + s) * sps;
                    int note = melody[s];
                    int shift = bar == 1 ? 3 : bar == 2 ? -2 : 0;
                    float ph = 0, bph = 0;
                    int bnote = bass[(s / 2) % bass.Length] + (bar == 1 ? 3 : bar == 2 ? -2 : 0) - 12;
                    for (int i = 0; i < sps && idx + i < total; i++)
                    {
                        float k = i / (float)sps;
                        float v = 0;
                        if (note != -1) { ph += freq(note + shift) / Rate; v += (lead == 0 ? Square(ph) * 0.5f : Tri(ph)) * 0.16f * (1f - k * 0.6f); }
                        bph += freq(bnote) / Rate; v += Tri(bph) * 0.22f;
                        if (s % 4 == 0 && i < sps / 3) v += Noise() * 0.05f * (1f - i / (sps / 3f));   // trống nhẹ
                        d[idx + i] = v;
                    }
                }
            return Clip("music_" + m, d);
        }
    }
}
