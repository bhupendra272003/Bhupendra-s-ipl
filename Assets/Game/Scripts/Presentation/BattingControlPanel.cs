using System;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>Connect buttons in the Inspector. The match simulation subscribes to the emitted commands.</summary>
    public sealed class BattingControlPanel : MonoBehaviour
    {
        [Header("Shot selection")]
        [SerializeField] private Button defendButton;
        [SerializeField] private Button groundButton;
        [SerializeField] private Button loftButton;
        [SerializeField] private Button timingButton;
        [Header("Running")]
        [SerializeField] private Button runButton;
        [SerializeField] private Button cancelRunButton;
        [Header("Swipe pad")]
        [SerializeField] private BattingDirectionPad directionPad;

        public event Action<BattingShotCommand> ShotRequested;
        public event Action<bool> RunIntentChanged;

        public BattingShotType SelectedShotType { get; private set; } = BattingShotType.Ground;
        public ShotDirection SelectedDirection { get; private set; } = ShotDirection.Straight;
        public bool IsRunning { get; private set; }

        private void OnEnable()
        {
            if (defendButton != null) defendButton.onClick.AddListener(SelectDefensive);
            if (groundButton != null) groundButton.onClick.AddListener(SelectGround);
            if (loftButton != null) loftButton.onClick.AddListener(SelectLoft);
            if (timingButton != null) timingButton.onClick.AddListener(ConfirmShot);
            if (runButton != null) runButton.onClick.AddListener(StartRun);
            if (cancelRunButton != null) cancelRunButton.onClick.AddListener(CancelRun);
            if (directionPad != null) directionPad.DirectionSelected += SetDirection;
        }

        private void OnDisable()
        {
            if (defendButton != null) defendButton.onClick.RemoveListener(SelectDefensive);
            if (groundButton != null) groundButton.onClick.RemoveListener(SelectGround);
            if (loftButton != null) loftButton.onClick.RemoveListener(SelectLoft);
            if (timingButton != null) timingButton.onClick.RemoveListener(ConfirmShot);
            if (runButton != null) runButton.onClick.RemoveListener(StartRun);
            if (cancelRunButton != null) cancelRunButton.onClick.RemoveListener(CancelRun);
            if (directionPad != null) directionPad.DirectionSelected -= SetDirection;
        }

        public void SelectDefensive() { SelectedShotType = BattingShotType.Defensive; }
        public void SelectGround() { SelectedShotType = BattingShotType.Ground; }
        public void SelectLoft() { SelectedShotType = BattingShotType.Loft; }

        public void SetDirection(ShotDirection direction) { SelectedDirection = direction; }

        public void ConfirmShot()
        {
            ShotRequested?.Invoke(new BattingShotCommand(SelectedShotType, SelectedDirection, Time.unscaledTime));
        }

        public void StartRun()
        {
            if (IsRunning) return;
            IsRunning = true;
            RunIntentChanged?.Invoke(true);
        }

        public void CancelRun()
        {
            if (!IsRunning) return;
            IsRunning = false;
            RunIntentChanged?.Invoke(false);
        }
    }
}
