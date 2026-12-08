using System;
using UnityEngine;
namespace IPLLegends.Presentation
{
    /// <summary>Forwards touch requests to gameplay; the match engine validates and resolves them.</summary>
    public sealed class MatchInputRouter : MonoBehaviour
    {
        [SerializeField] private BattingControlPanel battingPanel;
        [SerializeField] private BowlingControlPanel bowlingPanel;
        public event Action<BattingShotCommand> ShotRequested;
        public event Action<bool> RunIntentChanged;
        public event Action<BowlingDeliveryCommand> DeliveryRequested;
        private void OnEnable()
        {
            if (battingPanel != null)
            {
                battingPanel.ShotRequested += ForwardShot;
                battingPanel.RunIntentChanged += ForwardRunIntent;
            }
            if (bowlingPanel != null) bowlingPanel.DeliveryRequested += ForwardDelivery;
        }
        private void OnDisable()
        {
            if (battingPanel != null)
            {
                battingPanel.ShotRequested -= ForwardShot;
                battingPanel.RunIntentChanged -= ForwardRunIntent;
            }
            if (bowlingPanel != null) bowlingPanel.DeliveryRequested -= ForwardDelivery;
        }
        /// <summary>Routes an AI shot through the same event consumed by batting contact.</summary>
        public void SubmitShotCommand(BattingShotCommand command)
        {
            if (command != null) ShotRequested?.Invoke(command);
        }

        public void SetBattingTurn(bool isBattingTurn)
        {
            if (battingPanel != null) battingPanel.gameObject.SetActive(isBattingTurn);
            if (bowlingPanel != null) bowlingPanel.gameObject.SetActive(!isBattingTurn);
        }
        private void ForwardShot(BattingShotCommand command) => ShotRequested?.Invoke(command);
        private void ForwardRunIntent(bool running) => RunIntentChanged?.Invoke(running);
        private void ForwardDelivery(BowlingDeliveryCommand command) => DeliveryRequested?.Invoke(command);
    }
}
