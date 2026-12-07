using System;
using System.Collections.Generic;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Tracks physical ground contact for the batter's bat/foot Rigidbody hierarchy.
    /// Put the Rigidbody on the batter root and use the configured ground layer mask.
    /// </summary>
    public sealed class BatterGroundContactSensor : MonoBehaviour
    {
        [SerializeField] private LayerMask groundLayers = ~0;
        private readonly HashSet<Collider> contacts = new HashSet<Collider>();

        public bool IsGrounded => contacts.Count > 0;
        public event Action<bool> GroundedChanged;

        private void OnCollisionEnter(Collision collision)
        {
            if (collision != null) RegisterGroundContact(collision.collider);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (collision != null) RegisterGroundContact(collision.collider);
        }

        private void OnCollisionExit(Collision collision)
        {
            if (collision != null) UnregisterGroundContact(collision.collider);
        }

        public bool RegisterGroundContact(Collider groundCollider)
        {
            if (!IsGroundLayer(groundCollider)) return false;
            bool wasGrounded = IsGrounded;
            contacts.Add(groundCollider);
            PublishIfChanged(wasGrounded);
            return true;
        }

        public bool UnregisterGroundContact(Collider groundCollider)
        {
            if (groundCollider == null || !contacts.Remove(groundCollider)) return false;
            bool wasGrounded = true;
            PublishIfChanged(wasGrounded);
            return true;
        }

        public void ClearGroundContacts()
        {
            bool wasGrounded = IsGrounded;
            contacts.Clear();
            PublishIfChanged(wasGrounded);
        }

        private bool IsGroundLayer(Collider other)
        {
            return other != null && (groundLayers.value & (1 << other.gameObject.layer)) != 0;
        }

        private void PublishIfChanged(bool wasGrounded)
        {
            if (wasGrounded == IsGrounded) return;
            Action<bool> handlers = GroundedChanged;
            if (handlers == null) return;
            foreach (Action<bool> handler in handlers.GetInvocationList())
            {
                try { handler(IsGrounded); }
                catch { /* Ground-contact observers cannot affect physics state. */ }
            }
        }
    }
}
