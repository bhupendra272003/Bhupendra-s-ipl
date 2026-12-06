using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Wires voice/language controls and readiness feedback to the existing match commentary.
    /// Assign references in the Unity Inspector; the component does not create a scene or UI.
    /// </summary>
    public sealed class MatchCommentarySettingsPanel : MonoBehaviour
    {
        [Header("Services")]
        [SerializeField] private MatchCommentaryPresenter commentaryPresenter;
        [SerializeField] private CommentarySpeechController speechController;

        [Header("Controls")]
        [SerializeField] private Toggle voiceToggle;
        [SerializeField] private Dropdown languageDropdown;
        [SerializeField] private Slider speechRateSlider;
        [SerializeField] private Button stopVoiceButton;

        [Header("Status")]
        [SerializeField] private Text voiceStatusText;

        private void Awake()
        {
            if (languageDropdown != null && languageDropdown.options.Count == 0)
            {
                languageDropdown.options.Add(new Dropdown.OptionData("हिंदी + English"));
                languageDropdown.options.Add(new Dropdown.OptionData("हिंदी"));
                languageDropdown.options.Add(new Dropdown.OptionData("English"));
            }
        }

        private void OnEnable()
        {
            if (voiceToggle != null) voiceToggle.onValueChanged.AddListener(OnVoiceToggleChanged);
            if (languageDropdown != null) languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            if (speechRateSlider != null) speechRateSlider.onValueChanged.AddListener(OnSpeechRateChanged);
            if (stopVoiceButton != null) stopVoiceButton.onClick.AddListener(OnStopVoiceClicked);
            if (speechController != null) speechController.VoiceStatusChanged += OnVoiceStatusChanged;
            SyncControls();
        }

        private void OnDisable()
        {
            if (voiceToggle != null) voiceToggle.onValueChanged.RemoveListener(OnVoiceToggleChanged);
            if (languageDropdown != null) languageDropdown.onValueChanged.RemoveListener(OnLanguageChanged);
            if (speechRateSlider != null) speechRateSlider.onValueChanged.RemoveListener(OnSpeechRateChanged);
            if (stopVoiceButton != null) stopVoiceButton.onClick.RemoveListener(OnStopVoiceClicked);
            if (speechController != null) speechController.VoiceStatusChanged -= OnVoiceStatusChanged;
        }

        private void SyncControls()
        {
            if (commentaryPresenter != null && languageDropdown != null)
                languageDropdown.SetValueWithoutNotify(
                    CommentaryLanguageSelection.ToDropdownIndex(commentaryPresenter.Language));
            if (speechController != null)
            {
                if (voiceToggle != null) voiceToggle.SetIsOnWithoutNotify(speechController.VoiceEnabled);
                if (speechRateSlider != null) speechRateSlider.SetValueWithoutNotify(speechController.SpeechRate);
                if (voiceStatusText != null) voiceStatusText.text = speechController.CurrentStatus;
            }
            else if (voiceStatusText != null)
            {
                voiceStatusText.text = "Commentary voice controller is not assigned.";
            }
        }

        private void OnVoiceToggleChanged(bool enabled)
        {
            if (speechController != null) speechController.SetVoiceEnabled(enabled);
            if (voiceStatusText != null && speechController != null)
                voiceStatusText.text = speechController.CurrentStatus;
        }

        private void OnLanguageChanged(int index)
        {
            if (commentaryPresenter != null)
                commentaryPresenter.SetLanguage(CommentaryLanguageSelection.FromDropdownIndex(index));
        }

        private void OnSpeechRateChanged(float value)
        {
            if (speechController != null) speechController.SetSpeechRate(value);
        }

        private void OnStopVoiceClicked()
        {
            if (speechController != null) speechController.StopSpeaking();
        }

        private void OnVoiceStatusChanged(string status)
        {
            if (voiceStatusText != null) voiceStatusText.text = status;
        }
    }
}