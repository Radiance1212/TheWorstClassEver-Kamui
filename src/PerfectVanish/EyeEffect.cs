using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectVanish
{
    /// <summary>
    /// Sharingan bursts: a small looping eye for a normal vanish, the full grow animation for a
    /// perfect vanish. Rendered on every modded client through the game's FX sync channel.
    /// </summary>
    internal static class EyeEffect
    {
        public const int PerfectIdA = 990001; // original sound
        public const int PerfectIdB = 990003; // alternate sound
        public const int NormalId = 990002;

        public const int Tile = 320;
        public const int Columns = 6;
        public const int Rows = 6;
        public const int FrameTotal = 32;
        public const float Fps = 30f;

        /// <summary>How much of a 320px tile the eye actually fills (measured from the atlas).</summary>
        public const float EyeFill = 0.74f;

        public const float ClipLength = FrameTotal / Fps;

        private static Texture2D _atlas;
        private static AudioClip _perfectSound;
        private static AudioClip _perfectAltSound;
        private static AudioClip _normalSound;
        private static bool _atlasTried;
        private static bool _perfectTried;
        private static bool _perfectAltTried;
        private static bool _normalTried;
        private static readonly Dictionary<ulong, EyeBurst> Active = new Dictionary<ulong, EyeBurst>();

        public static Texture2D Atlas
        {
            get
            {
                if (!_atlasTried) LoadAtlas();
                return _atlas;
            }
        }

        public static void Play(Unit unit, Vector3 facingEuler)
        {
            Spawn(unit, false, facingEuler, false);
        }

        public static void PlayLocal(Unit unit)
        {
            Spawn(unit, true, Vector3.zero, false);
        }

        public static void PlayNormal(Unit unit, Vector3 facingEuler, bool allowLocal)
        {
            Spawn(unit, allowLocal, facingEuler, true);
        }

        public static void StopNormal(ulong uid)
        {
            if (Active.TryGetValue(uid, out EyeBurst burst) && burst != null && burst.IsNormal)
            {
                Active.Remove(uid);
                burst.Kill();
            }
        }

        private static void Spawn(Unit unit, bool allowLocal, Vector3 facingEuler, bool normal)
        {
            if (unit == null) return;
            if (!allowLocal && unit.isLocalPlayer) return;

            ulong uid = unit.UID;
            if (Active.TryGetValue(uid, out EyeBurst old) && old != null)
            {
                Active.Remove(uid);
                old.Kill();
            }

            var burst = EyeBurst.Create(unit, facingEuler, normal);
            if (burst != null) Active[uid] = burst;
        }

        public static void Forget(ulong uid)
        {
            Active.Remove(uid);
        }

        public static void ClearAll()
        {
            var list = new List<EyeBurst>(Active.Values);
            Active.Clear();
            foreach (var b in list)
                if (b != null) b.Kill();
        }

        public static void PlayNormalSoundAt(Vector3 position)
        {
            PlayClip(_normalSound ?? (_normalSound = LoadClip("normal.wav", ref _normalTried)), position);
        }

        public static void PlayPerfectSoundAt(Vector3 position, bool alt)
        {
            AudioClip clip;
            if (alt)
                clip = _perfectAltSound ?? (_perfectAltSound = LoadClip("perfect_alt.wav", ref _perfectAltTried));
            else
                clip = _perfectSound ?? (_perfectSound = LoadClip("sharingan.wav", ref _perfectTried));

            PlayClip(clip, position);
        }

        private static void PlayClip(AudioClip clip, Vector3 position)
        {
            if (!ModConfig.EyeSound.Value || clip == null) return;
            try
            {
                AudioSource.PlayClipAtPoint(clip, position, Mathf.Clamp01(ModConfig.EyeVolume.Value));
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] eye sound failed: " + e.Message);
            }
        }

        private static string AssetPath(string file)
        {
            return Path.Combine(Paths.PluginPath, "PerfectVanish", file);
        }

        private static void LoadAtlas()
        {
            _atlasTried = true;
            try
            {
                string path = AssetPath("sharingan_atlas.png");
                if (!File.Exists(path))
                {
                    Plugin.Log.LogWarning("[Vanish] missing " + path);
                    return;
                }

                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(File.ReadAllBytes(path)))
                {
                    Plugin.Log.LogWarning("[Vanish] atlas decode failed");
                    return;
                }

                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                _atlas = tex;
                Plugin.Log.LogInfo($"[Vanish] eye atlas loaded ({FrameTotal} frames)");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[Vanish] eye atlas load failed: " + e);
            }
        }

        private static AudioClip LoadClip(string file, ref bool tried)
        {
            tried = true;
            try
            {
                string path = AssetPath(file);
                if (!File.Exists(path)) return null;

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

                var clip = AudioClip.Create("PV_" + file, count / channels, channels, rate, false);
                clip.SetData(samples, 0);
                Plugin.Log.LogInfo($"[Vanish] sound loaded: {file} ({clip.length:F2}s)");
                return clip;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"[Vanish] sound {file} failed: " + e.Message);
                return null;
            }
        }
    }

    /// <summary>One world-space Sharingan on a unit; small looping eye or full grow animation.</summary>
    internal class EyeBurst : MonoBehaviour
    {
        private Unit _unit;
        private Canvas _canvas;
        private RawImage _image;
        private bool _normal;
        private float _start;
        private bool _dead;

        public bool IsNormal => _normal;

        public static EyeBurst Create(Unit unit, Vector3 facingEuler, bool normal)
        {
            var tex = EyeEffect.Atlas;
            if (tex == null) return null;

            var go = new GameObject("PerfectVanishEye", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 31000;

            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(EyeEffect.Tile, EyeEffect.Tile);

            var imgGo = new GameObject("Eye", typeof(RectTransform));
            imgGo.transform.SetParent(go.transform, false);
            var raw = imgGo.AddComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            raw.uvRect = new Rect(0f, (EyeEffect.Rows - 1f) / EyeEffect.Rows, 1f / EyeEffect.Columns, 1f / EyeEffect.Rows);

            var irt = raw.rectTransform;
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;

            var burst = go.AddComponent<EyeBurst>();
            burst._unit = unit;
            burst._canvas = canvas;
            burst._image = raw;
            burst._normal = normal;
            burst._start = Time.unscaledTime;

            burst.UpdateTransform();
            return burst;
        }

        private void LateUpdate()
        {
            if (_dead) return;
            if (_unit == null || _image == null)
            {
                Kill();
                return;
            }

            float t = Time.unscaledTime - _start;
            float alpha;

            if (_normal)
            {
                float dur = Mathf.Max(0.3f, ModConfig.NormalDuration.Value);
                // Stay on one small, complete frame: no small-to-big growth in the normal phase.
                SetFrame(3);

                float pulse = 0.85f + 0.15f * (0.5f + 0.5f * Mathf.Sin(t * 7f));
                alpha = Mathf.Clamp01(t / 0.08f) * pulse;
                if (t > dur - 0.25f)
                    alpha *= Mathf.Clamp01((dur - t) / 0.25f);

                if (t >= dur)
                {
                    Kill();
                    return;
                }
            }
            else
            {
                int frame = Mathf.Clamp(3 + (int)(t * 30f), 3, EyeEffect.FrameTotal - 1);
                SetFrame(frame);

                alpha = 1f;
                if (t > EyeEffect.ClipLength)
                    alpha = Mathf.Clamp01(1f - (t - EyeEffect.ClipLength) / 0.12f);

                if (alpha <= 0.001f)
                {
                    Kill();
                    return;
                }
            }

            _image.color = new Color(1f, 1f, 1f, alpha * Mathf.Clamp01(ModConfig.EyeOpacity.Value));
            UpdateTransform();
        }

        private void SetFrame(int frame)
        {
            frame = Mathf.Clamp(frame, 0, EyeEffect.FrameTotal - 1);
            int col = frame % EyeEffect.Columns;
            int row = frame / EyeEffect.Columns;
            _image.uvRect = new Rect(
                col / (float)EyeEffect.Columns,
                (EyeEffect.Rows - 1 - row) / (float)EyeEffect.Rows,
                1f / EyeEffect.Columns,
                1f / EyeEffect.Rows);
        }

        private void UpdateTransform()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cams = Camera.allCameras;
                if (cams != null && cams.Length > 0) cam = cams[0];
            }
            if (cam != null) _canvas.worldCamera = cam;
            if (_unit == null) return;

            Bounds bounds = ComputeBounds();
            float model = Mathf.Max(bounds.size.x, bounds.size.y);
            float diameter = Mathf.Max(0.25f, model * Mathf.Max(0.1f, ModConfig.EyeScale.Value));
            float quad = diameter / EyeEffect.EyeFill;

            // Behind the character's back, and always turned towards the local viewer so every
            // client sees the pattern face-on instead of edge-on.
            Vector3 back = -_unit.transform.forward;
            back.y = 0f;
            if (back.sqrMagnitude < 0.0004f) back = Vector3.back;
            back.Normalize();

            Vector3 ext = bounds.extents;
            float support = Mathf.Abs(ext.x * back.x) + Mathf.Abs(ext.y * back.y) + Mathf.Abs(ext.z * back.z);

            transform.position = bounds.center + back * (Mathf.Max(0.05f, support) + 0.05f);
            transform.localScale = Vector3.one * (quad / EyeEffect.Tile);

            if (cam != null)
            {
                Vector3 toCam = transform.position - cam.transform.position;
                if (toCam.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(toCam, Vector3.up);
            }
        }

        private Bounds ComputeBounds()
        {
            bool any = false;
            Bounds b = new Bounds(_unit.transform.position + Vector3.up, Vector3.one);

            foreach (var r in _unit.transform.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled) continue;

                if (!any)
                {
                    b = r.bounds;
                    any = true;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }

            return b;
        }

        public void Kill()
        {
            if (_dead) return;
            _dead = true;
            if (_unit != null) EyeEffect.Forget(_unit.UID);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            _dead = true;
        }
    }
}
