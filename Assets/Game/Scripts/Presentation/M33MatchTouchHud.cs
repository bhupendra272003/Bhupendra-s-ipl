using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Builds a lightweight, resolution-independent touch HUD for the M33 graybox.
    /// Commands still travel through the existing panels/router and authoritative match flow.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33MatchTouchHud : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private MatchInputRouter inputRouter;
        [SerializeField] private BattingControlPanel battingPanel;
        [SerializeField] private BowlingControlPanel bowlingPanel;
        [SerializeField] private M33UmpireAdjudicationController umpireController;
        [SerializeField] private DecisionReviewMatchController reviewController;

        private Text scoreLabel;
        private Text phaseLabel;
        private Text targetLabel;
        private GameObject battingGroup;
        private GameObject bowlingGroup;
        private GameObject umpireGroup;
        private Text umpireStatusLabel;
        private Text selectionLabel;
        private Slider powerSlider;
        private RectTransform pitchPad;
        private bool runHeld;
        private Button[] dismissalButtons;
        private Button reviewButton;
        private Button notOutReviewButton;
        private GameObject nextBatterButton;
        private GameObject nextBowlerButton;
        private int replacementBatterNumber = 3;
        private int replacementBowlerNumber = 2;

        private void Awake()
        {
            if (matchFlow == null || inputRouter == null || battingPanel == null || bowlingPanel == null || umpireController == null || reviewController == null)
            {
                Debug.LogError("M33 touch HUD is missing its match flow, input router or control panels.", this);
                enabled = false;
                return;
            }
            Build();
            matchFlow.ScoreUpdated += RefreshScore;
            matchFlow.StateChanged += HandleState;
            umpireController.MessageChanged += HandleUmpireMessage;
            reviewController.MessageChanged += HandleReviewMessage;
            RefreshScore(matchFlow.Score);
            HandleState(matchFlow.State);
        }

        private void Update()
        {
            // Running/crease evidence can change without a match-state transition.
            RefreshReviewControls();
        }

        private void OnDestroy()
        {
            if (matchFlow != null)
            {
                matchFlow.ScoreUpdated -= RefreshScore;
                matchFlow.StateChanged -= HandleState;
            }
            if (umpireController != null) umpireController.MessageChanged -= HandleUmpireMessage;
            if (reviewController != null) reviewController.MessageChanged -= HandleReviewMessage;
        }

        private void Build()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            CanvasScaler scaler = GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            if (FindObjectOfType<EventSystem>() == null)
            {
                GameObject events = new GameObject("M33_EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }

            scoreLabel = MakeText("Score", transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(820f, 76f), 34, TextAnchor.MiddleCenter);
            phaseLabel = MakeText("Phase", transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -94f), new Vector2(820f, 42f), 22, TextAnchor.MiddleCenter);
            targetLabel = MakeText("Target", transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -32f), new Vector2(300f, 54f), 22, TextAnchor.MiddleRight);

            battingGroup = MakePanel("BattingControls", transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 24f), new Vector2(560f, 310f));
            AddButton("DEFEND", battingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(86f, -44f), new Vector2(150f, 70f), () => { battingPanel.SelectDefensive(); UpdateSelection("DEFENSIVE"); });
            AddButton("GROUND", battingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(250f, -44f), new Vector2(150f, 70f), () => { battingPanel.SelectGround(); UpdateSelection("GROUND"); });
            AddButton("LOFT", battingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(414f, -44f), new Vector2(150f, 70f), () => { battingPanel.SelectLoft(); UpdateSelection("LOFT"); });
            AddButton("PLAY SHOT", battingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(168f, -130f), new Vector2(230f, 66f), battingPanel.ConfirmShot);
            AddButton("RUN", battingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(420f, -130f), new Vector2(120f, 66f), StartRun);
            AddButton("CANCEL", battingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(420f, -208f), new Vector2(120f, 54f), CancelRun);
            selectionLabel = MakeText("ShotSelection", battingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(280f, -260f), new Vector2(230f, 40f), 18, TextAnchor.MiddleCenter);
            AddDirectionButtons(battingGroup.transform);

            bowlingGroup = MakePanel("BowlingControls", transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 24f), new Vector2(590f, 350f));
            AddButton("FAST", bowlingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -44f), new Vector2(120f, 62f), () => SelectDelivery(BowlingDeliveryType.Fast));
            AddButton("SWING", bowlingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, -44f), new Vector2(120f, 62f), () => SelectDelivery(BowlingDeliveryType.Swing));
            AddButton("SEAM", bowlingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(356f, -44f), new Vector2(120f, 62f), () => SelectDelivery(BowlingDeliveryType.Seam));
            AddButton("OFF SPIN", bowlingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -116f), new Vector2(120f, 62f), () => SelectDelivery(BowlingDeliveryType.OffSpin));
            AddButton("LEG SPIN", bowlingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, -116f), new Vector2(120f, 62f), () => SelectDelivery(BowlingDeliveryType.LegSpin));
            Text powerText = MakeText("PowerLabel", bowlingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(410f, -116f), new Vector2(150f, 34f), 18, TextAnchor.MiddleCenter);
            powerText.text = "POWER";
            powerSlider = MakeSlider(bowlingGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(410f, -164f), new Vector2(150f, 30f));
            pitchPad = MakeRect("PitchTargetPad", bowlingGroup.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -252f), new Vector2(430f, 112f));
            Image padImage = pitchPad.gameObject.AddComponent<Image>();
            padImage.color = new Color(0.10f, 0.34f, 0.24f, 0.94f);
            pitchPad.gameObject.AddComponent<M33PitchTargetTouch>().Initialize(this);
            Text padHint = MakeText("TargetHint", pitchPad, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(420f, 100f), 18, TextAnchor.MiddleCenter);
            padHint.text = "DRAG TO SET LINE  /  LENGTH";
            AddButton("BOWL", bowlingGroup.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-76f, 70f), new Vector2(130f, 62f), bowlingPanel.ReleaseDelivery);
            nextBatterButton = AddButton("NEXT BATTER", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-145f, -10f), new Vector2(250f, 76f), SelectNextBatter).gameObject;
            nextBowlerButton = AddButton("NEXT BOWLER", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(145f, -10f), new Vector2(250f, 76f), SelectNextBowler).gameObject;

            umpireGroup = MakePanel("UmpireAdjudicationControls", transform, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 480f));
            Text umpireTitle = MakeText("UmpireTitle", umpireGroup.transform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(700f, 48f), 24, TextAnchor.MiddleCenter);
            umpireTitle.text = "UMPIRE / SCOREKEEPER  •  REVIEW THE DELIVERY";
            string[] runLabels = { "DOT", "1 RUN", "2 RUNS", "3 RUNS", "4", "5 RUNS", "6" };
            UnityEngine.Events.UnityAction[] runActions =
            {
                () => SubmitUmpire(umpireController.SubmitDot()),
                () => SubmitUmpire(umpireController.SubmitRuns(1)),
                () => SubmitUmpire(umpireController.SubmitRuns(2)),
                () => SubmitUmpire(umpireController.SubmitRuns(3)),
                () => SubmitUmpire(umpireController.SubmitBoundary(BoundaryResult.Four)),
                () => SubmitUmpire(umpireController.SubmitRuns(5)),
                () => SubmitUmpire(umpireController.SubmitBoundary(BoundaryResult.Six))
            };
            for (int i = 0; i < runLabels.Length; i++)
                AddButton(runLabels[i], umpireGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(12f + i * 108f, -104f), new Vector2(98f, 64f), runActions[i]);
            string[] extraLabels = { "WIDE", "NO BALL", "BYE +1", "LEG BYE +1" };
            UnityEngine.Events.UnityAction[] extraActions =
            {
                () => SubmitUmpire(umpireController.SubmitWide()),
                () => SubmitUmpire(umpireController.SubmitNoBall()),
                () => SubmitUmpire(umpireController.SubmitBye()),
                () => SubmitUmpire(umpireController.SubmitLegBye())
            };
            for (int i = 0; i < extraLabels.Length; i++)
                AddButton(extraLabels[i], umpireGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(116f + i * 142f, -184f), new Vector2(128f, 62f), extraActions[i]);
            string[] dismissalLabels = { "BOWLED", "LBW", "STUMPED", "HIT WICKET" };
            UnityEngine.Events.UnityAction[] dismissalActions =
            {
                () => SubmitUmpire(umpireController.SubmitBowled()),
                BeginLbwReview,
                () => SubmitUmpire(umpireController.SubmitStumped()),
                () => SubmitUmpire(umpireController.SubmitHitWicket())
            };
            dismissalButtons = new Button[dismissalLabels.Length];
            for (int i = 0; i < dismissalLabels.Length; i++)
                dismissalButtons[i] = AddButton(dismissalLabels[i], umpireGroup.transform,
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(12f + i * 192f, -258f), new Vector2(174f, 58f), dismissalActions[i]);
            reviewButton = AddButton("REVIEW LBW", umpireGroup.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -336f), new Vector2(340f, 58f), RequestLbwReview);
            notOutReviewButton = AddButton("LBW NOT OUT  •  REVIEW", umpireGroup.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -402f), new Vector2(380f, 52f), BeginLbwNotOutReview);
            RefreshReviewControls();

            umpireStatusLabel = MakeText("UmpireStatus", umpireGroup.transform, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(730f, 42f), 16, TextAnchor.MiddleCenter);
            umpireStatusLabel.text = "Catch, run-out and boundary evidence is checked automatically";
        }

        private void AddDirectionButtons(Transform parent)
        {
            ShotDirection[] directions = { ShotDirection.Cover, ShotDirection.Straight, ShotDirection.SquareLeg };
            string[] labels = { "COVER", "STRAIGHT", "SQUARE LEG" };
            for (int i = 0; i < directions.Length; i++)
            {
                ShotDirection direction = directions[i];
                AddButton(labels[i], parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(84f + i * 112f, -208f), new Vector2(104f, 48f),
                    () => { battingPanel.SetDirection(direction); UpdateSelection(direction.ToString().ToUpperInvariant()); });
            }
        }

        private void StartRun()
        {
            if (runHeld) return;
            runHeld = true;
            battingPanel.StartRun();
        }

        private void CancelRun()
        {
            if (!runHeld) return;
            runHeld = false;
            battingPanel.CancelRun();
        }

        private void SelectDelivery(BowlingDeliveryType type)
        {
            switch (type)
            {
                case BowlingDeliveryType.Swing: bowlingPanel.SelectSwing(); break;
                case BowlingDeliveryType.Seam: bowlingPanel.SelectSeam(); break;
                case BowlingDeliveryType.OffSpin: bowlingPanel.SelectOffSpin(); break;
                case BowlingDeliveryType.LegSpin: bowlingPanel.SelectLegSpin(); break;
                default: bowlingPanel.SelectFast(); break;
            }
        }

        public void SetPitchTarget(Vector2 normalized)
        {
            bowlingPanel.SetTarget(Mathf.Clamp(normalized.x * 2f - 1f, -1f, 1f), Mathf.Clamp01(normalized.y));
        }

        private void UpdateSelection(string value)
        {
            if (selectionLabel != null) selectionLabel.text = "SELECTED  " + value;
        }

        private void HandleState(MatchFlowState state)
        {
            bool isReady = state == MatchFlowState.ReadyForDelivery;
            bool isLiveDelivery = state == MatchFlowState.BallInFlight;
            battingGroup.SetActive(isLiveDelivery);
            bowlingGroup.SetActive(isReady);
            nextBatterButton.SetActive(state == MatchFlowState.AwaitingBatterChange ||
                                       state == MatchFlowState.AwaitingBatterAndBowlerChange);
            nextBowlerButton.SetActive(state == MatchFlowState.AwaitingBowlerChange ||
                                       state == MatchFlowState.AwaitingBatterAndBowlerChange);
            umpireGroup.SetActive(state == MatchFlowState.AwaitingAdjudication);
            RefreshReviewControls();
            phaseLabel.text = state == MatchFlowState.ReadyForDelivery ? "BOWLING  •  SET YOUR DELIVERY" :
                state == MatchFlowState.BallInFlight ? "BATTING  •  TIME YOUR SHOT" :
                state == MatchFlowState.AwaitingAdjudication ? "BALL SETTLED  •  UMPIRE DECISION REQUIRED" :
                state == MatchFlowState.AwaitingBatterChange || state == MatchFlowState.AwaitingBatterAndBowlerChange ? "SQUAD CHANGE REQUIRED" :
                state == MatchFlowState.AwaitingBowlerChange ? "OVER COMPLETE  •  CHANGE BOWLER" : "INNINGS COMPLETE";
            if (!isLiveDelivery) CancelRun();
        }

        private void SubmitUmpire(bool accepted)
        {
            if (umpireStatusLabel != null)
                umpireStatusLabel.text = umpireController.LastMessage;
        }

        private void HandleUmpireMessage(string message)
        {
            if (umpireStatusLabel != null) umpireStatusLabel.text = message;
            RefreshReviewControls();
        }

        private void HandleReviewMessage(string message)
        {
            if (umpireStatusLabel != null) umpireStatusLabel.text = message;
            RefreshReviewControls();
        }

        private void BeginLbwReview()
        {
            if (!reviewController.TryOpenLbwOutReviewWindow(out string error) &&
                umpireStatusLabel != null)
                umpireStatusLabel.text = "Not recorded: " + error;
            RefreshReviewControls();
        }

        private void BeginLbwNotOutReview()
        {
            if (!reviewController.TryOpenLbwNotOutReviewWindow(out string error) &&
                umpireStatusLabel != null)
                umpireStatusLabel.text = "Not recorded: " + error;
            RefreshReviewControls();
        }

        private void RequestLbwReview()
        {
            if (!reviewController.TryRequestReviewForEligibleTeam(out string error) &&
                umpireStatusLabel != null)
                umpireStatusLabel.text = "Not recorded: " + error;
            RefreshReviewControls();
        }

        private void RefreshReviewControls()
        {
            if (reviewController == null || reviewButton == null) return;
            bool reviewOpen = reviewController.IsReviewWindowOpen;
            reviewButton.gameObject.SetActive(reviewOpen);
            reviewButton.interactable = reviewOpen && reviewController.CanRequestForEligibleTeam;
            Text label = reviewButton.GetComponentInChildren<Text>();
            if (label != null) label.text = reviewController.ReviewButtonLabel;
            if (umpireGroup != null)
            {
                foreach (Button button in umpireGroup.GetComponentsInChildren<Button>(true))
                    if (button != null && button != reviewButton)
                        button.interactable = !reviewOpen;
            }
            if (!reviewOpen) RefreshDismissalControls();
        }

        private void RefreshDismissalControls()
        {
            bool canDismiss = umpireController != null && umpireController.CanSubmitNonFieldingDismissal;
            if (dismissalButtons != null)
                for (int i = 0; i < dismissalButtons.Length; i++)
                    if (dismissalButtons[i] != null) dismissalButtons[i].interactable = canDismiss;
            if (notOutReviewButton != null)
                notOutReviewButton.interactable = canDismiss;
        }

        private void SelectNextBatter()
        {
            string id = "batter_" + replacementBatterNumber.ToString("00");
            if (matchFlow.SetNextBatter(id, "Batter " + replacementBatterNumber))
                replacementBatterNumber++;
        }

        private void SelectNextBowler()
        {
            string id = "bowler_" + replacementBowlerNumber.ToString("00");
            if (matchFlow.SetNextBowler(id, "Bowler " + replacementBowlerNumber))
                replacementBowlerNumber++;
        }

        private void RefreshScore(InningsSnapshot score)
        {
            scoreLabel.text = score.runs + "/" + score.wickets + "   " +
                (score.legalBalls / 6) + "." + (score.legalBalls % 6) + " OVERS";
            targetLabel.text = matchFlow.Score.isComplete ? "INNINGS COMPLETE" :
                (score.target > 0 ? "TARGET  " + score.target : "INNINGS 1");
        }

        private static GameObject MakePanel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = MakeRect(name, parent, anchor, pivot, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.035f, 0.055f, 0.09f, 0.88f);
            return rect.gameObject;
        }

        private static Button AddButton(string label, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = MakeRect(label.Replace(" ", "") + "Button", parent, anchor, pivot, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.12f, 0.36f, 0.62f, 0.98f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Text text = MakeText("Label", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, size - new Vector2(12f, 8f), 20, TextAnchor.MiddleCenter);
            text.text = label;
            return button;
        }

        private static Slider MakeSlider(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = MakeRect("PowerSlider", parent, anchor, pivot, position, size);
            Image background = rect.gameObject.AddComponent<Image>();
            background.color = new Color(0.2f, 0.24f, 0.3f, 1f);
            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(rect, false);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.2f, 0.7f, 0.5f, 1f);
            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(rect, false);
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(24f, 34f);
            handle.GetComponent<Image>().color = Color.white;
            Slider slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fillRect; slider.handleRect = handleRect; slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight; slider.minValue = 0.1f; slider.maxValue = 1f; slider.value = 0.75f;
            return slider;
        }

        private static Text MakeText(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            RectTransform rect = MakeRect(name, parent, anchor, pivot, position, size);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }

    public sealed class M33PitchTargetTouch : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private M33MatchTouchHud owner;
        public void Initialize(M33MatchTouchHud hud) { owner = hud; }
        public void OnPointerDown(PointerEventData eventData) { UpdateTarget(eventData); }
        public void OnDrag(PointerEventData eventData) { UpdateTarget(eventData); }
        private void UpdateTarget(PointerEventData eventData)
        {
            RectTransform rect = transform as RectTransform;
            if (owner != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position,
                eventData.pressEventCamera, out Vector2 local))
            {
                Rect bounds = rect.rect;
                owner.SetPitchTarget(new Vector2(Mathf.InverseLerp(bounds.xMin, bounds.xMax, local.x),
                    Mathf.InverseLerp(bounds.yMin, bounds.yMax, local.y)));
            }
        }
    }
}