using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PerfectVanish
{
    /// <summary>Eight short music clips, local by default; the last living student can broadcast.</summary>
    internal static class MusicPlayer
    {
        public const int RequestFxId = 990026;
        public const int PlayFxId = 990027;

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

        public static int CurrentIndex => Mathf.Clamp(ModConfig.MusicTrack.Value, 0, Names.Length - 1);
        public static string CurrentName => Names[CurrentIndex];

        public static void Play(int index)
        {
            index = Mathf.Clamp(index, 0, Names.Length - 1);
            PlayLocal(index);

            bool canBroadcast = IsLastSurvivor(LocalUid());
            Hud.Toast(canBroadcast ? "Music: room" : "Music: local");

            if (!canBroadcast) return;

            if (NetManager.Instance.IsHost()) BroadcastTrack(index);
            else SendRequest(index);
        }

        public static void Stop()
        {
            StopLocal();
            if (!IsLastSurvivor(LocalUid())) return;

            if (NetManager.Instance.IsHost()) BroadcastTrack(-1);
            else SendRequest(-1);
        }

        public static void NextAndPlay()
        {
            int next = (CurrentIndex + 1) % Names.Length;
            ModConfig.MusicTrack.Value = next;
            Play(next);
        }

        /// <summary>Host side of a client request: only the last living student may broadcast.</summary>
        public static void HandleRequest(ulong uid, int index)
        {
            if (!NetManager.Instance.IsHost()) return;
            if (!IsLastSurvivor(uid)) return;
            BroadcastTrack(index);
        }

        /// <summary>Client side of a host broadcast.</summary>
        public static void HandlePlay(int index)
        {
            if (index >= 0) PlayLocal(index);
            else StopLocal();
        }

        private static void BroadcastTrack(int index)
        {
            if (index >= 0) PlayLocal(index);
            else StopLocal();

            try
            {
                var manager = UnitManager.Instance;
                ulong hostUid = manager != null ? manager.localPlayerUID : 0UL;
                FxManager.Instance.SpawnFxSync(PlayFxId, new Vector3(index, 0f, 0f), Vector3.zero, hostUid, null);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Music] broadcast failed: " + e.Message);
            }

            Plugin.Log.LogInfo($"[Music] broadcast index={index}");
        }

        private static void SendRequest(int index)
        {
            try
            {
                var manager = UnitManager.Instance;
                if (manager == null) return;
                FxManager.Instance.SpawnFxSync(RequestFxId, new Vector3(index, 0f, 0f), Vector3.zero,
                    manager.localPlayerUID, null);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Music] request failed: " + e.Message);
            }
        }

        private static void PlayLocal(int index)
        {
            index = Mathf.Clamp(index, 0, Names.Length - 1);
            EnsureSource();
            if (_source == null) return;

            var clip = Load(index);
            if (clip == null)
            {
                Hud.Toast("Music missing: " + Files[index]);
                return;
            }

            ModConfig.MusicTrack.Value = index;
            if (_source.clip == clip && _source.isPlaying) return;

            _source.Stop();
            _source.clip = clip;
            _source.volume = Mathf.Clamp01(ModConfig.MusicVolume.Value);
            _source.Play();
            Plugin.Log.LogInfo($"[Music] play local {index}: {Names[index]}");
        }

        private static void StopLocal()
        {
            if (_source != null) _source.Stop();
        }

        private static ulong LocalUid()
        {
            var manager = UnitManager.Instance;
            return manager != null ? manager.localPlayerUID : 0UL;
        }

        private static bool IsLastSurvivor(ulong uid)
        {
            if (uid == 0UL) return false;

            var manager = UnitManager.Instance;
            if (manager == null) return false;

            int alive = 0;
            ulong last = 0UL;
            var seen = new HashSet<ulong>();

            void Check(Unit unit)
            {
                if (unit == null || unit.IsDead) return;
                if (!unit.isPlayer) return;
                if (!seen.Add(unit.UID)) return;
                alive++;
                last = unit.UID;
            }

            if (manager.unitsDict != null)
                foreach (var unit in manager.unitsDict.Values) Check(unit);
            if (manager.playerList != null)
                foreach (var unit in manager.playerList) Check(unit);

            return alive == 1 && last == uid;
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
