using System;
using System.Collections.Generic;
using IPLLegends.Players;
using IPLLegends.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Inspector-wired Impact Player picker. The rules service owns eligibility and substitution state;
    /// the match coordinator must subscribe to SubstitutionApplied to update live player slots.
    /// </summary>
    public sealed class ImpactPlayerSelectionPanel : MonoBehaviour
    {
        [SerializeField] private Dropdown incomingPlayerDropdown;
        [SerializeField] private Dropdown replacedPlayerDropdown;
        [SerializeField] private Button applyButton;
        [SerializeField] private Text eligibilityText;
        [SerializeField] private Text statusText;

        private ImpactPlayerRuleset rules;
        private ImpactPlayerTeamState teamState;
        private ImpactSubstitutionWindow window;
        private int inningsNumber = 1;
        private int currentOverNumber;
        private int oversPerSide = 20;
        private readonly List<PlayerRecord> incomingOptions = new List<PlayerRecord>();
        private readonly List<string> replacedOptions = new List<string>();
        private readonly Dictionary<string, PlayerRecord> playersById = new Dictionary<string, PlayerRecord>();
        private bool configured;
        private bool rebuildingOptions;
        private bool listenersBound;

        public event Func<PlayerRecord, string, ImpactPlayerDecision, bool> SubstitutionPreflight;
        public event Action<PlayerRecord, string, ImpactPlayerDecision> SubstitutionApplied;

        private void Awake()
        {
            BindUiListeners();
            SetStatus("Select a nominated substitute and a current XI player.");
            SetEligibility("Waiting for match and roster data.");
            if (applyButton != null) applyButton.interactable = false;
        }

        private void OnDestroy()
        {
            UnbindUiListeners();
        }

        private void BindUiListeners()
        {
            if (listenersBound) UnbindUiListeners();
            if (applyButton != null) applyButton.onClick.AddListener(ApplySelection);
            if (incomingPlayerDropdown != null) incomingPlayerDropdown.onValueChanged.AddListener(OnSelectionChanged);
            if (replacedPlayerDropdown != null) replacedPlayerDropdown.onValueChanged.AddListener(OnSelectionChanged);
            listenersBound = true;
        }

        private void UnbindUiListeners()
        {
            if (applyButton != null) applyButton.onClick.RemoveListener(ApplySelection);
            if (incomingPlayerDropdown != null) incomingPlayerDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            if (replacedPlayerDropdown != null) replacedPlayerDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            listenersBound = false;
        }

        public void Configure(ImpactPlayerRuleset ruleset, ImpactPlayerTeamState state, IList<PlayerRecord> roster,
            ImpactSubstitutionWindow substitutionWindow, int currentInnings, int currentOver, int matchOvers)
        {
            rules = ruleset;
            teamState = state;
            window = substitutionWindow;
            inningsNumber = currentInnings;
            currentOverNumber = currentOver;
            oversPerSide = matchOvers;
            playersById.Clear();
            incomingOptions.Clear();
            replacedOptions.Clear();

            if (roster != null)
            {
                foreach (PlayerRecord player in roster)
                {
                    if (player == null || string.IsNullOrWhiteSpace(player.playerId)) continue;
                    if (!playersById.ContainsKey(player.playerId))
                        playersById.Add(player.playerId, player);
                }
            }

            configured = rules != null && state != null;
            BindUiListeners();
            RebuildOptions();
            RefreshEligibility();
            SetStatus(configured ? "Impact Player selection ready." : "Impact Player panel requires rules and team state.");
        }

        /// <summary>Update the allowed stoppage and innings/over context before the next selection.</summary>
        public void SetMatchContext(ImpactSubstitutionWindow substitutionWindow, int currentInnings,
            int currentOver, int matchOvers)
        {
            window = substitutionWindow;
            inningsNumber = currentInnings;
            currentOverNumber = currentOver;
            oversPerSide = matchOvers;
            RefreshEligibility();
        }

        /// <summary>Rebuilds available options after a lineup or nominated-substitute list change.</summary>
        public void RefreshOptions()
        {
            RebuildOptions();
            RefreshEligibility();
        }

        private void RebuildOptions()
        {
            incomingOptions.Clear();
            replacedOptions.Clear();
            if (teamState != null)
            {
                if (teamState.nominatedSubstituteIds != null &&
                    teamState.usedSubstituteIds != null && teamState.playingXIPlayerIds != null)
                {
                    foreach (string id in teamState.nominatedSubstituteIds)
                    {
                        PlayerRecord player;
                        if (string.IsNullOrWhiteSpace(id) || teamState.usedSubstituteIds.Contains(id) ||
                            teamState.playingXIPlayerIds.Contains(id) || !playersById.TryGetValue(id, out player))
                            continue;
                        incomingOptions.Add(player);
                    }
                }

                if (teamState.playingXIPlayerIds != null)
                {
                    foreach (string id in teamState.playingXIPlayerIds)
                    {
                        if (!string.IsNullOrWhiteSpace(id) && playersById.ContainsKey(id))
                            replacedOptions.Add(id);
                    }
                }
            }

            rebuildingOptions = true;
            if (incomingPlayerDropdown != null)
            {
                var labels = new List<string> { "Select nominated substitute" };
                foreach (PlayerRecord player in incomingOptions)
                    labels.Add(FormatPlayer(player));
                incomingPlayerDropdown.ClearOptions();
                incomingPlayerDropdown.AddOptions(labels);
                incomingPlayerDropdown.value = 0;
                incomingPlayerDropdown.RefreshShownValue();
            }

            if (replacedPlayerDropdown != null)
            {
                var labels = new List<string> { "Select player to replace" };
                foreach (string id in replacedOptions)
                {
                    PlayerRecord player;
                    labels.Add(playersById.TryGetValue(id, out player) ? FormatPlayer(player) : id);
                }
                replacedPlayerDropdown.ClearOptions();
                replacedPlayerDropdown.AddOptions(labels);
                replacedPlayerDropdown.value = 0;
                replacedPlayerDropdown.RefreshShownValue();
            }
            rebuildingOptions = false;
        }

        private void OnSelectionChanged(int ignored)
        {
            if (!rebuildingOptions) RefreshEligibility();
        }

        public void RefreshEligibility()
        {
            if (!configured || rules == null || teamState == null)
            {
                SetEligibility("No match rules or team state are configured.");
                if (applyButton != null) applyButton.interactable = false;
                return;
            }

            PlayerRecord incoming = GetSelectedIncoming();
            string outgoingId = GetSelectedReplacement();
            PlayerRecord outgoing;
            if (incoming == null || string.IsNullOrWhiteSpace(outgoingId) ||
                !playersById.TryGetValue(outgoingId, out outgoing))
            {
                SetEligibility("Choose one nominated substitute and one current XI player.");
                if (applyButton != null) applyButton.interactable = false;
                return;
            }

            ImpactPlayerDecision decision = ImpactPlayerSubstitutionService.Validate(
                rules, teamState, BuildRequest(incoming, outgoingId, outgoing));
            SetEligibility(decision.reason);
            if (applyButton != null) applyButton.interactable = decision.isAllowed;
        }

        public void ApplySelection()
        {
            if (!configured) return;
            PlayerRecord incoming = GetSelectedIncoming();
            string outgoingId = GetSelectedReplacement();
            PlayerRecord outgoing;
            if (incoming == null || string.IsNullOrWhiteSpace(outgoingId) ||
                !playersById.TryGetValue(outgoingId, out outgoing))
            {
                RefreshEligibility();
                return;
            }

            ImpactPlayerRequest request = BuildRequest(incoming, outgoingId, outgoing);
            ImpactPlayerDecision preview = ImpactPlayerSubstitutionService.Validate(rules, teamState, request);
            if (!preview.isAllowed)
            {
                SetEligibility(preview.reason);
                if (applyButton != null) applyButton.interactable = false;
                return;
            }
            if (!CanProceedWithMatchBridge(incoming, outgoingId, preview))
            {
                SetEligibility("The live match cannot apply this substitution at the current state or stoppage.");
                if (applyButton != null) applyButton.interactable = false;
                return;
            }

            ImpactPlayerDecision decision;
            if (!ImpactPlayerSubstitutionService.Apply(rules, teamState, request, out decision))
            {
                SetEligibility(decision == null ? "Substitution was rejected." : decision.reason);
                if (applyButton != null) applyButton.interactable = false;
                return;
            }

            // Domain state is now committed. The match coordinator must update its active XI/fielding references.
            SubstitutionApplied?.Invoke(incoming, outgoingId, decision);
            SetStatus("Impact Player registered: " + FormatPlayer(incoming) +
                ". Match lineup coordinator must now update live player references.");
            RebuildOptions();
            RefreshEligibility();
            if (applyButton != null) applyButton.interactable = false;
        }

        private bool CanProceedWithMatchBridge(PlayerRecord incoming, string outgoingId, ImpactPlayerDecision decision)
        {
            if (SubstitutionPreflight == null) return true;
            Delegate[] listeners = SubstitutionPreflight.GetInvocationList();
            foreach (Delegate listener in listeners)
            {
                var preflight = listener as Func<PlayerRecord, string, ImpactPlayerDecision, bool>;
                if (preflight != null && !preflight(incoming, outgoingId, decision)) return false;
            }
            return true;
        }

        private ImpactPlayerRequest BuildRequest(PlayerRecord incoming, string outgoingId, PlayerRecord outgoing)
        {
            return new ImpactPlayerRequest
            {
                incomingPlayer = incoming,
                replacedPlayer = outgoing,
                replacedPlayerId = outgoingId,
                window = window,
                inningsNumber = inningsNumber,
                currentOverNumber = currentOverNumber,
                oversPerSide = oversPerSide,
                replacedPlayerIsOverseas = PlayerEligibilityPolicy.CountsAsOverseas(outgoing.countryCode)
            };
        }

        private PlayerRecord GetSelectedIncoming()
        {
            int index = incomingPlayerDropdown != null ? incomingPlayerDropdown.value - 1 : -1;
            return index >= 0 && index < incomingOptions.Count ? incomingOptions[index] : null;
        }

        private string GetSelectedReplacement()
        {
            int index = replacedPlayerDropdown != null ? replacedPlayerDropdown.value - 1 : -1;
            return index >= 0 && index < replacedOptions.Count ? replacedOptions[index] : null;
        }

        private static string FormatPlayer(PlayerRecord player)
        {
            string name = string.IsNullOrWhiteSpace(player.displayName) ? player.playerId : player.displayName.Trim();
            string country = string.IsNullOrWhiteSpace(player.countryCode) ? "Unknown" : player.countryCode.Trim().ToUpperInvariant();
            return name + " (" + country + ") — " + player.role;
        }

        private void SetEligibility(string value)
        {
            if (eligibilityText != null) eligibilityText.text = value ?? string.Empty;
        }

        private void SetStatus(string value)
        {
            if (statusText != null) statusText.text = value ?? string.Empty;
        }
    }
}