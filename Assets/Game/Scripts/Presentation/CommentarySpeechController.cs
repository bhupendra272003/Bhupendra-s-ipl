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

        #if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject textToSpeech;
        #endif
#if UNITY_ANDROID && !UNITY_EDITOR
        private TtsInitListener initListener;
#endif
        private volatile bool initCallbackReceived;
        private int initStatus = -1;
        private bool voiceReady;
        private bool initHandled;

        public bool VoiceEnabled => voiceEnabled;
        public bool VoiceReady => voiceReady;
        public string CurrentStatus { get; private set; }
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
        }

        private void OnSpeechRequested(string text, CommentarySpeechPriority priority)
        {
            if (!CommentarySpeechPolicy.ShouldSpeak(priority, voiceEnabled, voiceReady, text))
                return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (textToSpeech == null) return;
            try
            {
                string language = ContainsDevanagari(text) ? "hi" : "en";
                if (!TrySetOfflineVoice(language))
                {
                    SetStatus("No installed offline " + (language == "hi" ? "Hindi" : "English") + " voice; text commentary remains available.");
                    return;
                }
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
                bool hindiAvailable = TrySetOfflineVoice("hi");
                bool englishAvailable = TrySetOfflineVoice("en");
                voiceReady = hindiAvailable || englishAvailable;
                if (hindiAvailable) TrySetOfflineVoice("hi");
                else if (englishAvailable) TrySetOfflineVoice("en");
                SetStatus(voiceReady
                    ? "Offline voice ready. Hindi and English are checked separately before each line."
                    : "No verified offline Hindi/English voice found. Install voice data in Android settings; text commentary remains on.");
            }
            catch (Exception)
            {
                voiceReady = false;
                SetStatus("Could not inspect offline voices. Text commentary remains available.");
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private bool TrySetOfflineVoice(string languageCode)
        {
            if (textToSpeech == null) return false;
            using (var voices = textToSpeech.Call<AndroidJavaObject>("getVoices"))
            using (var iterator = voices.Call<AndroidJavaObject>("iterator"))
            {
                AndroidJavaObject selected = null;
                bool selectedIndia = false;
                while (iterator.Call<bool>("hasNext"))
                {
                    var voice = iterator.Call<AndroidJavaObject>("next");
                    using (var locale = voice.Call<AndroidJavaObject>("getLocale"))
                    {
                        string language = locale.Call<string>("getLanguage");
                        string country = locale.Call<string>("getCountry");
                        bool matches = language == languageCode;
                        bool offline = !voice.Call<bool>("isNetworkConnectionRequired");
                        bool installed = true;
                        using (var features = voice.Call<AndroidJavaObject>("getFeatures"))
                        {
                            if (features != null && features.Call<bool>("contains", "notInstalled"))
                                installed = false;
                        }
                        if (!matches || !offline || !installed)
                        {
                            voice.Dispose();
                            continue;
                        }
                        bool isIndia = country == "IN";
                        if (selected == null || (isIndia && !selectedIndia))
                        {
                            if (selected != null) selected.Dispose();
                            selected = voice;
                            selectedIndia = isIndia;
                        }
                        else voice.Dispose();
                        if (selectedIndia) break;
                    }
                }
                if (selected == null) return false;
                try
                {
                    int result = textToSpeech.Call<int>("setVoice", selected);
                    if (result == 0) textToSpeech.Call<int>("setSpeechRate", speechRate);
                    return result == 0;
                }
                finally { selected.Dispose(); }
            }
        }

        private static bool ContainsDevanagari(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            for (int i = 0; i < value.Length; i++)
                if (value[i] >= '\u0900' && value[i] <= '\u097F') return true;
            return false;
        }
#endif

        private void SetStatus(string message)
        {
            CurrentStatus = message;
            VoiceStatusChanged?.Invoke(message);
        }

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
#if UNITY_ANDROID && !UNITY_EDITOR
            initListener = null;
#endif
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