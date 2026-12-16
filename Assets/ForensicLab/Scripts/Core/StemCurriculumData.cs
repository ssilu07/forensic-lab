using System.Collections.Generic;

namespace ForensicLab.Core
{
    public enum StemSubject
    {
        Chemistry,
        Biology,
        PhysicsMath
    }

    public class StemManualEntry
    {
        public string title;
        public string curriculumTag;
        public string formulaOrEquation;
        public string explanation;
        public string examTip;
        public string coachQuestion;
        public string[] coachOptions;
        public int coachCorrectIndex;
        public string coachSolution;
    }

    public class StemQuizQuestion
    {
        public LabStationType station;
        public string evidenceId;
        public string stationLabel;
        public string curriculumTag;
        public string question;
        public string[] options;
        public int correctIndex;
        public string scientificExplanation;
    }

    /// <summary>
    /// Curriculum-aligned STEM Lab Manual, Exam Coach drills, and 6-Station Pop-Quiz bank
    /// mapped to CBSE / NCERT (Classes 11-12) and AP Chemistry, Biology, and Physics.
    /// </summary>
    public static class StemCurriculumData
    {
        public static List<StemManualEntry> GetManualEntries(StemSubject subject)
        {
            return subject switch
            {
                StemSubject.Chemistry => GetChemistryEntries(),
                StemSubject.Biology => GetBiologyEntries(),
                StemSubject.PhysicsMath => GetPhysicsMathEntries(),
                _ => GetChemistryEntries()
            };
        }

        public static List<StemManualEntry> GetAllCoachEntries()
        {
            var all = new List<StemManualEntry>();
            all.AddRange(GetChemistryEntries());
            all.AddRange(GetBiologyEntries());
            all.AddRange(GetPhysicsMathEntries());
            return all;
        }

        public static StemQuizQuestion GetStationQuiz(string evidenceId)
        {
            return evidenceId switch
            {
                "ev_ransom_note" => new StemQuizQuestion
                {
                    station = LabStationType.Chromatography,
                    evidenceId = "ev_ransom_note",
                    stationLabel = "STATION A: PAPER CHROMATOGRAPHY",
                    curriculumTag = "CBSE Class 11/12 & AP Chemistry (IMF / Separation)",
                    question = "In paper chromatography, why does the Cyan ink pigment (Rf = 0.82) migrate farther up the strip than the Black pigment (Rf = 0.14)?",
                    options = new[]
                    {
                        "A) Cyan has higher solubility in the mobile solvent & weaker attraction to cellulose",
                        "B) Cyan molecules have a larger molar mass so gravity pulls them upward",
                        "C) Black pigment reacts with ethanol to form an insoluble precipitate",
                        "D) Capillary action only pulls blue wavelengths of light"
                    },
                    correctIndex = 0,
                    scientificExplanation = "Rf = D_pigment / D_solvent measures relative affinity. Pigments more soluble in the mobile phase (ethanol) and less strongly adsorbed to the polar cellulose stationary phase travel farther, yielding a higher Rf."
                },

                "ev_copper_powder" => new StemQuizQuestion
                {
                    station = LabStationType.FlameTest,
                    evidenceId = "ev_copper_powder",
                    stationLabel = "STATION B: FLAME & ACID TOXICOLOGY",
                    curriculumTag = "CBSE Class 10/12 & AP Chemistry (Stoichiometry & Spectroscopy)",
                    question = "Which balanced chemical equation correctly represents the fizzing reaction observed when Carbonate (CuCO3) reacts with Hydrochloric Acid (HCl)?",
                    options = new[]
                    {
                        "A) CuCO3(s) + 2HCl(aq) -> CuCl2(aq) + H2O(l) + CO2(g)",
                        "B) CuCO3(s) + HCl(aq) -> CuCl(aq) + HCO3(g)",
                        "C) CuCO3(s) + 2HCl(aq) -> CuCl2(aq) + H2(g) + CO3(aq)",
                        "D) 2CuCO3(s) + HCl(aq) -> Cu2Cl(aq) + H2O(l) + 2CO2(g)"
                    },
                    correctIndex = 0,
                    scientificExplanation = "Metal carbonates react with dilute acids to form salt, water, and carbon dioxide gas: CuCO3 + 2HCl -> CuCl2 + H2O + CO2(g). The brisk effervescence is CO2 escaping, and Cu2+ emits emerald-green photons (510-530 nm) in the flame."
                },

                "ev_dna_swab" => new StemQuizQuestion
                {
                    station = LabStationType.GelElectrophoresis,
                    evidenceId = "ev_dna_swab",
                    stationLabel = "STATION C: DNA GEL ELECTROPHORESIS",
                    curriculumTag = "CBSE Class 12 Biotech & AP Biology (Molecular Separation)",
                    question = "Why do smaller 190 bp DNA fragments migrate faster toward the (+) Red Anode than larger 920 bp fragments?",
                    options = new[]
                    {
                        "A) Smaller fragments experience less frictional drag through the agarose gel pores",
                        "B) Smaller fragments carry a positive charge while larger fragments are neutral",
                        "C) The UV transilluminator pushes shorter DNA strands toward the anode",
                        "D) 190 bp fragments have more phosphate groups per molecule than 920 bp"
                    },
                    correctIndex = 0,
                    scientificExplanation = "DNA has a uniform negative charge-to-mass ratio from its phosphate (PO4^3-) backbone, so all fragments migrate toward the (+) anode. The porous agarose matrix acts as a molecular sieve: shorter 190 bp fragments slip through pores with less resistance."
                },

                "ev_luminol_blood" => new StemQuizQuestion
                {
                    station = LabStationType.BloodTyping,
                    evidenceId = "ev_luminol_blood",
                    stationLabel = "STATION D: SEROLOGY & BLOOD TYPING",
                    curriculumTag = "CBSE Class 12 & AP Biology (Immunology & Genetics)",
                    question = "The crime scene blood agglutinated in Anti-A and Anti-B sera, but stayed smooth in Anti-Rh (Type AB-). Which antibodies are present in this person's plasma?",
                    options = new[]
                    {
                        "A) Neither Anti-A nor Anti-B antibodies",
                        "B) Both Anti-A and Anti-B antibodies",
                        "C) Anti-A, Anti-B, and Anti-Rh antibodies",
                        "D) Only Anti-A antibodies"
                    },
                    correctIndex = 0,
                    scientificExplanation = "Type AB- red blood cells carry both A and B surface antigens (causing clumping with Anti-A and Anti-B) and lack the Rh(D) antigen. To avoid self-agglutination, AB plasma naturally contains neither Anti-A nor Anti-B antibodies."
                },

                "ev_spatter_cooling" => new StemQuizQuestion
                {
                    station = LabStationType.ForensicMath,
                    evidenceId = "ev_spatter_cooling",
                    stationLabel = "STATION E: SPATTER & NEWTON'S COOLING",
                    curriculumTag = "CBSE Physics / Calculus & AP Physics / Calculus AB",
                    question = "A blood droplet measures W = 11.5 mm and L = 23.0 mm (theta = 30 deg). Under Newton's Law of Cooling, why does body temperature drop fastest right after the incident?",
                    options = new[]
                    {
                        "A) Cooling rate dT/dt = -k(T - T_env) is proportional to the temperature difference",
                        "B) The cooling constant k doubles every hour after death",
                        "C) Heat loss is linear at a constant -1.5 deg C per hour regardless of T_env",
                        "D) Impact angle theta = arccos(W/L) accelerates thermal conduction"
                    },
                    correctIndex = 0,
                    scientificExplanation = "By Newton's Law of Cooling, dT/dt = -k(T - T_env). When (T_body - T_env) is largest (37.0 - 20.0 = 17.0 C), the exponential decay is steepest, then slows asymptotically toward T_env. Meanwhile, sin(theta) = W/L = 11.5/23.0 = 0.5 gives theta = 30 deg."
                },

                "ev_fingerprint_beaker" => new StemQuizQuestion
                {
                    station = LabStationType.FingerprintMatcher,
                    evidenceId = "ev_fingerprint_beaker",
                    stationLabel = "STATION F: AFIS FINGERPRINT MINUTIAE",
                    curriculumTag = "Forensic Biology & Dermal Anatomy (CBSE / AP Bio)",
                    question = "Why do friction ridge minutiae (bifurcations, ridge endings, loops) remain unique even between identical (monozygotic) twins?",
                    options = new[]
                    {
                        "A) Ridge minutiae form randomly from fetal dermal papillae stresses & microenvironment",
                        "B) Identical twins always have identical fingerprints on their right hands",
                        "C) Magnetic powder alters ridge endings uniquely each time a print is lifted",
                        "D) Fingerprints are determined solely by blood type alleles"
                    },
                    correctIndex = 0,
                    scientificExplanation = "While genetics influences general ridge patterns (loop, whorl, arch), exact minutiae positions (bifurcations and ridge endings) arise stochastically during fetal development from localized skin tension, amniotic fluid flow, and dermal papillae growth."
                },

                _ => null
            };
        }

        private static List<StemManualEntry> GetChemistryEntries()
        {
            return new List<StemManualEntry>
            {
                new StemManualEntry
                {
                    title = "Paper Chromatography (Rf)",
                    curriculumTag = "CBSE Class 11/12 & AP Chemistry",
                    formulaOrEquation = "Rf = D_pigment / D_solvent   (0 <= Rf <= 1)",
                    explanation = "Separates ink mixtures based on differential partitioning between a polar cellulose stationary phase (filter paper) and a less-polar mobile phase (ethanol). Capillary rise follows Washburn's law (distance ~ sqrt(t)).",
                    examTip = "AP/CBSE Tip: Rf is a unitless ratio specific to a given solvent + paper system. Higher Rf = stronger intermolecular attraction to the mobile phase.",
                    coachQuestion = "If a dye band travels 4.2 cm while the ethanol solvent front travels 7.0 cm, what is its Rf value?",
                    coachOptions = new[] { "0.60", "1.67", "2.80", "0.42" },
                    coachCorrectIndex = 0,
                    coachSolution = "Rf = D_pigment / D_solvent = 4.2 cm / 7.0 cm = 0.60 (always <= 1.0)."
                },
                new StemManualEntry
                {
                    title = "Atomic Flame Emission",
                    curriculumTag = "CBSE Class 11 Atomic Structure & AP Chem",
                    formulaOrEquation = "Delta E = h * nu = (h * c) / lambda",
                    explanation = "Thermal energy from the Bunsen burner excites valence electrons to higher orbitals. As electrons relax to ground state, they emit characteristic visible photons: Na+ Yellow (589 nm), Cu2+ Emerald Green (510-530 nm), K+ Lilac (766 nm), Ca2+ Brick Red (622 nm).",
                    examTip = "NCERT/AP Tip: Line emission spectra are quantized fingerprints of elements—shorter wavelength lambda corresponds to higher energy Delta E.",
                    coachQuestion = "Which metal cation produces an Emerald Green flame emission due to quantized electron transitions?",
                    coachOptions = new[] { "Cu2+ (Copper(II))", "Na+ (Sodium)", "K+ (Potassium)", "Ca2+ (Calcium)" },
                    coachCorrectIndex = 0,
                    coachSolution = "Cu2+ ions emit characteristic emerald-green light (~510-530 nm), whereas Na+ is yellow, K+ is lilac, and Ca2+ is brick red."
                },
                new StemManualEntry
                {
                    title = "Carbonate + HCl & pH",
                    curriculumTag = "CBSE Class 10/12 & AP Chemistry",
                    formulaOrEquation = "CuCO3(s) + 2HCl(aq) -> CuCl2(aq) + H2O(l) + CO2(g)\npH = -log10[H+]",
                    explanation = "Carbonate salts react briskly with hydrochloric acid to evolve carbon dioxide gas (effervescence). Litmus/pH indicators measure hydronium ion concentration: pH < 7 is acidic (amber-red litmus), pH > 7 is basic.",
                    examTip = "CBSE Board Favorite: Always balance the 2 moles of HCl per mole of divalent metal carbonate (CO3^2- + 2H+ -> H2O + CO2).",
                    coachQuestion = "What gas causes the vigorous fizzing when dilute HCl is dropped onto a carbonate powder?",
                    coachOptions = new[] { "CO2 (Carbon Dioxide)", "H2 (Hydrogen)", "Cl2 (Chlorine)", "O2 (Oxygen)" },
                    coachCorrectIndex = 0,
                    coachSolution = "Acid + Carbonate -> Salt + Water + CO2(g). The escaping CO2 bubbles cause effervescence."
                },
                new StemManualEntry
                {
                    title = "Luminol Chemiluminescence",
                    curriculumTag = "AP Chemistry Kinetics & Catalysis",
                    formulaOrEquation = "Luminol + H2O2 --(Fe2+ Catalyst)--> 3-APA* -> 3-APA + h*nu (425 nm)",
                    explanation = "Iron (Fe2+) inside blood hemoglobin acts as a homogeneous catalyst, lowering the activation energy for H2O2 oxidation of luminol. The excited 3-aminophthalate decays to ground state by emitting a blue-cyan photon.",
                    examTip = "Catalysts increase reaction rate without being consumed, allowing trace latent blood (even wiped clean) to glow for ~25 seconds.",
                    coachQuestion = "What role does hemoglobin's Fe2+ ion play in the Luminol blood-detection test?",
                    coachOptions = new[] { "Catalyst that lowers activation energy", "Reactant consumed in 1:1 ratio", "pH buffer that turns litmus blue", "UV absorber that blocks fluorescence" },
                    coachCorrectIndex = 0,
                    coachSolution = "Fe2+ in heme catalyzes the oxidation of luminol by H2O2, producing chemiluminescence without consuming the iron."
                }
            };
        }

        private static List<StemManualEntry> GetBiologyEntries()
        {
            return new List<StemManualEntry>
            {
                new StemManualEntry
                {
                    title = "DNA Gel Electrophoresis",
                    curriculumTag = "CBSE Class 12 Biotech & AP Biology",
                    formulaOrEquation = "Migration Speed v ~ 1 / log10(Base Pairs)\n(-) Cathode  --->  (+) Anode",
                    explanation = "Because DNA's sugar-phosphate backbone carries a net negative charge, fragments migrate toward the positive (+) red anode under 100V DC. The agarose gel matrix acts as a sieve so smaller fragments (e.g., 190 bp) travel farther than larger ones (920 bp).",
                    examTip = "CBSE/AP Exam Classic: Always state BOTH (1) negative phosphate charge drives movement to (+) anode, and (2) agarose pore sieving separates by size.",
                    coachQuestion = "In an agarose gel, which DNA fragment will be found closest to the (+) Red Anode after 100V electrophoresis?",
                    coachOptions = new[] { "190 bp fragment", "380 bp fragment", "610 bp fragment", "920 bp fragment" },
                    coachCorrectIndex = 0,
                    coachSolution = "Smaller base-pair fragments (190 bp) navigate agarose pores with the least resistance and migrate farthest toward the (+) anode."
                },
                new StemManualEntry
                {
                    title = "ABO & Rh Blood Serology",
                    curriculumTag = "CBSE Class 12 & AP Biology (Immunology)",
                    formulaOrEquation = "Agglutination = RBC Surface Antigen + Specific Antisera",
                    explanation = "Testing unknown blood with Anti-A, Anti-B, and Anti-Rh sera reveals surface antigens. Clumping in Anti-A and Anti-B but smooth in Anti-Rh identifies Type AB- (has A & B antigens, lacks Rh(D) antigen, lacks plasma anti-A/anti-B).",
                    examTip = "Remember: Type O- has NO A/B/Rh antigens (universal RBC donor), whereas AB+ has all three antigens and no plasma antibodies.",
                    coachQuestion = "A blood sample clumps with Anti-A, stays smooth with Anti-B, and clumps with Anti-Rh. What is the blood type?",
                    coachOptions = new[] { "A+", "A-", "AB+", "O+" },
                    coachCorrectIndex = 0,
                    coachSolution = "Clumping with Anti-A = A antigen present; smooth with Anti-B = no B antigen; clumping with Anti-Rh = Rh+ -> Type A+."
                },
                new StemManualEntry
                {
                    title = "Latent Fingerprint Minutiae",
                    curriculumTag = "Forensic Biology & Anatomy",
                    formulaOrEquation = "AFIS Match = Spatial Alignment of Bifurcations, Ridge Endings & Loops",
                    explanation = "Sweat and sebaceous oils transfer epidermal friction ridge patterns onto glass and metal. Magnetic powder adheres to moisture/lipids, revealing minutiae points formed randomly in utero.",
                    examTip = "Even monozygotic (identical) twins have distinct minutiae because ridge branching is shaped by local fetal microenvironment.",
                    coachQuestion = "Which three minutiae features are commonly used by AFIS to confirm a latent print match?",
                    coachOptions = new[] { "Bifurcation, Ridge Ending, Loop/Whorl", "Hemoglobin, Melanin, Keratin", "Cathode, Anode, Buffer", "Solvent Front, Baseline, Rf" },
                    coachCorrectIndex = 0,
                    coachSolution = "AFIS compares spatial coordinates of ridge bifurcations (splits), ridge endings, and core loop/whorl patterns."
                }
            };
        }

        private static List<StemManualEntry> GetPhysicsMathEntries()
        {
            return new List<StemManualEntry>
            {
                new StemManualEntry
                {
                    title = "Blood Spatter Trigonometry",
                    curriculumTag = "CBSE Class 11/12 & AP Physics / Trig",
                    formulaOrEquation = "theta = arcsin(W / L)",
                    explanation = "A spherical blood droplet hitting a surface at angle theta forms an ellipse of width W and length L. As the impact angle becomes shallower, L elongates relative to W. When W/L = 0.5 (e.g., 11.5 mm / 23.0 mm), theta = arcsin(0.5) = 30.0 deg.",
                    examTip = "Check your mode: arcsin(0.5) = 30 deg (or pi/6 rad). A 90 deg vertical drop forms a circle (W = L, arcsin(1) = 90 deg).",
                    coachQuestion = "A bloodstain measures Width = 10.0 mm and Length = 20.0 mm. What is the impact angle theta?",
                    coachOptions = new[] { "30.0 degrees", "45.0 degrees", "60.0 degrees", "90.0 degrees" },
                    coachCorrectIndex = 0,
                    coachSolution = "sin(theta) = W / L = 10.0 / 20.0 = 0.5 -> theta = arcsin(0.5) = 30.0 degrees."
                },
                new StemManualEntry
                {
                    title = "Newton's Law of Cooling",
                    curriculumTag = "CBSE Physics & AP Calculus AB/BC",
                    formulaOrEquation = "T(t) = T_env + (37.0 - T_env) * e^(-k*t)\nt = -ln((T_body - T_env) / (37.0 - T_env)) / k",
                    explanation = "Models post-mortem core temperature decay from normal 37.0 C toward ambient room temperature T_env. Solving the exponential equation for t yields elapsed hours since the incident to verify or break suspect alibis.",
                    examTip = "AP Calculus Tip: dT/dt = -k(T - T_env) is a separable differential equation whose solution is exponential decay toward T_env.",
                    coachQuestion = "In T(t) = T_env + (37.0 - T_env)e^(-kt), what happens to T(t) as t approaches infinity?",
                    coachOptions = new[] { "T(t) approaches T_env (ambient temp)", "T(t) approaches 0 deg C", "T(t) approaches 37.0 deg C", "T(t) decreases linearly forever" },
                    coachCorrectIndex = 0,
                    coachSolution = "As t -> infinity, e^(-kt) -> 0, so T(t) asymptotically approaches the ambient temperature T_env."
                },
                new StemManualEntry
                {
                    title = "Ballistics Laser Trajectory",
                    curriculumTag = "CBSE Physics & AP Physics 1 (Vectors/Optics)",
                    formulaOrEquation = "theta = arctan(Delta y / Delta horizontal)\nVector R = P_exit - P_entry",
                    explanation = "Connecting two collinear impact points (e.g., broken fume hood glass shards) with a laser beam reconstructs the projectile's 3D path and shooter elevation angle.",
                    examTip = "Two points uniquely define a straight line in 3D space—collinearity eliminates impossible suspect positions.",
                    coachQuestion = "Why are at least two impact points (e.g., two glass panes) needed to reconstruct a 3D laser trajectory?",
                    coachOptions = new[] { "Two points uniquely define a straight line vector in 3D", "One point only measures temperature", "Lasers require two mirrors to turn on", "Momentum is conserved only at two points" },
                    coachCorrectIndex = 0,
                    coachSolution = "A single impact hole gives position only; two collinear points define the direction vector R = P2 - P1."
                }
            };
        }
    }
}
