using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForensicLab.Core
{
    public enum EvidenceCategory
    {
        BiologicalLuminol,
        ChromatographyNote,
        ToxicologyPowder,
        DNASample,
        BloodSerology,
        BloodSpatter,
        FingerprintLatent,
        BallisticsImpact
    }

    public enum LabStationType
    {
        None,
        Chromatography,
        FlameTest,
        GelElectrophoresis,
        BloodTyping,
        ForensicMath,
        FingerprintMatcher
    }

    public enum ChemicalIonType
    {
        Sodium_Na,
        Copper_Cu,
        Potassium_K,
        Calcium_Ca
    }

    public enum BloodTypeEnum
    {
        O_Negative,
        O_Positive,
        A_Negative,
        A_Positive,
        B_Negative,
        B_Positive,
        AB_Negative,
        AB_Positive
    }

    [Serializable]
    public class EvidenceItemData
    {
        public string evidenceId;
        public string title;
        public string locationName = "Lab 4B";
        public string locationKey = "lab4b";
        [TextArea(2, 4)] public string writtenContent;
        [TextArea(2, 4)] public string description;
        public EvidenceCategory category;
        public LabStationType targetStation;
        public bool requiresLuminolAndUV;
        public bool isCollected;
        public bool isAnalyzed;
        [Tooltip("A record that proves something by itself: it counts as analyzed as soon as it is tagged")]
        public bool noLabNeeded;
        public string labResultSummary;
        public string linkedSuspectId;
        public Color markerColor = new Color(1f, 0.85f, 0.1f, 1f);
    }

    [Serializable]
    public class SuspectProfile
    {
        public string suspectId;
        public string fullName;
        public string role;
        [TextArea(2, 4)] public string alibiStatement;
        public string alibiTime;
        public BloodTypeEnum bloodType;
        public ChemicalIonType traceIon;
        public float[] penRfValues; // Cyan, Magenta, Yellow, Black
        public int[] dnaFragmentSizesBp; // Base-pair sizes for gel electrophoresis
        public Vector2[] fingerprintMinutiae; // 3 normalized minutiae points (Bifurcation, Ridge Ending, Loop)
        public bool isCulprit;
        public bool alibiBroken;
        [TextArea(2, 3)] public string alibiBrokenExplanation;

        [Header("Answers to the two interrogation questions (Cases 01 to 03 keep theirs in InterrogationController)")]
        [TextArea(2, 3)] public string timeAnswer;
        public string timeMotive;
        public bool timeNervous;
        [TextArea(2, 3)] public string placeAnswer;
        public string placeMotive;
        public bool placeNervous;
    }

    [Serializable]
    public class ChromatographyCaseParams
    {
        public float solventFrontCm = 10.0f;
        public float[] crimeNoteRf = new float[] { 0.82f, 0.56f, 0.34f, 0.14f };
        public string matchingSuspectId = "suspect_liam";
    }

    [Serializable]
    public class ToxicologyCaseParams
    {
        public ChemicalIonType mysteryIon = ChemicalIonType.Copper_Cu;
        public float samplePh = 5.4f;
        public bool fizzesWithAcid = true; // Carbonate/residue reaction
        public string matchingSuspectId = "suspect_marcus";
    }

    [Serializable]
    public class BloodSpatterAndCoolingParams
    {
        public float spatterWidthMm = 11.5f;
        public float spatterLengthMm = 23.0f; // arcsin(0.5) = 30 degrees
        public float ambientTempC = 20.0f;
        public float bodyCoreTempC = 31.2f;
        public float coolingConstantK = 0.12f; // Newton's cooling constant (1/hr)
        public float discoveryHour24 = 23.5f; // 11:30 PM discovery -> ~3.64 hrs earlier = ~7:52 PM (breaks 9:00 PM claim or confirms timeline)
        public string affectedSuspectId = "suspect_elena";
    }

    public enum DifficultyMode
    {
        GuidedStudent,
        ProCSI
    }

    [CreateAssetMenu(fileName = "CaseData_Pilot01", menuName = "ForensicLab/Case Data")]
    public partial class CaseDataSO : ScriptableObject
    {
        [Header("Case Metadata")]
        public string caseId = "CASE-01";
        public int caseNumber = 1;
        public string caseTitle = "The Midnight Lab Sabotage";
        public string caseTagline = "Free Pilot • Cu2+ Flame • AB- Serology • Newton's Cooling";
        public bool isUnlockedByDefault = true;
        [TextArea(3, 6)] public string briefing;
        [Tooltip("Subtitles of the camera flight that opens the case")]
        [TextArea(2, 3)] public string[] briefingBeats;
        public string topicTimeLabel;
        public string topicPlaceLabel;

        [Header("Evidence & Suspects")]
        public List<EvidenceItemData> evidenceItems = new List<EvidenceItemData>();
        public List<SuspectProfile> suspects = new List<SuspectProfile>();

        [Header("Scientific Station Parameters")]
        public ChromatographyCaseParams chromatographyParams = new ChromatographyCaseParams();
        public ToxicologyCaseParams toxicologyParams = new ToxicologyCaseParams();
        public BloodSpatterAndCoolingParams mathParams = new BloodSpatterAndCoolingParams();
        public BloodTypeEnum sceneBloodType = BloodTypeEnum.AB_Negative;
        public string serologyMatchingSuspectId = "suspect_marcus";
        public string dnaMatchingSuspectId = "suspect_marcus";
        public string afisMatchingSuspectId = "suspect_marcus";
        public bool hasDualAngleBallistics = false;

        [Header("Case Solution")]
        public string primaryCulpritId = "suspect_marcus";
        public int requiredLinksToSolve = 3;
        [TextArea(3, 6)] public string caseSolvedSummary;

        /// <summary>All cases in campaign order. Solving one unlocks the next.</summary>
        public static readonly string[] AllCaseIds = { "CASE-01", "CASE-02", "CASE-03", "CASE-04", "CASE-05", "CASE-06" };

        /// <summary>The case after this one, or null after the last.</summary>
        public static string GetNextCaseId(string id)
        {
            int i = Array.IndexOf(AllCaseIds, id);
            return i >= 0 && i + 1 < AllCaseIds.Length ? AllCaseIds[i + 1] : null;
        }

        public void InitializeByCaseId(string id)
        {
            switch (id)
            {
                case "CASE-04":
                    InitializeCase04();
                    break;
                case "CASE-05":
                    InitializeCase05();
                    break;
                case "CASE-06":
                    InitializeCase06();
                    break;
                case "CASE-02":
                    InitializeCase02();
                    break;
                case "CASE-03":
                    InitializeCase03();
                    break;
                default:
                    InitializePilotCase01();
                    break;
            }
        }

        /// <summary>
        /// Populates Pilot Case 01 ("The Midnight Lab Sabotage") with full scientific parameters.
        /// </summary>
        public void InitializePilotCase01()
        {
            caseId = "CASE-01";
            briefingBeats = new[]
            {
                "11:30 PM — Locked Chemistry Lab 4B. Prof. Arthur Sterling was found unconscious beside the main workbench...",
                "The catalyst formula vial is missing. Shattered safety glass and pale turquoise residue scar the fume hood threshold...",
                "Three suspects. Six forensic stations. Sweep the room with Luminol and UV light—every trace tells the truth."
            };
            topicTimeLabel = topicPlaceLabel = null;
            caseNumber = 1;
            caseTitle = "The Midnight Lab Sabotage";
            caseTagline = "FREE PILOT • Cu2+ Emerald Flame • AB- Serology • DNA Gel • Newton's Cooling";
            isUnlockedByDefault = true;
            briefing = "Prof. Arthur Sterling was found unconscious inside Locked Chemistry Lab 4B at 11:30 PM. " +
                       "A priceless catalyst formula vial is missing. Use UV/Luminol forensics, ballistics, and all 6 STEM lab stations to break alibis and identify the culprit.";

            primaryCulpritId = "suspect_marcus";
            requiredLinksToSolve = 3;
            sceneBloodType = BloodTypeEnum.AB_Negative;
            serologyMatchingSuspectId = "suspect_marcus";
            dnaMatchingSuspectId = "suspect_marcus";
            afisMatchingSuspectId = "suspect_marcus";
            hasDualAngleBallistics = false;
            caseSolvedSummary = "CASE SOLVED: Marcus Cole is proven guilty by Copper(II) Carbonate flame residue, " +
                                "AB- serology, DNA gel bands [920, 610, 380, 190 bp], and 3-minutiae AFIS fingerprint match. " +
                                "Dr. Elena Vance's 9:00 PM alibi was broken via Newton's Law of Cooling (~8:00 PM), and Liam Chen's warning note was matched via Rf chromatography.";

            evidenceItems = new List<EvidenceItemData>
            {
                new EvidenceItemData
                {
                    evidenceId = "ev_luminol_blood",
                    title = "Luminol Trail & Blood Drop",
                    locationName = "Lab 4B (Main Scene)",
                    locationKey = "lab4b",
                    writtenContent = "[UV CHEMILUMINESCENCE TRAIL]\nDragged boot prints + arterial droplets leading from Fume Hood toward Emergency Exit.",
                    description = "Latent blood trail leading from the shattered fume hood toward the exit. Invisible under normal light.",
                    category = EvidenceCategory.BiologicalLuminol,
                    targetStation = LabStationType.BloodTyping,
                    requiresLuminolAndUV = true,
                    labResultSummary = "Serology: Agglutinated in Anti-A & Anti-B, smooth in Anti-Rh -> Blood Type AB-."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_ransom_note",
                    title = "Warning Note (Black Ink)",
                    locationName = "Lab 4B (Main Scene)",
                    locationKey = "lab4b",
                    writtenContent = "\"PROF. STERLING — STOP THE CATALYST TRIALS TONIGHT OR THE FORMULA DISAPPEARS. YOU WERE WARNED.\"",
                    description = "A handwritten note left beside the broken catalyst rack: 'STOP THE TRIALS.'",
                    category = EvidenceCategory.ChromatographyNote,
                    targetStation = LabStationType.Chromatography,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Chromatography Rf: [0.82, 0.56, 0.34, 0.14] matches Liam Chen's fountain pen."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_copper_powder",
                    title = "Mystery White-Green Powder",
                    locationName = "Lab 4B (Main Scene)",
                    locationKey = "lab4b",
                    writtenContent = "SAMPLE TAG #B-04: Pale turquoise-white granules scraped from shattered Fume Hood threshold.",
                    description = "Crystalline residue scraped from boot prints near the smashed catalyst cabinet.",
                    category = EvidenceCategory.ToxicologyPowder,
                    targetStation = LabStationType.FlameTest,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Flame Test: Emerald Green (Cu2+) + Acid Fizz (Carbonate) -> Copper(II) Carbonate."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_dna_swab",
                    title = "DNA Swab from Vial Rack",
                    locationName = "Lab 4B (Main Scene)",
                    locationKey = "lab4b",
                    writtenContent = "CRYO VIALS [S1-S4]: Epithelial cells swabbed from the broken catalyst vault keypad.",
                    description = "Epithelial cells swabbed from the shattered catalyst lock mechanism.",
                    category = EvidenceCategory.DNASample,
                    targetStation = LabStationType.GelElectrophoresis,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Gel Electrophoresis: 4-band profile [920, 610, 380, 190 bp] matches Marcus Cole."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_spatter_cooling",
                    title = "Elliptical Blood Spatter & Thermometry",
                    locationName = "Cold Storage Vault",
                    locationKey = "vault",
                    writtenContent = "DIGITAL LOG: Ambient = 20.0 C | Victim Core = 31.2 C | Discovery = 11:30 PM | Drop: 11.5mm x 23.0mm.",
                    description = "Elliptical blood drop on floor (11.5mm x 23.0mm) & victim core temp 31.2 C in 20.0 C room.",
                    category = EvidenceCategory.BloodSpatter,
                    targetStation = LabStationType.ForensicMath,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Impact Angle = 30.0 deg; Time since incident = 3.50 hrs (~8:00 PM), breaking Elena's 9:00 PM claim."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_fingerprint_beaker",
                    title = "Latent Print on Glass Beaker",
                    locationName = "Cold Storage Vault",
                    locationKey = "vault",
                    writtenContent = "BOROSILICATE 250mL: Contains traces of stolen catalyst solvent. Clear latent thumbprint on side wall.",
                    description = "Smudged latent fingerprint on the displaced borosilicate beaker.",
                    category = EvidenceCategory.FingerprintLatent,
                    targetStation = LabStationType.FingerprintMatcher,
                    requiresLuminolAndUV = false,
                    labResultSummary = "AFIS 3-Minutiae Match: Bifurcation, Ridge Ending & Loop match Marcus Cole."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_dock_logbook",
                    title = "Torn Security Access Log",
                    locationName = "Loading Dock & Locker",
                    locationKey = "dock",
                    writtenContent = "SECURITY TERMINAL: \"20:02 — Badge #409 (M. COLE) OVERRIDE -> LAB 4B SERVICE DOOR.\"",
                    description = "Torn security logbook contradicting Marcus Cole's ground-floor alibi.",
                    category = EvidenceCategory.ChromatographyNote,
                    targetStation = LabStationType.Chromatography,
                    requiresLuminolAndUV = false,
                    noLabNeeded = true,
                    linkedSuspectId = "suspect_marcus",
                    labResultSummary = "Logbook proves Marcus Cole entered Lab 4B at 8:02 PM."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_dock_boots",
                    title = "Muddy Safety Boots (Locker #7)",
                    locationName = "Loading Dock & Locker",
                    locationKey = "dock",
                    writtenContent = "LOCKER #7 (MARCUS COLE): Heavy rubber tread coated with pale green Copper(II) Carbonate dust.",
                    description = "Safety boots matching the Fume Hood powder residue and 1.84m ballistics height.",
                    category = EvidenceCategory.ToxicologyPowder,
                    targetStation = LabStationType.FlameTest,
                    requiresLuminolAndUV = false,
                    noLabNeeded = true,
                    linkedSuspectId = "suspect_marcus",
                    labResultSummary = "Safety boots carry Copper(II) residue matching Lab 4B."
                }
            };

            suspects = new List<SuspectProfile>
            {
                new SuspectProfile
                {
                    suspectId = "suspect_elena",
                    fullName = "Dr. Elena Vance",
                    role = "Senior Biochemist",
                    alibiStatement = "I left the lab at 9:00 PM sharp while Prof. Sterling was still alive and working.",
                    alibiTime = "9:00 PM",
                    bloodType = BloodTypeEnum.O_Positive,
                    traceIon = ChemicalIonType.Sodium_Na,
                    penRfValues = new float[] { 0.70f, 0.45f, 0.25f, 0.10f },
                    dnaFragmentSizesBp = new int[] { 1000, 720, 440, 210 },
                    fingerprintMinutiae = new Vector2[] { new Vector2(0.22f, 0.71f), new Vector2(0.58f, 0.41f), new Vector2(0.79f, 0.25f) },
                    isCulprit = false,
                    alibiBrokenExplanation = "Newton's Law of Cooling places the incident at ~8:00 PM, proving Elena lied about seeing him alive at 9:00 PM (she hid a failed assay, not the theft)."
                },
                new SuspectProfile
                {
                    suspectId = "suspect_marcus",
                    fullName = "Marcus Cole",
                    role = "Lab Safety Contractor",
                    alibiStatement = "I never entered Lab 4B tonight. I was on the ground floor loading dock all evening.",
                    alibiTime = "All Evening",
                    bloodType = BloodTypeEnum.AB_Negative,
                    traceIon = ChemicalIonType.Copper_Cu,
                    penRfValues = new float[] { 0.65f, 0.50f, 0.30f, 0.12f },
                    dnaFragmentSizesBp = new int[] { 920, 610, 380, 190 },
                    fingerprintMinutiae = new Vector2[] { new Vector2(0.30f, 0.72f), new Vector2(0.55f, 0.48f), new Vector2(0.74f, 0.28f) },
                    isCulprit = true,
                    alibiBrokenExplanation = "Copper(II) residue on his boots, AB- blood at the scene, DNA bands [920, 610, 380, 190], and AFIS fingerprint prove Marcus broke into Lab 4B and stole the vial."
                },
                new SuspectProfile
                {
                    suspectId = "suspect_liam",
                    fullName = "Liam Chen",
                    role = "PhD Research Fellow",
                    alibiStatement = "That warning note isn't mine! I only use standard blue lab markers.",
                    alibiTime = "8:30 PM",
                    bloodType = BloodTypeEnum.A_Positive,
                    traceIon = ChemicalIonType.Potassium_K,
                    penRfValues = new float[] { 0.82f, 0.56f, 0.34f, 0.14f },
                    dnaFragmentSizesBp = new int[] { 850, 520, 310, 150 },
                    fingerprintMinutiae = new Vector2[] { new Vector2(0.18f, 0.60f), new Vector2(0.49f, 0.52f), new Vector2(0.81f, 0.34f) },
                    isCulprit = false,
                    alibiBrokenExplanation = "Paper chromatography Rf [0.82, 0.56, 0.34, 0.14] proves Liam wrote the warning note earlier in the day, though he was not the thief."
                }
            };

            chromatographyParams = new ChromatographyCaseParams
            {
                solventFrontCm = 10.0f,
                crimeNoteRf = new float[] { 0.82f, 0.56f, 0.34f, 0.14f },
                matchingSuspectId = "suspect_liam"
            };

            toxicologyParams = new ToxicologyCaseParams
            {
                mysteryIon = ChemicalIonType.Copper_Cu,
                samplePh = 5.4f,
                fizzesWithAcid = true,
                matchingSuspectId = "suspect_marcus"
            };

            mathParams = new BloodSpatterAndCoolingParams
            {
                spatterWidthMm = 11.5f,
                spatterLengthMm = 23.0f,
                ambientTempC = 20.0f,
                bodyCoreTempC = 31.2f,
                coolingConstantK = 0.12f,
                discoveryHour24 = 23.5f,
                affectedSuspectId = "suspect_elena"
            };
        }

        /// <summary>
        /// Populates Case 02 ("The Poisoned Charity Gala"):
        /// Potassium K+ Lilac flame test, Wine Glass AFIS print, pH 9.2 alkaloid test, Blood Type O+.
        /// </summary>
        public void InitializeCase02()
        {
            caseId = "CASE-02";
            briefingBeats = new[]
            {
                "10:45 PM — The Grand Charity Gala. Lord Alistair collapsed after a single sip from the reserve decanter...",
                "A shattered crystal tray, a bitter white powder, and a seating card that somebody has changed...",
                "The hostess, the sommelier, the treasurer. Everyone smiled tonight, and one of them brought poison."
            };
            topicTimeLabel = topicPlaceLabel = null;
            caseNumber = 2;
            caseTitle = "The Poisoned Charity Gala";
            caseTagline = "K+ Lilac Flame • Wine Glass AFIS • pH 9.2 Alkaloid • Blood Type O+";
            isUnlockedByDefault = false;
            briefing = "Benefactor Lord Alistair collapsed during the Grand Charity Gala at 10:45 PM after sipping from a crystal wine glass. " +
                       "Analyze the alkaline alkaloid residue (pH 9.2), Potassium K+ flame emission, Wine Glass AFIS print, and O+ serology to unmask the poisoner.";

            primaryCulpritId = "suspect_julian";
            requiredLinksToSolve = 3;
            sceneBloodType = BloodTypeEnum.O_Positive;
            serologyMatchingSuspectId = "suspect_julian";
            dnaMatchingSuspectId = "suspect_julian";
            afisMatchingSuspectId = "suspect_julian";
            hasDualAngleBallistics = false;
            caseSolvedSummary = "CASE SOLVED: Chef Julian Moreau poisoned the vintage decanter. Potassium (K+) Lilac flame emission & pH 9.2 alkaloid litmus test, " +
                                "Wine Glass AFIS 3-minutiae match, O+ blood drop, and decanter DNA [880, 590, 340, 175 bp] prove his guilt. " +
                                "Lady Victoria's 9:30 PM timeline was broken via Newton's Cooling, and Claire's coded seating card matched Rf [0.76, 0.52, 0.28, 0.11].";

            evidenceItems = new List<EvidenceItemData>
            {
                new EvidenceItemData
                {
                    evidenceId = "ev_luminol_blood",
                    title = "Luminol Cut & Blood Drop (O+)",
                    locationName = "Gala VIP Lounge",
                    locationKey = "lab4b",
                    writtenContent = "[UV CHEMILUMINESCENCE]\nTiny arterial droplets on the shattered crystal stemware tray.",
                    description = "Latent blood droplets left by the poisoner's nicked finger near the VIP decanter.",
                    category = EvidenceCategory.BiologicalLuminol,
                    targetStation = LabStationType.BloodTyping,
                    requiresLuminolAndUV = true,
                    labResultSummary = "Serology: Smooth in Anti-A & Anti-B, agglutinated in Anti-Rh -> Blood Type O+ (matches Julian Moreau)."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_ransom_note",
                    title = "Coded Gala Seating Card",
                    locationName = "Gala VIP Lounge",
                    locationKey = "lab4b",
                    writtenContent = "\"TABLE 1 — VIP DECANTER RESERVE ONLY. DO NOT SWITCH.\"",
                    description = "Handwritten calligraphy seating card altered near the VIP table.",
                    category = EvidenceCategory.ChromatographyNote,
                    targetStation = LabStationType.Chromatography,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Chromatography Rf: [0.76, 0.52, 0.28, 0.11] matches Claire Beaumont's calligraphy ink."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_copper_powder",
                    title = "Alkaloid Powder Residue (pH 9.2)",
                    locationName = "Gala VIP Lounge",
                    locationKey = "lab4b",
                    writtenContent = "TOXICOLOGY TAG #G-09: White crystalline alkaloid scraped from wine glass rim. pH = 9.2 (Alkaline).",
                    description = "Bitter white crystalline powder dissolved in the crystal wine glass.",
                    category = EvidenceCategory.ToxicologyPowder,
                    targetStation = LabStationType.FlameTest,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Flame Test: Lilac / Violet (K+ Potassium) + pH 9.2 Alkaline Alkaloid -> Matches Julian Moreau's pantry vial."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_dna_swab",
                    title = "Decanter Rim DNA Swab",
                    locationName = "Gala VIP Lounge",
                    locationKey = "lab4b",
                    writtenContent = "SWAB #G-12: Saliva & epithelial cells recovered from the reserve decanter neck.",
                    description = "Biological swab from the tampered reserve wine decanter.",
                    category = EvidenceCategory.DNASample,
                    targetStation = LabStationType.GelElectrophoresis,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Gel Electrophoresis: 4-band profile [880, 590, 340, 175 bp] matches Julian Moreau."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_spatter_cooling",
                    title = "Spill Spatter & Cooling Log",
                    locationName = "Wine Cellar Vault",
                    locationKey = "vault",
                    writtenContent = "CELLAR LOG: Ambient = 18.0 C | Victim Core = 33.4 C | Discovery = 10:45 PM | Drop: 13.0mm x 26.0mm.",
                    description = "Wine/blood drop spatter (13.0mm x 26.0mm) & core temp 33.4 C in 18.0 C cellar.",
                    category = EvidenceCategory.BloodSpatter,
                    targetStation = LabStationType.ForensicMath,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Impact Angle = 30.0 deg; Cooling places collapse at ~9:00 PM, breaking Victoria's 9:30 PM claim."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_fingerprint_beaker",
                    title = "Wine Glass AFIS Latent Print",
                    locationName = "Wine Cellar Vault",
                    locationKey = "vault",
                    writtenContent = "CRYSTAL GOBLET #02: Distinct thumbprint on stem base. Dust & align 3 AFIS minutiae.",
                    description = "Latent fingerprint lifted from the poisoned crystal wine glass.",
                    category = EvidenceCategory.FingerprintLatent,
                    targetStation = LabStationType.FingerprintMatcher,
                    requiresLuminolAndUV = false,
                    labResultSummary = "AFIS 3-Minutiae Match: Bifurcation, Ridge Ending & Loop on Wine Glass match Julian Moreau."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_dock_logbook",
                    title = "Gala Pantry Keycard Log",
                    locationName = "Service Pantry",
                    locationKey = "dock",
                    writtenContent = "PANTRY TERMINAL: \"20:38 — Keycard #114 (J. MOREAU) -> VIP RESERVE CELLAR.\"",
                    description = "Digital pantry access log contradicting Julian Moreau's kitchen-only alibi.",
                    category = EvidenceCategory.ChromatographyNote,
                    targetStation = LabStationType.Chromatography,
                    requiresLuminolAndUV = false,
                    noLabNeeded = true,
                    linkedSuspectId = "suspect_julian",
                    labResultSummary = "Access log proves Julian Moreau entered the VIP Reserve Cellar at 8:38 PM."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_dock_boots",
                    title = "Sommelier Apron (pH 9.2 Trace)",
                    locationName = "Service Pantry",
                    locationKey = "dock",
                    writtenContent = "APRON POCKET #3 (J. MOREAU): Trace K+ alkaloid crystals (pH 9.2) inside lining.",
                    description = "Sommelier apron pocket dusted with alkaline potassium alkaloid.",
                    category = EvidenceCategory.ToxicologyPowder,
                    targetStation = LabStationType.FlameTest,
                    requiresLuminolAndUV = false,
                    noLabNeeded = true,
                    linkedSuspectId = "suspect_julian",
                    labResultSummary = "Apron lining carries Potassium (K+) pH 9.2 alkaloid matching the wine glass."
                }
            };

            suspects = new List<SuspectProfile>
            {
                new SuspectProfile
                {
                    suspectId = "suspect_victoria",
                    fullName = "Lady Victoria Sterling",
                    role = "Gala Hostess",
                    alibiStatement = "I was greeting donors in the Atrium at 9:30 PM while Lord Alistair was still toasting.",
                    alibiTime = "9:30 PM",
                    bloodType = BloodTypeEnum.A_Positive,
                    traceIon = ChemicalIonType.Sodium_Na,
                    penRfValues = new float[] { 0.68f, 0.42f, 0.22f, 0.09f },
                    dnaFragmentSizesBp = new int[] { 980, 700, 420, 200 },
                    fingerprintMinutiae = new Vector2[] { new Vector2(0.24f, 0.69f), new Vector2(0.54f, 0.43f), new Vector2(0.77f, 0.22f) },
                    isCulprit = false,
                    alibiBrokenExplanation = "Newton's Cooling places the poisoning ~1.75 hours before 10:45 PM (~9:00 PM), breaking Victoria's 9:30 PM claim."
                },
                new SuspectProfile
                {
                    suspectId = "suspect_julian",
                    fullName = "Chef Julian Moreau",
                    role = "Executive Sommelier",
                    alibiStatement = "I stayed in the main kitchen all night! I never touched the VIP wine glass or any alkaloids.",
                    alibiTime = "All Evening",
                    bloodType = BloodTypeEnum.O_Positive,
                    traceIon = ChemicalIonType.Potassium_K,
                    penRfValues = new float[] { 0.60f, 0.48f, 0.29f, 0.13f },
                    dnaFragmentSizesBp = new int[] { 880, 590, 340, 175 },
                    fingerprintMinutiae = new Vector2[] { new Vector2(0.31f, 0.74f), new Vector2(0.56f, 0.46f), new Vector2(0.75f, 0.29f) },
                    isCulprit = true,
                    alibiBrokenExplanation = "Wine Glass AFIS print, K+ Lilac flame & pH 9.2 alkaloid, O+ blood, and DNA swab prove Julian poisoned the VIP decanter."
                },
                new SuspectProfile
                {
                    suspectId = "suspect_claire",
                    fullName = "Claire Beaumont",
                    role = "Charity Treasurer",
                    alibiStatement = "I didn't alter the VIP seating card; I don't even own a black calligraphy fountain pen.",
                    alibiTime = "8:45 PM",
                    bloodType = BloodTypeEnum.B_Negative,
                    traceIon = ChemicalIonType.Calcium_Ca,
                    penRfValues = new float[] { 0.76f, 0.52f, 0.28f, 0.11f },
                    dnaFragmentSizesBp = new int[] { 840, 510, 300, 145 },
                    fingerprintMinutiae = new Vector2[] { new Vector2(0.19f, 0.62f), new Vector2(0.47f, 0.50f), new Vector2(0.80f, 0.35f) },
                    isCulprit = false,
                    alibiBrokenExplanation = "Chromatography Rf [0.76, 0.52, 0.28, 0.11] proves Claire altered the VIP seating card."
                }
            };

            chromatographyParams = new ChromatographyCaseParams
            {
                solventFrontCm = 10.0f,
                crimeNoteRf = new float[] { 0.76f, 0.52f, 0.28f, 0.11f },
                matchingSuspectId = "suspect_claire"
            };

            toxicologyParams = new ToxicologyCaseParams
            {
                mysteryIon = ChemicalIonType.Potassium_K,
                samplePh = 9.2f,
                fizzesWithAcid = false,
                matchingSuspectId = "suspect_julian"
            };

            mathParams = new BloodSpatterAndCoolingParams
            {
                spatterWidthMm = 13.0f,
                spatterLengthMm = 26.0f,
                ambientTempC = 18.0f,
                bodyCoreTempC = 33.4f,
                coolingConstantK = 0.12f,
                discoveryHour24 = 22.75f,
                affectedSuspectId = "suspect_victoria"
            };
        }

        /// <summary>
        /// Populates Case 03 ("The Bio-Vault Heist"):
        /// Calcium Ca2+ Brick-Red flame, dual-angle ballistics trajectory, Blood Type A-.
        /// </summary>
        public void InitializeCase03()
        {
            caseId = "CASE-03";
            briefingBeats = new[]
            {
                "11:45 PM — The Bio-Vault. An alarm, a blasted seal, and a guard found cold in the cryo-core chamber...",
                "White dust covers the airlock. Two impact points mark the path of a kinetic round through the blast glass...",
                "Three people know this vault from the inside. Trace the shot, test the dust, and find the insider."
            };
            topicTimeLabel = topicPlaceLabel = null;
            caseNumber = 3;
            caseTitle = "The Bio-Vault Heist";
            caseTagline = "Ca2+ Brick-Red Flame • Dual-Angle Ballistics • Blood Type A-";
            isUnlockedByDefault = false;
            briefing = "A high-containment Bio-Vault was breached using a kinetic round and calcium-carbonate thermal charge. " +
                       "Reconstruct the dual-angle ballistics trajectory, run the Calcium Ca2+ Brick-Red flame test, and verify Blood Type A- to catch the insider.";

            primaryCulpritId = "suspect_viktor";
            requiredLinksToSolve = 3;
            sceneBloodType = BloodTypeEnum.A_Negative;
            serologyMatchingSuspectId = "suspect_viktor";
            dnaMatchingSuspectId = "suspect_viktor";
            afisMatchingSuspectId = "suspect_viktor";
            hasDualAngleBallistics = true;
            caseSolvedSummary = "CASE SOLVED: Bio-Security Chief Viktor Krol executed the Bio-Vault Heist. Calcium (Ca2+) Brick-Red flame test, " +
                                "dual-angle ballistics trajectory, Blood Type A-, AFIS print, and DNA [940, 630, 395, 180 bp] confirm his guilt. " +
                                "Dr. Nadia's 10:15 PM logout was refuted by cooling math, and Devon's override slip matched Rf [0.80, 0.58, 0.31, 0.16].";

            evidenceItems = new List<EvidenceItemData>
            {
                new EvidenceItemData
                {
                    evidenceId = "ev_luminol_blood",
                    title = "Luminol Vault Trail & Blood Drop (A-)",
                    locationName = "Bio-Vault Airlock",
                    locationKey = "lab4b",
                    writtenContent = "[UV CHEMILUMINESCENCE]\nA- arterial droplets leading from shattered blast glass to the cryo-corridor.",
                    description = "Latent blood trail illuminated under Luminol + UV near the breached blast glass.",
                    category = EvidenceCategory.BiologicalLuminol,
                    targetStation = LabStationType.BloodTyping,
                    requiresLuminolAndUV = true,
                    labResultSummary = "Serology: Agglutinated in Anti-A, smooth in Anti-B & Anti-Rh -> Blood Type A- (matches Viktor Krol)."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_ransom_note",
                    title = "Maintenance Override Slip",
                    locationName = "Bio-Vault Airlock",
                    locationKey = "lab4b",
                    writtenContent = "\"DISABLE CRYO-SENSOR B2 FOR SCHEDULED VENTING.\"",
                    description = "Handwritten maintenance override slip left inside the airlock console.",
                    category = EvidenceCategory.ChromatographyNote,
                    targetStation = LabStationType.Chromatography,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Chromatography Rf: [0.80, 0.58, 0.31, 0.16] matches Devon Reyes's marker."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_copper_powder",
                    title = "Breach Charge Dust (Ca2+)",
                    locationName = "Bio-Vault Airlock",
                    locationKey = "lab4b",
                    writtenContent = "SAMPLE TAG #BV-07: Chalky white calcium carbonate dust from thermal breach charge.",
                    description = "Chalky white mineral residue around the blasted vault seal.",
                    category = EvidenceCategory.ToxicologyPowder,
                    targetStation = LabStationType.FlameTest,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Flame Test: Brick Red (Ca2+ Calcium) + Acid Fizz -> Calcium Carbonate breach charge (Viktor Krol)."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_dna_swab",
                    title = "Airlock Keypad DNA Swab",
                    locationName = "Bio-Vault Airlock",
                    locationKey = "lab4b",
                    writtenContent = "SWAB #BV-11: Epithelial cells from the manual breach lever.",
                    description = "DNA swab collected from the forced bio-vault airlock lever.",
                    category = EvidenceCategory.DNASample,
                    targetStation = LabStationType.GelElectrophoresis,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Gel Electrophoresis: 4-band profile [940, 630, 395, 180 bp] matches Viktor Krol."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_spatter_cooling",
                    title = "Dual-Angle Spatter & Thermal Log",
                    locationName = "Cryo-Core Chamber",
                    locationKey = "vault",
                    writtenContent = "VAULT LOG: Ambient = 16.0 C | Guard Core = 29.8 C | Discovery = 11:45 PM | Drop: 10.0mm x 20.0mm.",
                    description = "High-velocity spatter (10.0mm x 20.0mm) & guard core temp 29.8 C in 16.0 C vault.",
                    category = EvidenceCategory.BloodSpatter,
                    targetStation = LabStationType.ForensicMath,
                    requiresLuminolAndUV = false,
                    labResultSummary = "Impact Angle = 30.0 deg; Cooling places breach ~3.49 hrs earlier (~8:15 PM), breaking Nadia's 10:15 PM claim."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_fingerprint_beaker",
                    title = "Cryo-Canister AFIS Print",
                    locationName = "Cryo-Core Chamber",
                    locationKey = "vault",
                    writtenContent = "CRYO CANISTER #C-09: Partial latent thumbprint on titanium latch.",
                    description = "Latent fingerprint on the displaced cryo-containment canister.",
                    category = EvidenceCategory.FingerprintLatent,
                    targetStation = LabStationType.FingerprintMatcher,
                    requiresLuminolAndUV = false,
                    labResultSummary = "AFIS 3-Minutiae Match: Bifurcation, Ridge Ending & Loop match Viktor Krol."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_dock_logbook",
                    title = "Ballistics Armory Log",
                    locationName = "Perimeter Security Bay",
                    locationKey = "dock",
                    writtenContent = "ARMORY LOG: \"20:10 — Kinetic Breacher #04 checked out by V. KROL.\"",
                    description = "Armory checkout log contradicting Viktor Krol's perimeter-only alibi.",
                    category = EvidenceCategory.ChromatographyNote,
                    targetStation = LabStationType.Chromatography,
                    requiresLuminolAndUV = false,
                    noLabNeeded = true,
                    linkedSuspectId = "suspect_viktor",
                    labResultSummary = "Armory log proves Viktor Krol checked out the kinetic breacher at 8:10 PM."
                },
                new EvidenceItemData
                {
                    evidenceId = "ev_dock_boots",
                    title = "Tactical Boots (Ca2+ Dust)",
                    locationName = "Perimeter Security Bay",
                    locationKey = "dock",
                    writtenContent = "LOCKER #2 (V. KROL): Sole treads coated with Calcium Carbonate (Ca2+) breach dust.",
                    description = "Tactical boots matching the airlock Calcium residue and dual-angle ballistics height.",
                    category = EvidenceCategory.ToxicologyPowder,
                    targetStation = LabStationType.FlameTest,
                    requiresLuminolAndUV = false,
                    noLabNeeded = true,
                    linkedSuspectId = "suspect_viktor",
                    labResultSummary = "Tactical boots carry Ca2+ breach dust matching the Bio-Vault."
                }
            };

            suspects = new List<SuspectProfile>
            {
                new SuspectProfile
                {
                    suspectId = "suspect_nadia",
                    fullName = "Dr. Nadia Okafor",
                    role = "Virology Director",
                    alibiStatement = "I logged out of the Bio-Vault at 10:15 PM while the guard was still at his post.",
                    alibiTime = "10:15 PM",
                    bloodType = BloodTypeEnum.O_Negative,
                    traceIon = ChemicalIonType.Potassium_K,
                    penRfValues = new float[] { 0.66f, 0.44f, 0.24f, 0.08f },
                    dnaFragmentSizesBp = new int[] { 1010, 710, 430, 215 },
                    fingerprintMinutiae = new Vector2[] { new Vector2(0.21f, 0.70f), new Vector2(0.57f, 0.40f), new Vector2(0.78f, 0.24f) },
                    isCulprit = false,
                    alibiBrokenExplanation = "Newton's Cooling places the breach at ~8:15 PM, refuting Nadia's 10:15 PM logout statement."
                },
                new SuspectProfile
                {
                    suspectId = "suspect_viktor",
                    fullName = "Viktor Krol",
                    role = "Bio-Security Chief",
                    alibiStatement = "I stayed on the outer perimeter all night! I never fired a round or entered the Bio-Vault.",
                    alibiTime = "All Evening",
                    bloodType = BloodTypeEnum.A_Negative,
                    traceIon = ChemicalIonType.Calcium_Ca,
                    penRfValues = new float[] { 0.62f, 0.49f, 0.27f, 0.12f },
                    dnaFragmentSizesBp = new int[] { 940, 630, 395, 180 },
                    fingerprintMinutiae = new Vector2[] { new Vector2(0.29f, 0.73f), new Vector2(0.54f, 0.47f), new Vector2(0.76f, 0.27f) },
                    isCulprit = true,
                    alibiBrokenExplanation = "Ca2+ Brick-Red flame, dual-angle ballistics, A- blood, DNA, and AFIS print prove Viktor breached the Bio-Vault."
                },
                new SuspectProfile
                {
                    suspectId = "suspect_devon",
                    fullName = "Devon Reyes",
                    role = "Cryo Maintenance Tech",
                    alibiStatement = "Someone forged my handwriting on that sensor override slip!",
                    alibiTime = "8:30 PM",
                    bloodType = BloodTypeEnum.AB_Positive,
                    traceIon = ChemicalIonType.Sodium_Na,
                    penRfValues = new float[] { 0.80f, 0.58f, 0.31f, 0.16f },
                    dnaFragmentSizesBp = new int[] { 860, 530, 315, 155 },
                    fingerprintMinutiae = new Vector2[] { new Vector2(0.17f, 0.61f), new Vector2(0.48f, 0.51f), new Vector2(0.82f, 0.33f) },
                    isCulprit = false,
                    alibiBrokenExplanation = "Chromatography Rf [0.80, 0.58, 0.31, 0.16] proves Devon wrote the maintenance override slip."
                }
            };

            chromatographyParams = new ChromatographyCaseParams
            {
                solventFrontCm = 10.0f,
                crimeNoteRf = new float[] { 0.80f, 0.58f, 0.31f, 0.16f },
                matchingSuspectId = "suspect_devon"
            };

            toxicologyParams = new ToxicologyCaseParams
            {
                mysteryIon = ChemicalIonType.Calcium_Ca,
                samplePh = 8.1f,
                fizzesWithAcid = true,
                matchingSuspectId = "suspect_viktor"
            };

            mathParams = new BloodSpatterAndCoolingParams
            {
                spatterWidthMm = 10.0f,
                spatterLengthMm = 20.0f,
                ambientTempC = 16.0f,
                bodyCoreTempC = 29.8f,
                coolingConstantK = 0.12f,
                discoveryHour24 = 23.75f,
                affectedSuspectId = "suspect_nadia"
            };
        }
    }
}
