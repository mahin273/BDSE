using System;
using BDSE.Route;
using UnityEngine;

namespace BDSE.Vehicle
{
    /// <summary>
    /// Relays non-ground collision impacts from the bus Rigidbody to TripScoreTracker and listeners.
    /// </summary>
    public sealed class BusCollisionRelay : MonoBehaviour
    {
        private const float GroundNormalThreshold = 0.6f;

        [SerializeField] private TripScoreTracker scoreTracker;

        public event Action<float> OnImpact;

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount == 0)
            {
                return;
            }

            Vector3 normal = collision.GetContact(0).normal;
            if (normal.y > GroundNormalThreshold)
            {
                // Ignore road surface and mild ramp/curb bottom contacts.
                return;
            }

            float impactSpeed = collision.relativeVelocity.magnitude;
            OnImpact?.Invoke(impactSpeed);

            if (scoreTracker != null)
            {
                scoreTracker.RecordCollision(impactSpeed);
            }
        }
    }
}
