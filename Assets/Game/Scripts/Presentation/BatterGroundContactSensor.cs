using System;
using System.Collections.Generic;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Tracks physical ground contact for the batter's bat/foot Rigidbody hierarchy.
    /// Put the Rigidbody on the batter root and use the configured ground layer mask.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BatterGroundContactSensor : MonoBehaviour
    {
        [SerializeField] private LayerMask groundLayers;
        private readonly Dictionary<Collider, int> contacts = new Dictionary<Collider, int>();

        public bool IsGrounded => contacts.Count > 0;
        public event Action<bool> GroundedChanged;

        private void OnDisable() => ClearGroundContacts();

        private void OnCollisionEnter(Collision collision)
        {
            if (collision != null) RegisterGroundContact(collision.collider);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (collision != null) EnsureGroundContact(collision.collider);
        }

        private void OnCollisionExit(Collision collision)
        {
            if (collision != null) UnregisterGroundContact(collision.collider);
        }

        public bool RegisterGroundContact(Collider groundCollider)
        {
            if (!IsGroundLayer(groundCollider)) return false;
            bool wasGrounded = IsGrounded;
            if (contacts.TryGetValue(groundCollider, out int count)) contacts[groundCollider] = count + 1;
            else contacts.Add(groundCollider, 1);
            PublishIfChanged(wasGrounded);
            return true;
        }

        private void EnsureGroundContact(Collider groundCollider)
        {
            if (!IsGroundLayer(groundCollider) || contacts.ContainsKey(groundCollider)) return;
            bool wasGrounded = IsGrounded;
            contacts.Add(groundCollider, 1);
            PublishIfChanged(wasGrounded);
        }

        public bool UnregisterGroundContact(Collider groundCollider)
        {
            if (groundCollider == null || !contacts.TryGetValue(groundCollider, out int count)) return false;
            bool wasGrounded = true;
            if (count <= 1) contacts.Remove(groundCollider);
            else contacts[groundCollider] = count - 1;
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
