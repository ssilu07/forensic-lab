using System;
using System.Collections.Generic;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.Deduction
{
    [Serializable]
    public class EvidenceSuspectLink
    {
        public string evidenceId;
        public string suspectId;
        public bool isScientificallyValid;
    }

    /// <summary>
    /// Interactive Deduction Corkboard Controller.
    /// Links Evidence Cards to Suspect Cards with red string connections, breaks alibis,
    /// and validates the final scientific accusation.
    /// </summary>
    public class DeductionBoardController : MonoBehaviour
    {
        private static DeductionBoardController _instance;

        /// <summary>Also finds the board while it is still switched off, so links made elsewhere are never lost.</summary>
        public static DeductionBoardController Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<DeductionBoardController>(FindObjectsInactive.Include);
                return _instance;
            }
        }

        [Header("3D Corkboard String Container")]
        public Transform stringParent;
        public Material redStringMaterial;

        [Header("Runtime Links")]
        public List<EvidenceSuspectLink> activeLinks = new List<EvidenceSuspectLink>();
        public string selectedEvidenceId;

        public event Action OnLinksUpdated;
        public event Action<string> OnSelectionChanged;
        public event Action<string> OnBoardFeedback;

        private readonly Dictionary<string, LineRenderer> _3dStrings = new Dictionary<string, LineRenderer>();

        private void Awake()
        {
            _instance = this;
        }

        public void SelectEvidenceCard(string evidenceId)
        {
            selectedEvidenceId = evidenceId;
            ForensicAudioManager.Instance?.PlayUVClick();
            var ev = GameStateManager.Instance?.GetEvidence(evidenceId);
            OnSelectionChanged?.Invoke(selectedEvidenceId);
            OnBoardFeedback?.Invoke(ev != null
                ? $"Selected '{ev.title}'. Now tap a Suspect Card to connect red string."
                : "Select a Suspect Card to link.");
        }

        public void ConnectToSuspect(string suspectId)
        {
            if (string.IsNullOrEmpty(selectedEvidenceId))
            {
                OnBoardFeedback?.Invoke("Click an Evidence Card first before connecting to a Suspect.");
                return;
            }

            var ev = GameStateManager.Instance?.GetEvidence(selectedEvidenceId);
            if (ev == null) return;

            if (!ev.isCollected)
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                OnBoardFeedback?.Invoke($"'{ev.title}' has not been tagged yet. Find it at the crime scene ({ev.locationName}) first!");
                selectedEvidenceId = null;
                OnSelectionChanged?.Invoke(null);
                return;
            }

            if (!ev.isAnalyzed)
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                OnBoardFeedback?.Invoke($"'{ev.title}' has not been scientifically analyzed in the Lab yet!");
                selectedEvidenceId = null;
                return;
            }

            // Remove existing link for this evidence if re-linked
            activeLinks.RemoveAll(l => l.evidenceId == selectedEvidenceId);

            bool valid = ValidateScientificLink(selectedEvidenceId, suspectId);
            activeLinks.Add(new EvidenceSuspectLink
            {
                evidenceId = selectedEvidenceId,
                suspectId = suspectId,
                isScientificallyValid = valid
            });

            if (valid)
            {
                ForensicAudioManager.Instance?.PlayEvidenceMatched();
                MarkSuspectAlibiBroken(suspectId);
                OnBoardFeedback?.Invoke($"RED STRING LINKED! Scientific proof connects '{ev.title}' to suspect.");
            }
            else
            {
                GameStateManager.Instance?.RecordWrongGuessPenalty();
                OnBoardFeedback?.Invoke($"Weak connection: Lab data for '{ev.title}' does not implicate that suspect.");
            }

            selectedEvidenceId = null;
            OnLinksUpdated?.Invoke();
            GameStateManager.Instance?.SaveCase();
        }

        private bool ValidateScientificLink(string evidenceId, string suspectId)
        {
            var c = GameStateManager.Instance?.activeCase;
            var ev = GameStateManager.Instance?.GetEvidence(evidenceId);
            if (ev != null && !string.IsNullOrEmpty(ev.linkedSuspectId))
            {
                return ev.linkedSuspectId == suspectId;
            }

            if (c == null) return false;
            return evidenceId switch
            {
                "ev_ransom_note" => suspectId == c.chromatographyParams.matchingSuspectId,
                "ev_spatter_cooling" => suspectId == c.mathParams.affectedSuspectId,
                "ev_luminol_blood" => suspectId == c.serologyMatchingSuspectId,
                "ev_copper_powder" => suspectId == c.toxicologyParams.matchingSuspectId,
                "ev_dna_swab" => suspectId == c.dnaMatchingSuspectId,
                "ev_fingerprint_beaker" => suspectId == c.afisMatchingSuspectId,
                _ => false
            };
        }

        private void MarkSuspectAlibiBroken(string suspectId)
        {
            var c = GameStateManager.Instance?.activeCase;
            if (c == null) return;
            foreach (var s in c.suspects)
            {
                if (s.suspectId == suspectId)
                {
                    s.alibiBroken = true;
                    break;
                }
            }
        }

        public int GetValidLinksForSuspect(string suspectId)
        {
            int count = 0;
            foreach (var l in activeLinks)
            {
                if (l.suspectId == suspectId && l.isScientificallyValid) count++;
            }
            return count;
        }

        public void AccuseSuspect(string suspectId)
        {
            var gm = GameStateManager.Instance;
            if (gm == null || gm.activeCase == null) return;

            int validLinks = GetValidLinksForSuspect(suspectId);
            string culpritName = gm.GetSuspectName(gm.activeCase.primaryCulpritId);
            if (suspectId == gm.activeCase.primaryCulpritId && validLinks >= gm.activeCase.requiredLinksToSolve)
            {
                string summary = !string.IsNullOrEmpty(gm.activeCase.caseSolvedSummary)
                    ? gm.activeCase.caseSolvedSummary
                    : $"CASE SOLVED: {culpritName} is proven guilty by {validLinks} verified lab links.";
                gm.SolveCase(summary);
                OnBoardFeedback?.Invoke("VERDICT ACCEPTED! Case Solved!");
            }
            else if (validLinks < gm.activeCase.requiredLinksToSolve)
            {
                // The same answer for guilty and innocent suspects, so that guessing gives nothing away
                gm.RecordWrongAccusation();
                OnBoardFeedback?.Invoke($"NOT ENOUGH PROOF! An accusation needs {gm.activeCase.requiredLinksToSolve} verified links. {gm.GetSuspectName(suspectId)} has {validLinks}.");
            }
            else
            {
                gm.RecordWrongAccusation();
                OnBoardFeedback?.Invoke("WRONG ACCUSATION! Penalty recorded. Check which suspect has physical DNA, Serology, Toxicology & AFIS proof!");
            }
        }

        public void ClearAllLinks()
        {
            activeLinks.Clear();
            selectedEvidenceId = null;
            foreach (var lr in _3dStrings.Values)
            {
                if (lr != null) Destroy(lr.gameObject);
            }
            _3dStrings.Clear();
            OnLinksUpdated?.Invoke();
        }

        public void RegisterDirectLink(string evidenceId, string suspectId, bool valid)
        {
            activeLinks.RemoveAll(l => l.evidenceId == evidenceId);
            activeLinks.Add(new EvidenceSuspectLink
            {
                evidenceId = evidenceId,
                suspectId = suspectId,
                isScientificallyValid = valid
            });
            if (valid) MarkSuspectAlibiBroken(suspectId);
            OnLinksUpdated?.Invoke();
            GameStateManager.Instance?.SaveCase();
        }
    }
}
