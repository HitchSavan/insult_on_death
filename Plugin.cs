using BepInEx;
using BepInEx.Logging;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System;
using System.Collections;


namespace DeathInsult
{
    [BepInPlugin("com.hitchsavan.deathinsult", "DeathInsult", "1.0.0")]
    public class DeathScreenPlugin : BaseUnityPlugin
    {
        private static DeathScreenPlugin _instance;
        public static ManualLogSource LogSource;
        public event Action OnVideoFinished;
        [SerializeField] private float fadeInDuration = 0.5f;

        private GameObject canvasObj;
        private VideoPlayer videoPlayer;
        private AudioSource audioSource;
        private RenderTexture renderTexture;
        private RawImage rawImage;

        private float previousTimeScale = 1f;
        private bool isPlaying = false;

        [SerializeField] private string fileName = "trax_3.mp4"; // TODO: change to folder from F12 settings/single file
        static string Asset(string name) => Path.Combine(ModDirectory, name);
        public static string ModDirectory { get; private set; }

        private void Awake()
        {
            _instance = this;

            LogSource = Logger;
            LogSource.LogInfo("plugin loaded!");

            ModDirectory = Path.GetDirectoryName(Info.Location);

            new ExamplePatches.DeathScreenPatch().Enable();
        }

        public static void Play(Action onFinished = null)
        {
            if (_instance == null)
            {
                var go = new GameObject("SPT_FullscreenVideoRunner");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<DeathScreenPlugin>();
            }
            if (onFinished != null)
            {
                Action handler = null;
                handler = () =>
                {
                    _instance.OnVideoFinished -= handler;
                    onFinished();
                };
                _instance.OnVideoFinished += handler;
            }

            _instance.PlayVideo();
        }

        private void PlayVideo()
        {
            string relativeFilePath = Path.Combine("videos", fileName); // TODO: change to folder from F12 settings
            LogSource.LogDebug($"dll location {ModDirectory}");
            LogSource.LogDebug($"loading video path {relativeFilePath}");
            LogSource.LogDebug($"full video location {Asset(relativeFilePath)}");
            string videoFilePath = Asset(relativeFilePath);
            if (!File.Exists(videoFilePath))
            {
                LogSource.LogError($"video file not found: {videoFilePath}");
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

            LogSource.LogDebug("rendering texture");
            renderTexture = new RenderTexture(Screen.width, Screen.height, 0);
            rawImage.texture = renderTexture;

            LogSource.LogDebug("creating audio source");
            audioSource = canvasObj.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;

            LogSource.LogDebug("creating video player");
            videoPlayer = canvasObj.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;

            LogSource.LogDebug("loading video player");
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = "file://" + videoFilePath;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = renderTexture;
            videoPlayer.isLooping = false;

            LogSource.LogDebug("loading audio source");
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            videoPlayer.controlledAudioTrackCount = 1;
            videoPlayer.EnableAudioTrack(0, true);
            videoPlayer.SetTargetAudioSource(0, audioSource);

            LogSource.LogDebug("preparing");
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
            LogSource.LogDebug("playing");
            source.Play();
            audioSource.Play();
            StartCoroutine(FadeInRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            float elapsed = 0f;
            Color color = rawImage.color;

            while (elapsed < fadeInDuration && rawImage != null)
            {
                elapsed += Time.unscaledDeltaTime;
                color.a = Mathf.Clamp01(elapsed / fadeInDuration);
                rawImage.color = color;
                yield return null;
            }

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

            if (videoPlayer != null)
            {
                videoPlayer.Stop();
                videoPlayer = null;
            }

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
            LogSource.LogDebug("destroying");
            if (isPlaying)
            {
                Time.timeScale = previousTimeScale;
            }
        }
    }
}