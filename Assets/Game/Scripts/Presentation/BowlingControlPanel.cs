using System;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>Connect delivery buttons, pitch target and power slider in the Inspector.</summary>
    public sealed class BowlingControlPanel : MonoBehaviour
    {
        [Header("Delivery types")]
        [SerializeField] private Button fastButton;
        [SerializeField] private Button swingButton;
        [SerializeField] private Button seamButton;
        [SerializeField] private Button offSpinButton;
        [SerializeField] private Button legSpinButton;
        [Header("Delivery input")]
        [SerializeField] private Slider powerSlider;
        [SerializeField] private Button releaseButton;
        [SerializeField] private BowlingPitchTargetPad pitchTargetPad;

        public event Action<BowlingDeliveryCommand> DeliveryRequested;

        public BowlingDeliveryType SelectedDelivery { get; private set; } = BowlingDeliveryType.Fast;
        public float SelectedLine01 { get; private set; }
        public float SelectedLength01 { get; private set; } = 0.5f;
        public float SelectedPower01 { get; private set; } = 0.75f;

        private void OnEnable()
        {
            if (fastButton != null) fastButton.onClick.AddListener(SelectFast);
            if (swingButton != null) swingButton.onClick.AddListener(SelectSwing);
            if (seamButton != null) seamButton.onClick.AddListener(SelectSeam);
            if (offSpinButton != null) offSpinButton.onClick.AddListener(SelectOffSpin);
            if (legSpinButton != null) legSpinButton.onClick.AddListener(SelectLegSpin);
            if (releaseButton != null) releaseButton.onClick.AddListener(ReleaseDelivery);
            if (powerSlider != null)
            {
                SelectedPower01 = Mathf.Clamp01(powerSlider.value);
                powerSlider.onValueChanged.AddListener(SetPower);
            }
            if (pitchTargetPad != null) pitchTargetPad.TargetChanged += SetTarget;
        }

        private void OnDisable()
        {
            if (fastButton != null) fastButton.onClick.RemoveListener(SelectFast);
            if (swingButton != null) swingButton.onClick.RemoveListener(SelectSwing);
            if (seamButton != null) seamButton.onClick.RemoveListener(SelectSeam);
            if (offSpinButton != null) offSpinButton.onClick.RemoveListener(SelectOffSpin);
            if (legSpinButton != null) legSpinButton.onClick.RemoveListener(SelectLegSpin);
            if (releaseButton != null) releaseButton.onClick.RemoveListener(ReleaseDelivery);
            if (powerSlider != null) powerSlider.onValueChanged.RemoveListener(SetPower);
            if (pitchTargetPad != null) pitchTargetPad.TargetChanged -= SetTarget;
        }

        public void SelectFast() { SelectedDelivery = BowlingDeliveryType.Fast; }
        public void SelectSwing() { SelectedDelivery = BowlingDeliveryType.Swing; }
        public void SelectSeam() { SelectedDelivery = BowlingDeliveryType.Seam; }
        public void SelectOffSpin() { SelectedDelivery = BowlingDeliveryType.OffSpin; }
        public void SelectLegSpin() { SelectedDelivery = BowlingDeliveryType.LegSpin; }

        public void SetTarget(float line01, float length01)
        {
            SelectedLine01 = Mathf.Clamp(line01, -1f, 1f);
            SelectedLength01 = Mathf.Clamp01(length01);
        }

        public void SetPower(float power01) { SelectedPower01 = Mathf.Clamp01(power01); }

        public void ReleaseDelivery()
        {
            DeliveryRequested?.Invoke(new BowlingDeliveryCommand(
                SelectedDelivery, SelectedLine01, SelectedLength01, SelectedPower01, Time.unscaledTime));
        }
    }
}
