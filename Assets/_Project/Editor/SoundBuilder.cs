using System;
using System.Collections.Generic;
using System.IO;
using Platformer.Core;
using UnityEditor;
using UnityEngine;

namespace Platformer.EditorTools
{
    /// <summary>
    /// Barcha ovoz effektlari va fon musiqasini kod bilan sintez qiladi (8-bit uslubida, original),
    /// WAV fayllarga yozadi va Resources/AudioManager prefabini yaratadi.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class SoundBuilder
    {
        public const string Folder = "Assets/_Project/Audio";
        public const string PrefabPath = "Assets/_Project/Resources/AudioManager.prefab";
        private const int SR = 22050;

        private enum Wave { Square, Square25, Triangle, Sine, Noise }

        private static readonly System.Random Rng = new(1234);

        public static void BuildAll()
        {
            EditorUtil.EnsureFolder(Folder);
            EditorUtil.EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));

            var sfx = new Dictionary<Sfx, float[]>
            {
                [Sfx.Jump] = Tone(0.13f, 280, 620, Wave.Square25, 0.35f),
                [Sfx.AirJump] = Mix(Tone(0.14f, 520, 1040, Wave.Square25, 0.3f), Tone(0.14f, 780, 1560, Wave.Triangle, 0.2f)),
                [Sfx.WallJump] = Tone(0.12f, 360, 720, Wave.Square, 0.28f),
                [Sfx.Land] = Lowpass(Tone(0.08f, 0, 0, Wave.Noise, 0.35f), 4),
                [Sfx.Dash] = Mix(Lowpass(Tone(0.2f, 0, 0, Wave.Noise, 0.35f, release: 1.5f), 2), Tone(0.2f, 900, 220, Wave.Triangle, 0.25f)),
                [Sfx.Coin] = Concat(Tone(0.05f, 1320, 1320, Wave.Square25, 0.25f, release: 0.2f), Tone(0.16f, 1760, 1760, Wave.Square25, 0.25f)),
                [Sfx.Hurt] = Tone(0.25f, 420, 140, Wave.Square, 0.35f, vibrato: 30f),
                [Sfx.Stomp] = Mix(Tone(0.14f, 220, 70, Wave.Square, 0.35f), Lowpass(Tone(0.1f, 0, 0, Wave.Noise, 0.3f), 3)),
                [Sfx.Spring] = Tone(0.32f, 180, 880, Wave.Triangle, 0.45f, vibrato: 18f),
                [Sfx.Checkpoint] = Arp(new[] { 72, 76, 79, 84 }, 0.075f, Wave.Square25, 0.25f, 0.2f),
                [Sfx.Heart] = Arp(new[] { 76, 80, 83, 88 }, 0.07f, Wave.Triangle, 0.4f, 0.2f),
                [Sfx.Crumble] = Lowpass(Tone(0.35f, 0, 0, Wave.Noise, 0.3f, release: 0.7f), 6),
                [Sfx.LevelComplete] = Arp(new[] { 67, 72, 76, 79, 84, 88 }, 0.09f, Wave.Square25, 0.28f, 0.45f),
                [Sfx.GameOver] = Arp(new[] { 67, 63, 60, 55 }, 0.2f, Wave.Triangle, 0.45f, 0.4f),
                [Sfx.Click] = Tone(0.035f, 1100, 1100, Wave.Square25, 0.2f),
                [Sfx.Death] = Tone(0.55f, 640, 90, Wave.Square, 0.35f, vibrato: 12f),
            };

            var clips = new AudioClip[Enum.GetValues(typeof(Sfx)).Length];
            foreach (var kv in sfx)
                clips[(int)kv.Key] = WriteClip($"sfx_{kv.Key.ToString().ToLowerInvariant()}", kv.Value);
            var music = WriteClip("music_adventure", Music(), isMusic: true);

            var go = new GameObject("AudioManager");
            var am = go.AddComponent<AudioManager>();
            EditorUtil.SetArray(am, "clips", clips);
            EditorUtil.SetRef(am, "music", music);
            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
        }

        // ---------------- Sintez ----------------

        private static float Osc(Wave w, double phase)
        {
            double p = phase - Math.Floor(phase);
            return w switch
            {
                Wave.Square => p < 0.5 ? 1f : -1f,
                Wave.Square25 => p < 0.25 ? 1f : -1f,
                Wave.Triangle => (float)(p < 0.5 ? 4 * p - 1 : 3 - 4 * p),
                Wave.Sine => (float)Math.Sin(p * Math.PI * 2),
                _ => (float)(Rng.NextDouble() * 2 - 1),
            };
        }

        private static float[] Tone(float dur, float f0, float f1, Wave w, float vol,
            float attack = 0.004f, float release = 1f, float vibrato = 0f)
        {
            int n = Mathf.Max(1, (int)(dur * SR));
            var s = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, t);
                if (vibrato > 0f) f *= 1f + 0.06f * Mathf.Sin(i / (float)SR * vibrato * Mathf.PI * 2f);
                phase += f / SR;
                float env = Mathf.Min(1f, i / (attack * SR)) * Mathf.Pow(1f - t, release);
                s[i] = Osc(w, phase) * env * vol;
            }
            return s;
        }

        private static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

        private static float[] Arp(int[] notes, float step, Wave w, float vol, float tail)
        {
            var parts = new List<float[]>();
            for (int i = 0; i < notes.Length; i++)
            {
                bool last = i == notes.Length - 1;
                float f = Midi(notes[i]);
                parts.Add(Tone(last ? step + tail : step, f, f, w, vol, release: last ? 1.2f : 0.3f));
            }
            return Concat(parts.ToArray());
        }

        private static float[] Concat(params float[][] parts)
        {
            var list = new List<float>();
            foreach (var p in parts) list.AddRange(p);
            return list.ToArray();
        }

        private static float[] Mix(params float[][] parts)
        {
            int n = 0;
            foreach (var p in parts) n = Mathf.Max(n, p.Length);
            var s = new float[n];
            foreach (var p in parts) for (int i = 0; i < p.Length; i++) s[i] += p[i];
            return s;
        }

        private static float[] Lowpass(float[] s, int passes)
        {
            for (int k = 0; k < passes; k++)
                for (int i = 1; i < s.Length; i++) s[i] = (s[i] + s[i - 1]) * 0.5f;
            return s;
        }

        /// <summary>Original 8-bit sarguzasht kuyi: 8 takt, C - Am - F - G, ~14 soniya, uzluksiz takrorlanadi.</summary>
        private static float[] Music()
        {
            const float bpm = 140f;
            float eighth = 60f / bpm / 2f;
            int total = (int)(eighth * 64 * SR);
            var s = new float[total];

            // -1 = pauza, -2 = oldingi notani cho'zish
            int[] melody =
            {
                76, 79, 84, 79, 76, -2, 74, 72,
                69, 72, 76, 81, 79, 76, 72, -1,
                77, 81, 84, 81, 79, 77, 76, 74,
                74, 79, 83, 86, 83, -2, 79, -1,
                84, 83, 79, 76, 79, -2, 84, -2,
                81, 79, 76, 72, 76, -2, 69, -2,
                77, 76, 77, 81, 84, 81, 77, 72,
                74, 76, 77, 74, 71, -2, 67, -1,
            };
            int[] bassRoots = { 48, 45, 41, 43, 48, 45, 41, 43 };
            int[][] chords = { new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 } };

            void Add(int start, float[] note)
            {
                for (int i = 0; i < note.Length && start + i < total; i++) s[start + i] += note[i];
            }

            // Melodiya
            for (int i = 0; i < melody.Length; i++)
            {
                if (melody[i] < 0) continue;
                int len = 1;
                while (i + len < melody.Length && melody[i + len] == -2) len++;
                float f = Midi(melody[i]);
                Add((int)(i * eighth * SR), Tone(eighth * len * 0.95f, f, f, Wave.Square25, 0.16f, attack: 0.005f, release: 0.6f, vibrato: len > 1 ? 5f : 0f));
            }

            // Bass (sakkizliklar, oktava almashinadi)
            for (int bar = 0; bar < 8; bar++)
                for (int e = 0; e < 8; e++)
                {
                    int note = bassRoots[bar] + (e % 2 == 1 ? 12 : 0);
                    float f = Midi(note);
                    Add((int)((bar * 8 + e) * eighth * SR), Tone(eighth * 0.9f, f, f, Wave.Triangle, 0.22f, release: 0.4f));
                }

            // Arpedjio (o'n oltiliklar, juda past ovozda)
            float sixteenth = eighth / 2f;
            for (int bar = 0; bar < 8; bar++)
            {
                var ch = chords[bar % 4];
                for (int k = 0; k < 16; k++)
                {
                    float f = Midi(ch[k % 3] + 12);
                    Add((int)((bar * 16 + k) * sixteenth * SR), Tone(sixteenth * 0.8f, f, f, Wave.Square25, 0.045f, release: 1.5f));
                }
            }

            // Barabanlar: kick 1 va 3-zarbda, hi-hat orada
            for (int beat = 0; beat < 32; beat++)
            {
                int pos = (int)(beat * 2 * eighth * SR);
                if (beat % 2 == 0) Add(pos, Tone(0.12f, 150, 40, Wave.Sine, 0.45f, release: 2f));
                else Add(pos, Lowpass(Tone(0.09f, 0, 0, Wave.Noise, 0.18f, release: 2f), 1));
                Add(pos + (int)(eighth * SR), Tone(0.03f, 0, 0, Wave.Noise, 0.06f, release: 3f));
            }

            // Chegaralash
            for (int i = 0; i < total; i++) s[i] = (float)Math.Tanh(s[i] * 1.2f);
            return s;
        }

        // ---------------- WAV ----------------

        private static AudioClip WriteClip(string name, float[] samples, bool isMusic = false)
        {
            string path = $"{Folder}/{name}.wav";
            using (var fs = new FileStream(path, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                int dataLen = samples.Length * 2;
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataLen);
                bw.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(SR);
                bw.Write(SR * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(dataLen);
                foreach (float v in samples) bw.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32000f));
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            if (isMusic && AssetImporter.GetAtPath(path) is AudioImporter ai)
            {
                var settings = ai.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.6f;
                ai.defaultSampleSettings = settings;
                ai.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
