using System;
using System.Collections.Generic;
using IPLLegends.Rules;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Optional Android on-device TTS bridge. It never uses a network voice and safely
    /// leaves the existing text commentary available when no embedded voice is installed.
    /// </summary>
    public sealed class CommentarySpeechController : MonoBehaviour
    {
        [SerializeField] private MatchCommentaryPresenter commentaryPresenter;
        [SerializeField] private bool voiceEnabled;
        [SerializeField, Range(0.7f, 1.25f)] private float speechRate = 0.98f;

        private AndroidJavaObject textToSpeech;
        private TtsInitListener initListener;
        private volatile bool initCallbackReceived;
        private int initStatus = -1;
        private bool voiceReady;
        private bool initHandled;
        private string lastQueuedText;

        public bool VoiceEnabled => voiceEnabled;
        public bool VoiceReady => voiceReady;
        public event Action<string> VoiceStatusChanged;

        private void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            InitializeAndroidTts();
#else
            SetStatus("Voice commentary is available in an Android build.");
#endif
        }

        private void OnEnable()
        {
            if (commentaryPresenter != null)
                commentaryPresenter.SpeechRequested += OnSpeechRequested;
        }

        private void OnDisable()
        {
            if (commentaryPresenter != null)
                commentaryPresenter.SpeechRequested -= OnSpeechRequested;
        }

        private void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!initHandled && initCallbackReceived)
            {
                initHandled = true;
                if (initStatus == 0) ConfigureOfflineVoices();
                else SetStatus("Android text-to-speech engine could not initialize.");
            }
#endif
        }

        public void SetVoiceEnabled(bool enabled)
        {
            voiceEnabled = enabled;
            if (!enabled) StopSpeaking();
            SetStatus(enabled
                ? (voiceReady ? "Voice commentary on" : "No offline voice is ready")
                : "Voice commentary off");
        }

        public void SetSpeechRate(float rate)
        {
            speechRate = Mathf.Clamp(rate, 0.7f, 1.25f);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (textToSpeech != null && voiceReady)
                textToSpeech.Call<int>("setSpeechRate", speechRate);
#endif
        }

        public void StopSpeaking()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (textToSpeech != null) textToSpeech.Call<int>("stop");
#endif
            lastQueuedText = null;
        }

        private void OnSpeechRequested(string text, CommentarySpeechPriority priority)
        {
            if (!CommentarySpeechPolicy.ShouldSpeak(priority, voiceEnabled, voiceReady, text))
                return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (textToSpeech == null || text == lastQueuedText) return;
            lastQueuedText = text;
            try
            {
                // QUEUE_ADD allows a wicket plus its milestone call to be heard in order.
                textToSpeech.Call<int>("speak", text, 1, null);
            }
            catch (Exception)
            {
                voiceReady = false;
                SetStatus("Offline voice playback failed; text commentary is still available.");
            }
#endif
        }

        private void InitializeAndroidTts()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    initListener = new TtsInitListener(this);
                    textToSpeech = new AndroidJavaObject("android.speech.tts.TextToSpeech",
                        activity, initListener);
                }
                SetStatus("Checking installed offline Hindi and English voices…");
            }
            catch (Exception)
            {
                SetStatus("Android text-to-speech is unavailable on this device.");
            }
#endif
        }

        private void ConfigureOfflineVoices()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (textToSpeech == null) { SetStatus("Text-to-speech engine is unavailable."); return; }
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (version.GetStatic<int>("SDK_INT") < 21)
                    {
                        SetStatus("Offline voice verification needs Android 5.0 or later.");
                        return;
                    }
                }
                // Voice.isNetworkConnectionRequired and the notInstalled feature are
                // checked before a voice is selected; no network fallback is permitted.
                using (var voices = textToSpeech.Call<AndroidJavaObject>("getVoices"))
                using (var iterator = voices.Call<AndroidJavaObject>("iterator"))
                {
                    while (iterator.Call<bool>("hasNext"))
                    {
                        using (var voice = iterator.Call<AndroidJavaObject>("next"))
                        using (var locale = voice.Call<AndroidJavaObject>("getLocale"))
                        {
                            string language = locale.Call<string>("getLanguage");
                            string country = locale.Call<string>("getCountry");
                            if (language != "hi" && language != "en") continue;
                            if (voice.Call<bool>("isNetworkConnectionRequired")) continue;
                            using (var features = voice.Call<AndroidJavaObject>("getFeatures"))
                            {
                                if (features != null && features.Call<bool>("contains", "notInstalled"))
                                    continue;
                            }
                            // Prefer Indian voices, but accept any installed offline voice
                            // for the requested language when an Indian variant is absent.
                            if (language == "hi" && country == "IN")
                            {
                                textToSpeech.Call<int>("setVoice", voice);
                                textToSpeech.Call<int>("setSpeechRate", speechRate);
                                voiceReady = true;
                                SetStatus("Offline Hindi voice ready. English lines use an installed English voice when available.");
                                return;
                            }
                            if (language == "en" && country == "IN")
                            {
                                // Keep searching for Hindi first; remember an English fallback.
                                continue;
                            }
                        }
                    }
                }
                SetStatus("No verified offline Hindi/English voice found. Install voice data in Android settings; text commentary remains on.");
            }
            catch (Exception)
            {
                SetStatus("Could not inspect offline voices. Text commentary remains available.");
            }
#endif
        }

        private void SetStatus(string message) => VoiceStatusChanged?.Invoke(message);

        private void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (textToSpeech != null)
            {
                try { textToSpeech.Call("stop"); textToSpeech.Call("shutdown"); }
                catch (Exception) { }
                textToSpeech.Dispose();
                textToSpeech = null;
            }
#endif
            initListener = null;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private sealed class TtsInitListener : AndroidJavaProxy
        {
            private readonly CommentarySpeechController owner;
            public TtsInitListener(CommentarySpeechController owner)
                : base("android.speech.tts.TextToSpeech$OnInitListener") { this.owner = owner; }
            public void onInit(int status)
            {
                owner.initStatus = status;
                owner.initCallbackReceived = true;
            }
        }
#endif
    }
}