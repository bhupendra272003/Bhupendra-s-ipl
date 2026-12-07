using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Place on a trigger volume centred on the calibrated front-foot no-ball line.
    /// Assign only the bowler's designated front-foot collider and a probe near its sole.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33FrontFootLineTrigger : MonoBehaviour
    {
        [SerializeField] private M33DeliveryLegalitySceneSensor legalitySensor;
        [SerializeField] private Collider designatedFrontFoot;
        [SerializeField] private Transform soleGroundProbe;
        [SerializeField, Min(0.01f)] private float groundProbeRadius = 0.08f;
        [SerializeField] private LayerMask groundLayers;

        public bool IsConfigured => legalitySensor != null && designatedFrontFoot != null &&
            soleGroundProbe != null && groundProbeRadius > 0f && groundLayers.value != 0;

        private void OnTriggerStay(Collider other)
        {
            if (!IsConfigured || other != designatedFrontFoot) return;
            bool footGrounded = Physics.CheckSphere(soleGroundProbe.position, groundProbeRadius,
                groundLayers, QueryTriggerInteraction.Ignore);
            Vector3 footCenterInLineSpace = transform.InverseTransformPoint(other.bounds.center);
            bool crossedLine = footCenterInLineSpace.z > 0f;
            legalitySensor.ReportFrontFootObservation(
                legalitySensor.ActiveDeliveryId, footGrounded, crossedLine);
        }

        private void OnDrawGizmosSelected()
        {
            if (soleGroundProbe == null) return;
            Gizmos.DrawWireSphere(soleGroundProbe.position, groundProbeRadius);
        }
    }
}
