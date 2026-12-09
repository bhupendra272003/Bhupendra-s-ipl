using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Assigns one nearest fielder to the predicted landing point and positions remaining
    /// fielders as nearby support. This is a presentation/AI layer; adjudication remains authoritative.
    /// </summary>
    public sealed class FieldingPositioningCoordinator : MonoBehaviour
    {
        [SerializeField] private Rigidbody ballBody;
        [SerializeField] private FielderChaseController[] fielders;
        [SerializeField] private float groundY;
        [SerializeField, Min(0.1f)] private float predictionHorizon = 3.5f;
        [SerializeField, Min(0.5f)] private float supportRadius = 5f;
        [SerializeField, Min(0.1f)] private float supportAngleDegrees = 42f;
        [SerializeField] private bool positionFieldersOnlyWhileBallMoves = true;
        [SerializeField, Min(1f)] private float wicketkeeperEngagementRadius = 8f;
        private FielderChaseController wicketkeeper;
        private Vector3 wicketkeeperHomePosition;
        private bool hasWicketkeeperHome;

        public bool WicketkeeperEngaged { get; private set; }
        public int PrimaryFielderIndex { get; private set; } = -1;
        public Vector3 PredictedIntercept { get; private set; }
        public bool HasPredictedIntercept { get; private set; }

        public void Configure(Rigidbody ball, FielderChaseController[] activeFielders, float fieldGroundY)
        {
            ballBody = ball;
            fielders = activeFielders;
            groundY = fieldGroundY;
            HasPredictedIntercept = false;
            PrimaryFielderIndex = -1;
        }

        /// <summary>Assigns the specialist keeper a home position behind the striker's stumps.</summary>
        public void ConfigureWicketkeeper(FielderChaseController keeper, Vector3 homePosition, float engagementRadius = 8f)
        {
            wicketkeeper = keeper;
            wicketkeeperHomePosition = homePosition;
            hasWicketkeeperHome = keeper != null;
            wicketkeeperEngagementRadius = Mathf.Max(1f, engagementRadius);
            WicketkeeperEngaged = false;
        }

        private void FixedUpdate()
        {
            if (ballBody == null || fielders == null || fielders.Length == 0) return;
            Vector3 velocity = ballBody.linearVelocity;
            for (int i = 0; i < fielders.Length; i++)
                if (fielders[i] != null)
                    fielders[i].SetBallInterceptionContext(ballBody.position, velocity, groundY);
            if (positionFieldersOnlyWhileBallMoves && velocity.sqrMagnitude < 0.04f) return;

            if (!FieldingTrajectoryPredictor.TryPredictGroundIntercept(ballBody.position, velocity,
                groundY, Physics.gravity.y, predictionHorizon, out Vector3 landing))
            {
                HasPredictedIntercept = false;
                return;
            }

            PredictedIntercept = landing;
            HasPredictedIntercept = true;
            int nearest = -1;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < fielders.Length; i++)
            {
                FielderChaseController fielder = fielders[i];
                if (fielder == null || fielder == wicketkeeper) continue;
                float distance = (fielder.transform.position - landing).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = i;
                }
            }

            PrimaryFielderIndex = nearest;
            if (hasWicketkeeperHome && wicketkeeper != null)
            {
                bool landingNearKeeper = (landing - wicketkeeperHomePosition).sqrMagnitude <=
                    wicketkeeperEngagementRadius * wicketkeeperEngagementRadius;
                WicketkeeperEngaged = landingNearKeeper;
                wicketkeeper.SetTargetPosition(landingNearKeeper ? landing : wicketkeeperHomePosition);
            }
            if (nearest < 0)
            {
                if (wicketkeeper == null) return;
                PrimaryFielderIndex = System.Array.IndexOf(fielders, wicketkeeper);
                wicketkeeper.SetTargetPosition(landing);
                return;
            }
            for (int i = 0; i < fielders.Length; i++)
            {
                FielderChaseController fielder = fielders[i];
                if (fielder == null || fielder == wicketkeeper) continue;
                if (i == nearest)
                {
                    fielder.SetTargetPosition(landing);
                    continue;
                }

                int supportSlot = i < nearest ? i : i - 1;
                float angle = supportSlot * supportAngleDegrees * Mathf.Deg2Rad;
                Vector3 supportOffset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * supportRadius;
                fielder.SetTargetPosition(landing + supportOffset);
            }
        }

        public void StopFieldingMovement()
        {
            if (fielders == null) return;
            foreach (FielderChaseController fielder in fielders)
                if (fielder != null) fielder.SetChasing(false);
            PrimaryFielderIndex = -1;
            HasPredictedIntercept = false;
            WicketkeeperEngaged = false;
        }
    }
}