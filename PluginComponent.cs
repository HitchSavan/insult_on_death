using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DeathInsult
{
    public class DeathInsultComponent : MonoBehaviour
    {
        private static DeathInsultComponent _instance;
        public DeathInsultComponent(IntPtr pointer) : base(pointer)
        {
            _instance = this;
            Play();
        }
        public event Action OnVideoFinished;

        private GameObject canvasObj;
        private VideoPlayer videoPlayer;
        private AudioSource audioSource;
        private RenderTexture renderTexture;
        private RawImage rawImage;

        private float previousTimeScale = 1f;
        private bool isPlaying = false;

        static string Asset(string name) => Path.Combine(DeathScreenPlugin.ModDirectory, name);

        public static void Play(Action onFinished = null)
        {
            if (_instance == null)
            {
                DeathScreenPlugin.LogSource.LogDebug($"no instance");
                var go = new GameObject("SPT_FullscreenVideoRunner");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<DeathInsultComponent>();
            }
            if (onFinished != null)
            {
                void handler()
                {
                    _instance.OnVideoFinished -= handler;
                    onFinished();
                }
                _instance.OnVideoFinished += handler;
            }

            _instance.PlayVideo();
        }

        private void PlayVideo()
        {
            DeathScreenPlugin.LogSource.LogDebug("Loading config");
            if (!DeathScreenPlugin.configIsEnabled.Value)
            {
                DeathScreenPlugin.LogSource.LogDebug("mod is disabled, skipping");
                return;
            }
            var random = new System.Random();

            DirectoryInfo d = new(Asset("videos"));
            List<FileInfo> videoFiles = [.. d.GetFiles("*.mp4")];

            if (videoFiles.Count == 0)
            {
                DeathScreenPlugin.LogSource.LogDebug("video folder is empty, skipping");
                return;
            }

            int index = random.Next(videoFiles.Count);
            string videoFilePath = videoFiles[index].FullName;

            DeathScreenPlugin.LogSource.LogDebug($"dll location {DeathScreenPlugin.ModDirectory}");
            DeathScreenPlugin.LogSource.LogDebug($"loading video path {videoFiles[index].Name}");
            DeathScreenPlugin.LogSource.LogDebug($"full video location {Asset(videoFiles[index].Name)}");
            if (!File.Exists(videoFilePath))
            {
                DeathScreenPlugin.LogSource.LogError($"video file not found: {videoFilePath}");
                OnVideoFinished?.Invoke();
                return;
            }

            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            canvasObj = new GameObject("FullscreenVideoCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;

            var rawImageObj = new GameObject("VideoSurface");
            rawImageObj.transform.SetParent(canvasObj.transform, false);
            rawImage = rawImageObj.AddComponent<RawImage>();

            rawImage.color = new Color(1f, 1f, 1f, 0f);

            var rect = rawImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            DeathScreenPlugin.LogSource.LogDebug("rendering texture");
            renderTexture = new RenderTexture(Screen.width, Screen.height, 0);
            rawImage.texture = renderTexture;

            DeathScreenPlugin.LogSource.LogDebug("creating audio source");
            audioSource = canvasObj.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;

            DeathScreenPlugin.LogSource.LogDebug("creating video player");
            videoPlayer = canvasObj.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;

            DeathScreenPlugin.LogSource.LogDebug("loading video player");
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = "file://" + videoFilePath;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = renderTexture;
            videoPlayer.isLooping = false;

            DeathScreenPlugin.LogSource.LogDebug("loading audio source");
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            videoPlayer.controlledAudioTrackCount = 1;
            videoPlayer.EnableAudioTrack(0, true);
            videoPlayer.SetTargetAudioSource(0, audioSource);

            DeathScreenPlugin.LogSource.LogDebug("preparing");
            videoPlayer.prepareCompleted += OnPrepared;
            videoPlayer.loopPointReached += OnEndReached;
            videoPlayer.errorReceived += OnError;

            isPlaying = true;

            videoPlayer.Prepare();
        }

        private void Update()
        {
            if (isPlaying && Input.GetKeyDown(KeyCode.Escape))
            {
                StopAndCleanup();
            }
        }

        private void OnPrepared(VideoPlayer source)
        {
            DeathScreenPlugin.LogSource.LogDebug("playing");
            source.Play();
            audioSource.Play();
            StartCoroutine(FadeInRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            float elapsed = 0f;
            Color color = rawImage.color;

            DeathScreenPlugin.LogSource.LogDebug("start coroutine");
            while (elapsed < DeathScreenPlugin.configFadeInDuration.Value && rawImage != null)
            {
                elapsed += Time.unscaledDeltaTime;
                color.a = Mathf.Clamp01(elapsed / DeathScreenPlugin.configFadeInDuration.Value);
                rawImage.color = color;
                yield return null;
            }
            DeathScreenPlugin.LogSource.LogDebug("end coroutine");

            if (rawImage != null)
            {
                color.a = 1f;
                rawImage.color = color;
            }
        }

        private void OnEndReached(VideoPlayer source)
        {
            StopAndCleanup();
        }

        private void OnError(VideoPlayer source, string message)
        {
            Debug.LogError($"error in video play: {message}");
            StopAndCleanup();
        }

        public void StopAndCleanup()
        {
            if (!isPlaying) return;
            isPlaying = false;

            StopAllCoroutines();

            Time.timeScale = previousTimeScale;

            videoPlayer?.Stop();
            videoPlayer = null;

            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
                renderTexture = null;
            }

            if (canvasObj != null)
            {
                Destroy(canvasObj);
                canvasObj = null;
            }

            OnVideoFinished?.Invoke();
        }

        private void OnDestroy()
        {
            DeathScreenPlugin.LogSource.LogDebug("destroying");
            if (isPlaying)
            {
                Time.timeScale = previousTimeScale;
            }
        }

    }
}