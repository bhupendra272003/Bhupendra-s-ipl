using System;
using System.Collections.Generic;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Single scene-facing composition root for M33 physical evidence. It validates that
    /// both batting ends and all delivery evidence relays feed one authoritative adapter.
    /// It never manufactures physical evidence or awards score directly.
    /// </summary>
    public sealed class UnifiedMatchSceneEvidenceController : MonoBehaviour
    {
        [Header("Authoritative match flow")]
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [Header("Both batting ends")]
        [SerializeField] private BatterCreaseGroundingSensor[] creaseSensors = new BatterCreaseGroundingSensor[0];
        [SerializeField] private WicketBreakStateSensor[] wicketSensors = new WicketBreakStateSensor[0];
        [Header("Animation event relays")]
        [SerializeField] private FieldingEvidenceAnimationRelay[] animationRelays = new FieldingEvidenceAnimationRelay[0];

        private readonly List<string> validationErrors = new List<string>();
        private bool subscribed;

        public bool IsConfigurationValid { get; private set; }
        public IReadOnlyList<string> ValidationErrors => validationErrors;
        public event Action<IReadOnlyList<string>> ConfigurationValidated;
        public event Action DeliveryReadyForUmpireInput;

        private void OnEnable()
        {
            ValidateConfiguration();
            Subscribe();
        }

        private void OnDisable() { Unsubscribe(); }

        public bool ValidateConfiguration()
        {
            validationErrors.Clear();
            if (matchFlow == null) validationErrors.Add("Assign the scene MatchFlowCoordinator.");
            if (evidenceAdapter == null) validationErrors.Add("Assign the FieldingEvidenceSceneAdapter.");
            if (matchFlow != null && evidenceAdapter != null && evidenceAdapter.MatchFlow != matchFlow)
                validationErrors.Add("The evidence adapter must reference this MatchFlowCoordinator.");

            if (evidenceAdapter != null)
            {
                if (evidenceAdapter.BallGroundContact == null)
                    validationErrors.Add("Assign the ball BallGroundContactTracker on the evidence adapter.");
                if (evidenceAdapter.BoundaryDetector == null)
                    validationErrors.Add("Assign the BoundaryLineDetector on the evidence adapter.");
                if (evidenceAdapter.LegalitySensor == null || !evidenceAdapter.LegalitySensor.IsConfigured)
                    validationErrors.Add("Assign and calibrate the M33DeliveryLegalitySceneSensor on the evidence adapter.");
            }

            ValidateCreaseSensors();
            ValidateWicketSensors();
            ValidateAnimationRelays();
            IsConfigurationValid = validationErrors.Count == 0;

            Action<IReadOnlyList<string>> handlers = ConfigurationValidated;
            if (handlers != null)
                foreach (Action<IReadOnlyList<string>> handler in handlers.GetInvocationList())
                    try { handler(validationErrors.AsReadOnly()); }
                    catch { /* Diagnostic listeners cannot interrupt match flow. */ }

            return IsConfigurationValid;
        }

        private void ValidateCreaseSensors()
        {
            bool strikerFound = false, nonStrikerFound = false;
            if (creaseSensors == null || creaseSensors.Length != 2)
            {
                validationErrors.Add("Assign exactly two BatterCreaseGroundingSensors: one for each batting end.");
                return;
            }

            foreach (BatterCreaseGroundingSensor sensor in creaseSensors)
            {
                if (sensor == null) { validationErrors.Add("A crease sensor reference is missing."); continue; }
                if (sensor.EvidenceAdapter != evidenceAdapter)
                    validationErrors.Add("Every crease sensor must reference the shared FieldingEvidenceSceneAdapter.");
                if (!sensor.HasSafeCreaseZone)
                    validationErrors.Add("Each crease sensor needs its safe-behind-crease collider.");
                if (sensor.End == BattingEnd.Striker)
                {
                    if (strikerFound) validationErrors.Add("Duplicate Striker-end crease sensor.");
                    strikerFound = true;
                }
                else if (sensor.End == BattingEnd.NonStriker)
                {
                    if (nonStrikerFound) validationErrors.Add("Duplicate NonStriker-end crease sensor.");
                    nonStrikerFound = true;
                }
                else validationErrors.Add("A crease sensor has an unsupported batting end.");
            }
            if (!strikerFound) validationErrors.Add("The Striker-end crease sensor is missing.");
            if (!nonStrikerFound) validationErrors.Add("The NonStriker-end crease sensor is missing.");
        }

        private void ValidateWicketSensors()
        {
            bool strikerFound = false, nonStrikerFound = false;
            if (wicketSensors == null || wicketSensors.Length != 2)
            {
                validationErrors.Add("Assign exactly two WicketBreakStateSensors: one for each batting end.");
                return;
            }

            WicketBreakStateSensor[] adapterSensors = evidenceAdapter != null ? evidenceAdapter.WicketBreakSensors : null;
            foreach (WicketBreakStateSensor sensor in wicketSensors)
            {
                if (sensor == null) { validationErrors.Add("A wicket-break sensor reference is missing."); continue; }
                if (!sensor.IsConfigured)
                    validationErrors.Add("Each wicket-break sensor needs at least one bail or stump transform.");
                if (!ContainsReference(adapterSensors, sensor))
                    validationErrors.Add("Both wicket-break sensors must also be assigned to the evidence adapter.");
                if (sensor.AttackedEnd == BattingEnd.Striker)
                {
                    if (strikerFound) validationErrors.Add("Duplicate Striker-end wicket-break sensor.");
                    strikerFound = true;
                }
                else if (sensor.AttackedEnd == BattingEnd.NonStriker)
                {
                    if (nonStrikerFound) validationErrors.Add("Duplicate NonStriker-end wicket-break sensor.");
                    nonStrikerFound = true;
                }
                else validationErrors.Add("A wicket-break sensor has an unsupported batting end.");
            }
            if (!strikerFound) validationErrors.Add("The Striker-end wicket-break sensor is missing.");
            if (!nonStrikerFound) validationErrors.Add("The NonStriker-end wicket-break sensor is missing.");
        }

        private void ValidateAnimationRelays()
        {
            if (animationRelays == null || animationRelays.Length == 0)
            {
                validationErrors.Add("Assign at least one FieldingEvidenceAnimationRelay for batter/fielder animation events.");
                return;
            }
            foreach (FieldingEvidenceAnimationRelay relay in animationRelays)
            {
                if (relay == null) { validationErrors.Add("An animation relay reference is missing."); continue; }
                if (relay.EvidenceAdapter != evidenceAdapter)
                    validationErrors.Add("Every animation relay must reference the shared FieldingEvidenceSceneAdapter.");
            }
        }

        private void HandleMatchFlowStateChanged(MatchFlowState state)
        {
            if (state != MatchFlowState.AwaitingAdjudication) return;
            Action handlers = DeliveryReadyForUmpireInput;
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            {
                try { handler(); }
                catch { /* External umpire/UI observers cannot interrupt adjudication. */ }
            }
        }

        /// <summary>
        /// The ball-settled transition raises readiness, but umpire/AI input remains explicit:
        /// this component never guesses batter runs, extras or boundary decisions.
        /// </summary>
        public bool TrySubmitSettledDelivery(DeliveryAdjudicationInput input, out InningsSnapshot snapshot)
        {
            snapshot = default;
            if (!IsConfigurationValid && !ValidateConfiguration()) return false;
            if (input == null || matchFlow == null ||
                matchFlow.State != MatchFlowState.AwaitingAdjudication ||
                evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery)
                return false;
            snapshot = evidenceAdapter.SubmitAfterBallSettled(input);
            return true;
        }

        private void Subscribe()
        {
            if (subscribed || matchFlow == null) return;
            matchFlow.StateChanged -= HandleMatchFlowStateChanged;
            matchFlow.StateChanged += HandleMatchFlowStateChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || matchFlow == null) return;
            matchFlow.StateChanged -= HandleMatchFlowStateChanged;
            subscribed = false;
        }

        private static bool ContainsReference(WicketBreakStateSensor[] sensors, WicketBreakStateSensor target)
        {
            if (sensors == null || target == null) return false;
            foreach (WicketBreakStateSensor sensor in sensors)
                if (sensor == target) return true;
            return false;
        }
    }
}