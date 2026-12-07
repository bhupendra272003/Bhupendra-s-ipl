using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Stable batter identity plus the physical bat/foot collider used for crease overlap.</summary>
    public sealed class BatterGroundingIdentity : MonoBehaviour
    {
        [SerializeField] private string batterId;
        [SerializeField] private BatterGroundContactSensor groundContact;
        [SerializeField] private Collider[] groundingParts;

        public string BatterId => batterId;
        public bool IsGrounded => groundContact != null && groundContact.IsGrounded;
        public Collider[] GroundingParts => groundingParts;
    }
}
