using System;
using System.Collections.Generic;
using IPLLegends.Players;
using IPLLegends.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>Offline uGUI picker. The live lineup owner subscribes to SubstitutionApplied.</summary>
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
        private int inningsNumber, currentOverNumber, oversPerSide;
        private readonly List<PlayerRecord> incomingOptions = new List<PlayerRecord>();
        private readonly List<string> replacedOptions = new List<string>();
        private readonly Dictionary<string, PlayerRecord> playersById = new Dictionary<string, PlayerRecord>();
        public event Action<PlayerRecord, string, ImpactPlayerDecision> SubstitutionApplied;

        private void Awake()
        {
            if (applyButton != null) applyButton.onClick.AddListener(ApplySelection);
            if (incomingPlayerDropdown != null) incomingPlayerDropdown.onValueChanged.AddListener(OnSelectionChanged);
            if (replacedPlayerDropdown != null) replacedPlayerDropdown.onValueChanged.AddListener(OnSelectionChanged);
            SetStatus("Select a nominated substitute and a player to replace.");
        }

        private void OnDestroy()
        {
            if (applyButton != null) applyButton.onClick.RemoveListener(ApplySelection);
            if (incomingPlayerDropdown != null) incomingPlayerDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            if (replacedPlayerDropdown != null) replacedPlayerDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
        }

        private void OnSelectionChanged(int _) => RefreshEligibility();

        public void Configure(ImpactPlayerRuleset ruleset, ImpactPlayerTeamState state, IList<PlayerRecord> roster,
            ImpactSubstitutionWindow substitutionWindow, int currentInnings, int currentOver, int matchOvers)
        {
            rules = ruleset; teamState = state; window = substitutionWindow;
            inningsNumber = currentInnings; currentOverNumber = currentOver; oversPerSide = matchOvers;
            incomingOptions.Clear(); replacedOptions.Clear(); playersById.Clear();
            if (roster != null) foreach (var player in roster)
                if (player != null && !string.IsNullOrWhiteSpace(player.playerId)) playersById[player.playerId] = player;
            if (state != null && state.nominatedSubstituteIds != null)
                foreach (var id in state.nominatedSubstituteIds)
                    if (playersById.TryGetValue(id, out var player) && state.usedSubstituteIds != null &&
                        !state.usedSubstituteIds.Contains(id) && state.playingXIPlayerIds != null && !state.playingXIPlayerIds.Contains(id)) incomingOptions.Add(player);
            if (state != null && state.playingXIPlayerIds != null)
                foreach (var id in state.playingXIPlayerIds) if (!string.IsNullOrWhiteSpace(id)) replacedOptions.Add(id);
            RefreshDropdowns(); RefreshEligibility();
        }

        public void RefreshEligibility()
        {
            if (rules == null || teamState == null || incomingOptions.Count == 0 || replacedOptions.Count == 0)
            { SetEligibility("No eligible selection is currently available."); if (applyButton != null) applyButton.interactable = false; return; }
            PlayerRecord incoming = GetSelectedIncoming();
            string replaced = GetSelectedReplacement();
            if (incoming == null || string.IsNullOrWhiteSpace(replaced) || !playersById.ContainsKey(replaced))
            {
                SetEligibility("The selected incoming or outgoing player is missing from the verified roster.");
                if (applyButton != null) applyButton.interactable = false;
                return;
            }
            var request = BuildRequest(incoming, replaced);
            var decision = ImpactPlayerSubstitutionService.Validate(rules, teamState, request);
            SetEligibility(decision.reason); if (applyButton != null) applyButton.interactable = decision.isAllowed;
        }

        private void RefreshDropdowns()
        {
            if (incomingPlayerDropdown != null)
            {
                incomingPlayerDropdown.ClearOptions(); var labels = new List<string>();
                foreach (var player in incomingOptions) labels.Add(player.displayName + " (" + player.countryCode + ")");
                incomingPlayerDropdown.AddOptions(labels); incomingPlayerDropdown.value = 0; incomingPlayerDropdown.RefreshShownValue();
            }
            if (replacedPlayerDropdown != null)
            {
                replacedPlayerDropdown.ClearOptions(); var labels = new List<string>();
                foreach (var id in replacedOptions) { PlayerRecord p; labels.Add(playersById.TryGetValue(id, out p) ? p.displayName : id); }
                replacedPlayerDropdown.AddOptions(labels); replacedPlayerDropdown.value = 0; replacedPlayerDropdown.RefreshShownValue();
            }
        }

        private void ApplySelection()
        {
            PlayerRecord incoming = GetSelectedIncoming(); string replaced = GetSelectedReplacement();
            if (incoming == null || string.IsNullOrWhiteSpace(replaced) || !playersById.ContainsKey(replaced)) return;
            var request = BuildRequest(incoming, replaced); ImpactPlayerDecision decision;
            if (!ImpactPlayerSubstitutionService.Apply(rules, teamState, request, out decision))
            { SetStatus(decision.reason); RefreshEligibility(); return; }
            SetStatus("Impact Player registered: " + incoming.displayName + ". Update live XI/fielding references now.");
            if (applyButton != null) applyButton.interactable = false;
            SubstitutionApplied?.Invoke(incoming, replaced, decision);
            // Keep the picker consistent with the state already committed by the rules service.
            incomingOptions.RemoveAll(p => p == null || p.playerId == incoming.playerId);
            replacedOptions.Remove(replaced);
            replacedOptions.Add(incoming.playerId);
            RefreshDropdowns();
            RefreshEligibility();
        }

        private ImpactPlayerRequest BuildRequest(PlayerRecord incoming, string replaced)
        {
            return new ImpactPlayerRequest { incomingPlayer = incoming, replacedPlayerId = replaced, window = window,
                inningsNumber = inningsNumber, currentOverNumber = currentOverNumber, oversPerSide = oversPerSide,
                replacedPlayerIsOverseas = IsOverseas(replaced) };
        }
        private PlayerRecord GetSelectedIncoming() { int i = incomingPlayerDropdown != null ? incomingPlayerDropdown.value : 0; return i >= 0 && i < incomingOptions.Count ? incomingOptions[i] : null; }
        private string GetSelectedReplacement() { int i = replacedPlayerDropdown != null ? replacedPlayerDropdown.value : 0; return i >= 0 && i < replacedOptions.Count ? replacedOptions[i] : null; }
        private bool IsOverseas(string id) { PlayerRecord p; return playersById.TryGetValue(id, out p) && PlayerEligibilityPolicy.CountsAsOverseas(p.countryCode); }
        private void SetEligibility(string value) { if (eligibilityText != null) eligibilityText.text = value ?? string.Empty; }
        private void SetStatus(string value) { if (statusText != null) statusText.text = value ?? string.Empty; }
    }
}