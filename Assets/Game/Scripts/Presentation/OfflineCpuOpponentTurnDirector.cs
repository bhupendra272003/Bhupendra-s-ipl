using UnityEngine;
using IPLLegends.Players;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Drives the offline opponent through the same command and physics path as touch input.
    /// It only chooses commands; MatchFlowCoordinator, ball physics and adjudication remain authoritative.
    /// Assign the opponent franchise ID and the expected batter contact point in the match scene.
    /// </summary>
    public sealed class OfflineCpuOpponentTurnDirector : MonoBehaviour
    {
        [Header("Match references")]
        [SerializeField] private MatchFlowCoordinator coordinator;
        [SerializeField] private MatchInputRouter inputRouter;
        [SerializeField] private BowlingDeliveryLaunchController bowlingLauncher;
        [SerializeField] private Transform batterContactPoint;
        [SerializeField] private BattingContactController battingContact;
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private FielderChaseController[] fielders;

        [Header("Opponent configuration")]
        [SerializeField] private string cpuTeamId;
        [SerializeField, Min(0f)] private float bowlingDecisionDelay = 0.35f;
        [SerializeField, Min(0.01f)] private float shotInputLeadSeconds = 0.14f;
        [SerializeField, Range(0f, 1f)] private float pitchGrip01 = 0.5f;
        [SerializeField, Range(1, 3)] private int cpuMaximumRunsPerShot = 3;

        private float nextBowlingDecisionTime;

        public bool ConfigureCpuTeam(string teamId)
        {
            if (coordinator == null || string.IsNullOrWhiteSpace(teamId) ||
                (teamId != coordinator.CurrentBattingTeamId && teamId != coordinator.CurrentBowlingTeamId))
                return false;
            cpuTeamId = teamId.Trim();
            ScheduleBowlingTurn();
            return true;
        }
        private bool attemptedBowlingThisTurn;
        private bool shotQueuedForDelivery;

        private void Awake()
        {
            if (coordinator == null) coordinator = GetComponent<MatchFlowCoordinator>();
            if (coordinator == null) coordinator = FindObjectOfType<MatchFlowCoordinator>();
            if (inputRouter == null) inputRouter = FindObjectOfType<MatchInputRouter>();
            if (bowlingLauncher == null) bowlingLauncher = FindObjectOfType<BowlingDeliveryLaunchController>();
            if (battingContact == null) battingContact = FindObjectOfType<BattingContactController>();
            if (evidenceAdapter == null) evidenceAdapter = FindObjectOfType<FieldingEvidenceSceneAdapter>();
        }

        private void OnEnable()
        {
            if (coordinator != null) coordinator.StateChanged += HandleStateChanged;
            if (bowlingLauncher != null) bowlingLauncher.DeliveryLaunched += HandleDeliveryLaunched;
            if (battingContact != null) battingContact.ShotContactResolved += HandleCpuShotContact;
        }

        private void Start()
        {
            if (coordinator != null && coordinator.State == IPLLegends.Rules.MatchFlowState.ReadyForDelivery)
                ScheduleBowlingTurn();
        }

        private void OnDisable()
        {
            if (coordinator != null) coordinator.StateChanged -= HandleStateChanged;
            if (bowlingLauncher != null) bowlingLauncher.DeliveryLaunched -= HandleDeliveryLaunched;
            if (battingContact != null) battingContact.ShotContactResolved -= HandleCpuShotContact;
        }

        private void Update()
        {
            if (coordinator == null || string.IsNullOrWhiteSpace(cpuTeamId)) return;

            if (IsCpuBattingTurn() &&
                (coordinator.State == IPLLegends.Rules.MatchFlowState.AwaitingBatterChange ||
                 coordinator.State == IPLLegends.Rules.MatchFlowState.AwaitingBatterAndBowlerChange))
                TrySelectCpuBatter();

            if (IsCpuBowlingTurn() &&
                (coordinator.State == IPLLegends.Rules.MatchFlowState.AwaitingBowlerChange ||
                 coordinator.State == IPLLegends.Rules.MatchFlowState.AwaitingBatterAndBowlerChange))
                TrySelectCpuBowler();

            if (coordinator.State == IPLLegends.Rules.MatchFlowState.ReadyForDelivery &&
                IsCpuBowlingTurn() && !attemptedBowlingThisTurn &&
                Time.unscaledTime >= nextBowlingDecisionTime)
            {
                attemptedBowlingThisTurn = true;
                TryReleaseCpuDelivery();
            }

            if (coordinator.State == IPLLegends.Rules.MatchFlowState.BallInFlight &&
                IsCpuBattingTurn() && !shotQueuedForDelivery)
                TryQueueCpuShotAtContactWindow();

            TryContinueCpuRunning();
        }

        private void HandleStateChanged(IPLLegends.Rules.MatchFlowState state)
        {
            if (state == IPLLegends.Rules.MatchFlowState.ReadyForDelivery)
                ScheduleBowlingTurn();
            if (state == IPLLegends.Rules.MatchFlowState.BallInFlight)
                shotQueuedForDelivery = false;
        }

        private void ScheduleBowlingTurn()
        {
            attemptedBowlingThisTurn = false;
            nextBowlingDecisionTime = Time.unscaledTime + bowlingDecisionDelay;
        }

        private void HandleCpuShotContact(ShotContactResult contact)
        {
            if (!IsCpuBattingTurn() || evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery)
                return;

            Vector3 ballPosition = bowlingLauncher != null && bowlingLauncher.Ball != null &&
                bowlingLauncher.Ball.Body != null
                ? bowlingLauncher.Ball.Body.position : Vector3.zero;
            float nearestFielderDistance = 100f;
            if (fielders != null)
            {
                foreach (FielderChaseController fielder in fielders)
                {
                    if (fielder == null) continue;
                    float distance = Vector3.Distance(fielder.transform.position, ballPosition);
                    if (distance < nearestFielderDistance) nearestFielderDistance = distance;
                }
            }

            bool boundaryLikely = contact.OutgoingVelocity.magnitude >= 28f;
            if (OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(
                contact, nearestFielderDistance, coordinator.Score.wickets, boundaryLikely))
                evidenceAdapter.ReportRunStarted();
        }


        /// <summary>
        /// Requests a further single run only after the previous run is complete and
        /// current loose-ball/nearest-fielder evidence still clears the conservative gate.
        /// </summary>
        private void TryContinueCpuRunning()
        {
            if (!IsCpuBattingTurn() || evidenceAdapter == null ||
                !evidenceAdapter.HasActiveDelivery ||
                evidenceAdapter.HasCatchEvidence || evidenceAdapter.HasWicketBreakEvidence ||
                evidenceAdapter.SceneBoundaryResult.HasValue)
                return;

            IPLLegends.Rules.MatchFlowState state = coordinator.State;
            bool deliveryLive = state == IPLLegends.Rules.MatchFlowState.BallInFlight ||
                state == IPLLegends.Rules.MatchFlowState.AwaitingAdjudication;
            if (!deliveryLive) return;

            BatterRunningState running = evidenceAdapter.RunningState;
            if (running == null || running.AttemptState != RunningAttemptState.Completed)
                return;

            Rigidbody ballBody = bowlingLauncher != null && bowlingLauncher.Ball != null
                ? bowlingLauncher.Ball.Body : null;
            if (ballBody == null || ballBody.isKinematic) return;

            bool fielderHasPossession = false;
            float nearestFielderDistance = float.PositiveInfinity;
            if (fielders != null)
            {
                foreach (FielderChaseController fielder in fielders)
                {
                    if (fielder == null) continue;
                    float distance = Vector3.Distance(fielder.transform.position, ballBody.position);
                    if (!float.IsNaN(distance) && !float.IsInfinity(distance) &&
                        distance < nearestFielderDistance)
                        nearestFielderDistance = distance;

                    FielderBallControlController control = fielder.GetComponent<FielderBallControlController>();
                    if (control != null && control.HasPossession)
                        fielderHasPossession = true;
                }
            }

            if (!OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                running.CompletedRuns, cpuMaximumRunsPerShot, deliveryLive,
                evidenceAdapter.SceneBoundaryResult.HasValue, fielderHasPossession,
                nearestFielderDistance, ballBody.velocity.magnitude))
                return;

            if (evidenceAdapter.ReportRunStarted())
                Debug.Log("CPU batting: continuing for another run; completed runs = " +
                    running.CompletedRuns + ".");
        }

        private void HandleDeliveryLaunched(BowlingDeliveryCommand ignored)
        {
            shotQueuedForDelivery = false;
        }

        private bool IsCpuBattingTurn() =>
            string.Equals(coordinator.CurrentBattingTeamId, cpuTeamId, System.StringComparison.Ordinal);

        private bool IsCpuBowlingTurn() =>
            string.Equals(coordinator.CurrentBowlingTeamId, cpuTeamId, System.StringComparison.Ordinal);

        private void TrySelectCpuBatter()
        {
            if (!coordinator.TryGetNextCpuBatter(out PlayerRecord replacement)) return;
            if (!coordinator.SetNextBatter(replacement.playerId, replacement.displayName))
                Debug.LogWarning("CPU batter substitution was rejected by the authoritative match flow.");
        }

        private void TrySelectCpuBowler()
        {
            if (!coordinator.TryGetNextCpuBowler(out PlayerRecord replacement)) return;
            if (!coordinator.SetNextBowler(replacement.playerId, replacement.displayName))
                Debug.LogWarning("CPU bowler substitution was rejected by the authoritative match flow.");
        }

        private void TryReleaseCpuDelivery()
        {
            PlayerRecord batter = coordinator.ActiveStriker;
            PlayerRecord bowler = coordinator.ActiveBowler;
            if (batter == null || bowler == null) return;

            InningsSnapshot score = coordinator.Score;
            int totalLegalBalls = score.totalOvers * 6;
            int legalBallsRemaining = Mathf.Max(0, totalLegalBalls - score.legalBalls);
            float oversRemaining = legalBallsRemaining / 6f;
            float requiredRunRate = oversRemaining > 0.001f && score.target > 0
                ? Mathf.Max(0f, (score.target - score.runs) / oversRemaining)
                : 7.5f;
            int bowlerOverLimit = coordinator.InningsOvers == 5 ? 1 :
                coordinator.InningsOvers == 10 ? 2 : 4;
            int bowlerOversUsed = coordinator.GetBowlerLegalBalls(bowler.playerId) / 6;

            if (!OfflineOpponentDecisionService.TryCreateBowlingCommand(
                Mathf.Clamp01(batter.attributes.batting / 100f),
                Mathf.Clamp01(batter.attributes.technique / 100f),
                0.5f,
                0.5f,
                pitchGrip01,
                requiredRunRate,
                legalBallsRemaining,
                Mathf.Clamp(10 - score.wickets, 0, 10),
                bowlerOversUsed,
                bowlerOverLimit,
                Time.unscaledTime,
                out BowlingDeliveryCommand command,
                out BowlingRecommendation recommendation))
                return;

            if (!coordinator.TryStartDelivery(command))
                Debug.LogWarning("CPU bowling command was rejected by the authoritative match flow.");
            else
                Debug.Log("CPU bowling: " + recommendation.Reason);
        }

        private void TryQueueCpuShotAtContactWindow()
        {
            if (inputRouter == null || bowlingLauncher == null ||
                bowlingLauncher.Ball == null || batterContactPoint == null)
                return;

            Rigidbody body = bowlingLauncher.Ball.Body;
            if (body == null || body.isKinematic || body.velocity.sqrMagnitude < 0.01f)
                return;

            Vector3 toContact = batterContactPoint.position - body.position;
            float timeToContact = Vector3.Dot(toContact, body.velocity) /
                Mathf.Max(body.velocity.sqrMagnitude, 0.001f);

            // The contact controller evaluates timing against the same 0.14 s lead by default.
            // Queue once inside a narrow window; never force a collision or award a score.
            if (timeToContact > shotInputLeadSeconds || timeToContact < -0.04f)
                return;
            Vector3 closestPoint = body.position + body.velocity * Mathf.Max(0f, timeToContact);
            if ((batterContactPoint.position - closestPoint).sqrMagnitude > 0.75f)
                return;

            PlayerRecord batter = coordinator.ActiveStriker;
            if (batter == null) return;

            InningsSnapshot score = coordinator.Score;
            int totalLegalBalls = score.totalOvers * 6;
            int legalBallsRemaining = Mathf.Max(0, totalLegalBalls - score.legalBalls);
            float oversRemaining = legalBallsRemaining / 6f;
            float requiredRunRate = oversRemaining > 0.001f && score.target > 0
                ? Mathf.Max(0f, (score.target - score.runs) / oversRemaining)
                : 7.5f;
            float boundaryOpportunity = Mathf.Clamp01(body.velocity.magnitude / 35f);

            if (!OfflineOpponentDecisionService.TryCreateBattingCommand(
                requiredRunRate,
                Mathf.Clamp(10 - score.wickets, 0, 10),
                oversRemaining,
                boundaryOpportunity,
                Mathf.Clamp01(batter.attributes.power / 100f),
                Mathf.Clamp01(batter.attributes.technique / 100f),
                ShotDirection.Straight,
                Time.unscaledTime,
                out BattingShotCommand command,
                out BattingShotRecommendation recommendation))
                return;

            shotQueuedForDelivery = true;
            inputRouter.SubmitShotCommand(command);
            Debug.Log("CPU batting: " + recommendation.Reason);
        }

        private void OnValidate()
        {
            cpuTeamId = string.IsNullOrWhiteSpace(cpuTeamId) ? string.Empty : cpuTeamId.Trim();
            shotInputLeadSeconds = Mathf.Max(0.01f, shotInputLeadSeconds);
            pitchGrip01 = Mathf.Clamp01(pitchGrip01);
            cpuMaximumRunsPerShot = Mathf.Clamp(cpuMaximumRunsPerShot, 1,
                OfflineAdditionalRunDecisionPolicy.MaximumRunsPerShot);
        }
    }
}
