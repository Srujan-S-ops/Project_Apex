using System.Collections;
using System.IO;
using System.Threading.Tasks;
using Apex.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Apex.Audio
{
    /// <summary>
    /// Music for the chequered flag and the results screen.
    /// Plays the original "Apex Triumph" anthem, or a track the player supplies: drop
    /// victory.ogg / victory.wav / victory.mp3 into StreamingAssets/Music (in a build:
    /// ProjectApex_Data/StreamingAssets/Music). After the track ends the menu music takes over.
    /// </summary>
    public sealed class VictoryMusic : MonoBehaviour
    {
        private static AudioClip _anthem;          // rendered once per run
        private static Task<float[]> _rendering;

        private AudioSource _src;
        private AudioClip _custom;
        private bool _requested, _started, _handedOver;

        /// <summary>Folder the player can put their own victory track into.</summary>
        public static string CustomFolder => Path.Combine(Application.streamingAssetsPath, "Music");

        private void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.loop = false;
            _src.spatialBlend = 0f;
            _src.ignoreListenerPause = true;
            _src.priority = 0;
            if (_anthem == null && _rendering == null) _rendering = Task.Run(VictoryTheme.Render);
            StartCoroutine(LoadCustom());
        }

        /// <summary>Starts the victory music (idempotent).</summary>
        public void Play()
        {
            if (_requested) return;
            _requested = true;
            StartCoroutine(PlayWhenReady());
        }

        private IEnumerator PlayWhenReady()
        {
            var settings = GameServices.Instance.Settings;
            if (settings.musicVolume <= 0.001f) yield break;
            // the custom track has a moment to finish loading; otherwise wait for the anthem
            float wait = 0f;
            while (_custom == null && _anthem == null && wait < 8f)
            {
                if (_rendering != null && _rendering.IsCompleted) BuildAnthem();
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            var clip = _custom != null ? _custom : _anthem;
            if (clip == null) yield break;
            _src.clip = clip;
            _src.volume = 0f;
            _src.Play();
            _started = true;
            float target = Mathf.Clamp01(settings.musicVolume) * 0.85f;
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                _src.volume = Mathf.Lerp(0f, target, t / 0.6f);
                yield return null;
            }
            _src.volume = target;
        }

        private void Update()
        {
            if (_anthem == null && _rendering != null && _rendering.IsCompleted) BuildAnthem();
            // when the track ends, the menu loop keeps the results screen company
            if (_started && !_handedOver && !_src.isPlaying && !AudioListener.pause)
            {
                _handedOver = true;
                UI.MenuMusic.Play();
            }
        }

        private static void BuildAnthem()
        {
            if (_rendering.IsFaulted)
            {
                Debug.LogWarning("[VictoryMusic] anthem synthesis failed: " + _rendering.Exception?.GetBaseException().Message);
                _rendering = null;
                return;
            }
            float[] data = _rendering.Result;
            _rendering = null;
            _anthem = AudioClip.Create("ApexTriumph", data.Length / 2, 2, VictoryTheme.SampleRate, false);
            _anthem.SetData(data, 0);
        }

        private IEnumerator LoadCustom()
        {
            string dir = CustomFolder;
            if (!Directory.Exists(dir)) yield break;
            foreach (var (ext, type) in new[] { (".ogg", AudioType.OGGVORBIS), (".wav", AudioType.WAV), (".mp3", AudioType.MPEG) })
            {
                string file = Path.Combine(dir, "victory" + ext);
                if (!File.Exists(file)) continue;
                using (var req = UnityWebRequestMultimedia.GetAudioClip("file:///" + file.Replace('\\', '/'), type))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        _custom = DownloadHandlerAudioClip.GetContent(req);
                        if (_custom != null) _custom.name = "victory" + ext;
                        Debug.Log("[VictoryMusic] using custom track " + file);
                    }
                    else Debug.LogWarning("[VictoryMusic] could not load " + file + ": " + req.error);
                }
                yield break;
            }
        }
    }
}
