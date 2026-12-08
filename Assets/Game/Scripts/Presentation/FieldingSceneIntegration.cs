using System.Collections.Generic;
using UnityEngine;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>Builds lightweight fielding rigs from stadium anchors and wires collection, throw and interception.</summary>
    public sealed class FieldingSceneIntegration : MonoBehaviour
    {
        [SerializeField] private CricketBallPhysics ball;
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private Transform strikerEndWicket;
        [SerializeField] private Transform bowlerEndWicket;
        [SerializeField] private Transform fielderAnchorRoot;
        [SerializeField] private FieldingPositioningCoordinator positioningCoordinator;
        [SerializeField] private string generatedRootName = "__GeneratedFieldingRigs";
        [SerializeField, Min(0.5f)] private float wicketkeeperDepthBehindStumps = 2.5f;
        [SerializeField, Min(1f)] private float wicketkeeperEngagementRadius = 8f;

        [SerializeField, Min(1f)] private float relayMaximumPassDistance = 18f;
        [SerializeField, Min(0f)] private float relayCorridorHalfWidth = 5f;
        private FielderBallControlController pendingRelayReceiver;
        private Transform pendingRelayWicket;
        private FielderChaseController[] activeFielders;
        public FielderChaseController[] ActiveFielders => activeFielders;
        public int ActiveFielderCount => activeFielders == null ? 0 : activeFielders.Length;

        private void Update()
        {
            if (pendingRelayReceiver == null) return;
            if (evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery)
            {
                ClearPendingRelay();
                return;
            }
            if (pendingRelayReceiver.HasPossession && pendingRelayWicket != null &&
                pendingRelayReceiver.TryThrowAt(pendingRelayWicket))
                ClearPendingRelay();
        }

        /// <summary>Applies the selected fielding XI in anchor order, including specialist keeper ratings.</summary>
        public int ConfigurePlayers(IList<PlayerRecord> fieldingXI)
        {
            if (activeFielders == null || fieldingXI == null) return 0;
            int count = Mathf.Min(activeFielders.Length, fieldingXI.Count);
            int configured = 0;
            FielderChaseController selectedKeeper = null;
            for (int i = 0; i < count; i++)
            {
                PlayerRecord player = fieldingXI[i];
                FielderChaseController chase = activeFielders[i];
                if (player == null || chase == null) continue;
                FielderBallControlController control = chase.GetComponent<FielderBallControlController>();
                if (control == null) continue;
                control.ConfigurePlayer(player);
                if (control.IsWicketkeeper) selectedKeeper = chase;
                configured++;
            }
            if (positioningCoordinator != null)
            {
                Vector3 keeperHome = strikerEndWicket != null
                    ? strikerEndWicket.position - strikerEndWicket.forward * wicketkeeperDepthBehindStumps + Vector3.up * 0.9f
                    : transform.position;
                positioningCoordinator.ConfigureWicketkeeper(selectedKeeper, keeperHome, wicketkeeperEngagementRadius);
            }
            return configured;
        }

        public void Configure(CricketBallPhysics matchBall, FieldingEvidenceSceneAdapter adapter,
            Transform anchorsRoot, Transform strikerWicket, Transform bowlerWicket)
        {
            ball = matchBall;
            evidenceAdapter = adapter;
            fielderAnchorRoot = anchorsRoot;
            strikerEndWicket = strikerWicket;
            bowlerEndWicket = bowlerWicket;
        }

        public bool BuildFieldingRigs()
        {
            if (ball == null || ball.Body == null || evidenceAdapter == null || fielderAnchorRoot == null) return false;
            Transform[] anchors = new Transform[11];
            for (int i = 0; i < anchors.Length; i++)
            {
                anchors[i] = fielderAnchorRoot.Find("Fielder Anchor " + (i + 1));
                if (anchors[i] == null) return false;
            }
            Transform old = transform.Find(generatedRootName);
            if (old != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }

            GameObject rootObject = new GameObject(generatedRootName);
            rootObject.transform.SetParent(transform, false);
            var chasers = new System.Collections.Generic.List<FielderChaseController>();
            for (int i = 1; i <= 11; i++)
            {
                Transform anchor = anchors[i - 1];
                GameObject rig = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                rig.name = "Fielder Rig " + i;
                rig.transform.SetParent(rootObject.transform, true);
                rig.transform.position = anchor.position + Vector3.up * 0.9f;
                rig.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);

                Rigidbody fielderBody = rig.AddComponent<Rigidbody>();
                fielderBody.mass = 75f;
                fielderBody.interpolation = RigidbodyInterpolation.Interpolate;
                fielderBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                fielderBody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

                rig.AddComponent<FielderAnimationBridge>();
                FielderChaseController chase = rig.AddComponent<FielderChaseController>();
                string fielderId = "fielder-" + i.ToString("00");
                chase.SetFielderIdentity(fielderId);

                GameObject hand = new GameObject("Ball Hand Anchor");
                hand.transform.SetParent(rig.transform, false);
                hand.transform.localPosition = new Vector3(0.36f, 0.22f, 0.28f);

                FielderBallControlController control = rig.AddComponent<FielderBallControlController>();
                control.Configure(ball, evidenceAdapter, chase, hand.transform);
                chasers.Add(chase);
            }

            activeFielders = chasers.ToArray();
            if (positioningCoordinator == null)
                positioningCoordinator = GetComponent<FieldingPositioningCoordinator>();
            if (positioningCoordinator == null)
                positioningCoordinator = gameObject.AddComponent<FieldingPositioningCoordinator>();
            positioningCoordinator.Configure(ball.Body, activeFielders, fielderAnchorRoot.position.y);
            return activeFielders.Length > 0;
        }

        /// <summary>
        /// Starts one controlled relay: carrier throws to a forward teammate's hand anchor;
        /// once that teammate physically collects the ball, it is released toward the wicket.
        /// All collection/throw observations still flow through the evidence adapter.
        /// </summary>
        public bool TryBeginRelayThrow(FielderBallControlController carrier)
        {
            if (carrier == null || !carrier.HasPossession || pendingRelayReceiver != null ||
                evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery ||
                activeFielders == null || activeFielders.Length == 0) return false;

            Transform wicket = SelectNearestWicket(carrier.transform.position);
            if (wicket == null) return false;
            var positions = new Vector3[activeFielders.Length];
            var eligible = new bool[activeFielders.Length];
            var controls = new FielderBallControlController[activeFielders.Length];
            for (int i = 0; i < activeFielders.Length; i++)
            {
                FielderChaseController chase = activeFielders[i];
                FielderBallControlController control = chase != null
                    ? chase.GetComponent<FielderBallControlController>() : null;
                controls[i] = control;
                positions[i] = chase != null ? chase.transform.position : Vector3.zero;
                eligible[i] = control != null && control != carrier && control.CanReceiveRelay;
            }

            if (!FieldingBallControlPolicy.TrySelectRelayTarget(carrier.transform.position,
                wicket.position, positions, eligible, relayMaximumPassDistance,
                relayCorridorHalfWidth, out int selectedIndex)) return false;

            FielderBallControlController receiver = controls[selectedIndex];
            if (receiver == null || receiver.HandAnchor == null ||
                !carrier.TryThrowAt(receiver.HandAnchor)) return false;
            pendingRelayReceiver = receiver;
            pendingRelayWicket = wicket;
            return true;
        }

        private void ClearPendingRelay()
        {
            pendingRelayReceiver = null;
            pendingRelayWicket = null;
        }


        /// <summary>
        /// Executes the decision selected from live runner/throw arrival estimates supplied by
        /// the running AI. The method records physical throw evidence only; adjudication remains authoritative.
        /// </summary>
        public bool TryExecuteRunOutDecision(FielderBallControlController fielder,
            bool runnerIsCommitting, float runnerTimeToCrease,
            float directThrowTimeToWicket, float relayThrowTimeToWicket,
            bool relayAvailable, float safetyMargin, float pressure)
        {
            if (fielder == null || !fielder.HasPossession || evidenceAdapter == null ||
                !evidenceAdapter.HasActiveDelivery)
                return false;

            if (!FieldingBallControlPolicy.TryChooseRunOutDecision(runnerIsCommitting,
                runnerTimeToCrease, directThrowTimeToWicket, relayThrowTimeToWicket,
                relayAvailable, safetyMargin, out RunOutFieldingDecision decision))
                return false;

            switch (decision)
            {
                case RunOutFieldingDecision.DirectThrow:
                    return TryPressureThrowAtNearestWicket(fielder, pressure);
                case RunOutFieldingDecision.RelayThrow:
                    return TryBeginRelayThrow(fielder);
                default:
                    return false;
            }
        }

        public bool TryThrowAtNearestWicket(FielderBallControlController fielder)
        {
            if (fielder == null || !fielder.HasPossession) return false;
            Transform target = SelectNearestWicket(fielder.transform.position);
            return target != null && fielder.TryThrowAt(target);
        }

        /// <summary>
        /// Releases a possession throw toward the nearer wicket using a normalized pressure
        /// rating. This records throw evidence only; wicket/run-out adjudication remains separate.
        /// </summary>
        public bool TryPressureThrowAtNearestWicket(FielderBallControlController fielder, float pressure)
        {
            if (fielder == null || !fielder.HasPossession ||
                evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery)
                return false;
            Transform target = SelectNearestWicket(fielder.transform.position);
            return target != null && fielder.TryThrowAt(target, pressure);
        }

        /// <summary>Executes a keeper stumping attempt at the striker's end only.</summary>
        public bool TryStumping(FielderBallControlController wicketkeeper)
        {
            return wicketkeeper != null && wicketkeeper.IsWicketkeeper && strikerEndWicket != null &&
                wicketkeeper.TryStumpAt(strikerEndWicket);
        }

        public Transform SelectNearestWicket(Vector3 fromPosition)
        {
            if (strikerEndWicket == null) return bowlerEndWicket;
            if (bowlerEndWicket == null) return strikerEndWicket;
            float strikerDistance = (strikerEndWicket.position - fromPosition).sqrMagnitude;
            float bowlerDistance = (bowlerEndWicket.position - fromPosition).sqrMagnitude;
            return strikerDistance <= bowlerDistance ? strikerEndWicket : bowlerEndWicket;
        }

        public void StopFielding()
        {
            ClearPendingRelay();
            if (positioningCoordinator != null) positioningCoordinator.StopFieldingMovement();
            if (activeFielders == null) return;
            foreach (FielderChaseController fielder in activeFielders)
            {
                if (fielder == null) continue;
                FielderBallControlController control = fielder.GetComponent<FielderBallControlController>();
                if (control != null) control.CancelPossession();
            }
        }

        private void OnDisable()
        {
            StopFielding();
        }
    }
}