using System;
using System.IO;
using UnityEngine;

namespace PerfectVanish
{
    /// <summary>Eight short music clips selectable from the F10 settings page.</summary>
    internal static class MusicPlayer
    {
        public static readonly string[] Names =
        {
            "3c认证", "操作", "无限的生机", "拉拉又扯扯",
            "没有老", "心似烟火", "如果可以", "讲解使之歌"
        };

        public static readonly string[] Files =
        {
            "music_3c.wav", "music_caozuo.wav", "music_shengji.wav", "music_lala.wav",
            "music_meiyoulao.wav", "music_xinsiyanhuo.wav", "music_ruguoyi.wav", "music_jiangjie.wav"
        };

        private static readonly AudioClip[] Clips = new AudioClip[Names.Length];
        private static AudioSource _source;

        public static int CurrentIndex
        {
            get { return Mathf.Clamp(ModConfig.MusicTrack.Value, 0, Names.Length - 1); }
        }

        public static string CurrentName
        {
            get { return Names[CurrentIndex]; }
        }

        public static void NextAndPlay()
        {
            int next = (CurrentIndex + 1) % Names.Length;
            ModConfig.MusicTrack.Value = next;
            Play(next);
        }

        public static void Play(int index)
        {
            index = Mathf.Clamp(index, 0, Names.Length - 1);
            EnsureSource();
            if (_source == null) return;

            var clip = Load(index);
            if (clip == null)
            {
                Hud.Toast("Music file missing: " + Files[index]);
                return;
            }

            _source.Stop();
            _source.clip = clip;
            _source.volume = Mathf.Clamp01(ModConfig.MusicVolume.Value);
            _source.Play();
            ModConfig.MusicTrack.Value = index;
            Plugin.Log.LogInfo($"[Music] playing {index}: {Names[index]}");
        }

        public static void Stop()
        {
            if (_source != null) _source.Stop();
        }

        private static void EnsureSource()
        {
            Driver.Ensure();
            if (_source != null || Driver.Root == null) return;

            var go = new GameObject("PV_Music");
            go.transform.SetParent(Driver.Root.transform, false);
            _source = go.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
            _source.volume = Mathf.Clamp01(ModConfig.MusicVolume.Value);
        }

        private static AudioClip Load(int index)
        {
            if (Clips[index] != null) return Clips[index];

            try
            {
                string path = Path.Combine(BepInEx.Paths.PluginPath, "PerfectVanish", Files[index]);
                if (!File.Exists(path))
                {
                    Plugin.Log.LogWarning("[Music] missing " + path);
                    return null;
                }

                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length < 44) return null;

                int pos = 12;
                int channels = 1, rate = 44100, bits = 16;
                int dataOffset = -1, dataLength = 0;

                while (pos + 8 <= bytes.Length)
                {
                    string id = System.Text.Encoding.ASCII.GetString(bytes, pos, 4);
                    int size = BitConverter.ToInt32(bytes, pos + 4);

                    if (id == "fmt " && pos + 16 <= bytes.Length)
                    {
                        channels = BitConverter.ToInt16(bytes, pos + 10);
                        rate = BitConverter.ToInt32(bytes, pos + 12);
                        bits = BitConverter.ToInt16(bytes, pos + 22);
                    }
                    else if (id == "data")
                    {
                        dataOffset = pos + 8;
                        dataLength = Math.Min(size, bytes.Length - dataOffset);
                        break;
                    }

                    pos += 8 + size + (size & 1);
                }

                if (dataOffset < 0 || bits != 16 || channels < 1) return null;

                int count = dataLength / 2;
                var samples = new float[count];
                for (int i = 0; i < count; i++)
                    samples[i] = BitConverter.ToInt16(bytes, dataOffset + i * 2) / 32768f;

                var clip = AudioClip.Create("PV_Music_" + index, count / channels, channels, rate, false);
                clip.SetData(samples, 0);
                Clips[index] = clip;
                Plugin.Log.LogInfo($"[Music] loaded {Files[index]} ({clip.length:F2}s)");
                return clip;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Music] load failed: " + e.Message);
                return null;
            }
        }
    }
}
