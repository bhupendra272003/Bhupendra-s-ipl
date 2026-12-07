using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Scene-facing fan-in for independent, authoritative competition-rule providers.
    /// Animation/physics/rule sensors should call the matching report method exactly once
    /// per active delivery. This relay never infers a verdict from proximity or placeholder data.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33CompetitionRuleObservationRelay : MonoBehaviour
    {
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;

        public bool LastReportAccepted { get; private set; }

        public bool ReportIllegalDeliveryAction(bool illegalActionConfirmed)
        {
            LastReportAccepted = evidenceAdapter != null &&
                evidenceAdapter.ReportIllegalDeliveryAction(illegalActionConfirmed);
            return LastReportAccepted;
        }

        public bool ReportShortPitchedDelivery(bool wasShortPitched)
        {
            LastReportAccepted = evidenceAdapter != null &&
                evidenceAdapter.ReportShortPitchedDelivery(wasShortPitched);
            return LastReportAccepted;
        }

        public bool ReportFieldingRestriction(bool restrictionBreached)
        {
            LastReportAccepted = evidenceAdapter != null &&
                evidenceAdapter.ReportFieldingRestriction(restrictionBreached);
            return LastReportAccepted;
        }

        public bool CompleteChecks()
        {
            LastReportAccepted = evidenceAdapter != null &&
                evidenceAdapter.CompleteCompetitionRuleChecks();
            return LastReportAccepted;
        }
    }
}
