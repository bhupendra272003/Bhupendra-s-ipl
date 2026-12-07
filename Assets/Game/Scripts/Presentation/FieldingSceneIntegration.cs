using UnityEngine;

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

        private FielderChaseController[] activeFielders;
        public FielderChaseController[] ActiveFielders => activeFielders;
        public int ActiveFielderCount => activeFielders == null ? 0 : activeFielders.Length;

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
                if (Application.isPlaying) Destroy(old.gameObject);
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

        public bool TryThrowAtNearestWicket(FielderBallControlController fielder)
        {
            if (fielder == null || !fielder.HasPossession) return false;
            Transform target = SelectNearestWicket(fielder.transform.position);
            return target != null && fielder.TryThrowAt(target);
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