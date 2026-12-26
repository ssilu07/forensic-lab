using UnityEngine;

namespace ForensicLab.Core
{
    /// <summary>
    /// Pop-quiz questions that belong to one case. Case 01 uses the station questions in <see cref="StemCurriculumData"/>.
    /// The first option is always the right one here; <see cref="Shuffled"/> mixes them before they are shown.
    /// </summary>
    public static class StemCaseQuizzes
    {
        private const string Chem = "CBSE Class 11/12 & AP Chemistry";
        private const string Bio = "CBSE Class 12 & AP Biology";
        private const string Phys = "CBSE Physics / Maths & AP Physics / Calculus";

        public static StemQuizQuestion Get(string caseId, string evidenceId)
        {
            StemQuizQuestion q = caseId switch
            {
                "CASE-02" => Case02(evidenceId),
                "CASE-03" => Case03(evidenceId),
                "CASE-04" => Case04(evidenceId),
                "CASE-05" => Case05(evidenceId),
                "CASE-06" => Case06(evidenceId),
                _ => null
            };
            q ??= StemCurriculumData.GetStationQuiz(evidenceId);
            return q == null ? null : Shuffled(q);
        }

        private static StemQuizQuestion Case02(string id) => id switch
        {
            "ev_ransom_note" => Note(id, "The seating card's Magenta pigment has Rf = 0.52. The solvent front moved 10.0 cm. How far did the Magenta pigment travel?",
                "5.2 cm", "19.2 cm", "0.052 cm", "10.52 cm",
                "Rf = D_pigment / D_solvent, so D_pigment = Rf x D_solvent = 0.52 x 10.0 cm = 5.2 cm. A pigment can never travel farther than the solvent front."),
            "ev_copper_powder" => Flame(id, "The alkaloid sample has pH 9.2. What does this tell you about its hydrogen ion concentration?",
                "It is lower than in pure water, so the sample is alkaline", "It is higher than in pure water, so the sample is acidic", "It is exactly the same as in pure water", "pH does not depend on hydrogen ions",
                "pH = -log10[H+]. At pH 9.2 the H+ concentration is about 6 x 10^-10 mol/L, below the 10^-7 mol/L of pure water. A pH above 7 means alkaline. The lilac flame comes from K+ ions."),
            "ev_dna_swab" => Dna(id, "The decanter DNA shows bands at 880, 590, 340 and 175 bp. Which band is closest to the wells after the run?",
                "880 bp", "590 bp", "340 bp", "175 bp",
                "All fragments start at the wells and move towards the (+) anode. The largest fragment meets the most resistance in the gel, so 880 bp stays closest to the start."),
            "ev_luminol_blood" => Blood(id, "The blood on the crystal tray is type O+. Which antigens are on these red blood cells?",
                "Only the Rh(D) antigen", "A and B antigens", "A, B and Rh(D) antigens", "No antigens at all",
                "Type O cells carry neither the A nor the B antigen, so Anti-A and Anti-B stay smooth. The plus sign means the Rh(D) antigen is present, so Anti-Rh clumps."),
            "ev_spatter_cooling" => Math(id, "A drop measures W = 13.0 mm and L = 26.0 mm. What was the impact angle?",
                "30 degrees", "45 degrees", "60 degrees", "90 degrees",
                "sin(theta) = W / L = 13.0 / 26.0 = 0.5, so theta = arcsin(0.5) = 30 degrees. A drop that falls straight down (90 degrees) is round, with W = L."),
            "ev_fingerprint_beaker" => Print(id, "Why does a finger leave a latent print on a clean wine glass?",
                "Sweat and skin oils are transferred from the ridges to the glass", "The skin scratches the glass surface", "Glass melts slightly at body temperature", "Red wine colours the ridges of the finger",
                "Ridges carry sweat pores. Water, salts and oils from the skin stay on smooth surfaces like glass, and fingerprint powder sticks to these residues and makes them visible."),
            _ => null
        };

        private static StemQuizQuestion Case03(string id) => id switch
        {
            "ev_ransom_note" => Note(id, "Two inks give exactly the same Rf values in one solvent. What is the best next step to be sure that they are the same ink?",
                "Repeat the test with a different solvent", "Use a shorter strip of paper", "Heat the paper until the ink melts", "Nothing, one test always proves it",
                "Different pigments can share an Rf value in one solvent by chance. If the values also agree in a second solvent, the match is much stronger evidence."),
            "ev_copper_powder" => Flame(id, "Why does the calcium in the breach charge give the flame a brick-red colour?",
                "Excited electrons fall back and emit light of certain wavelengths", "Calcium burns and leaves red ash", "The flame becomes cooler and turns red", "Calcium reflects the red light of the lab",
                "Heat lifts electrons to higher energy levels. When they fall back, they give off photons with energy E = hc / lambda. The energy gaps of calcium produce mainly orange-red light."),
            "ev_dna_swab" => Dna(id, "Why does DNA move towards the positive electrode in the gel tank?",
                "Its phosphate groups are negatively charged", "Its bases are positively charged", "It is pulled down by gravity", "The dye pushes it forward",
                "Every nucleotide has a phosphate group with a negative charge. Opposite charges attract, so in an electric field DNA moves towards the positive electrode, the anode."),
            "ev_luminol_blood" => Blood(id, "The vault blood is type A-. Which transfusion would be safe for this person?",
                "O-", "A+", "B-", "AB-",
                "A person with A- blood has Anti-B antibodies and must not receive Rh-positive blood. O- cells have no A, B or Rh(D) antigens, so there is nothing for the antibodies to attack."),
            "ev_spatter_cooling" => Math(id, "The guard cooled from 37.0 C to 29.8 C in a 16.0 C vault. What would happen in a warmer room at 22.0 C?",
                "The guard would cool more slowly", "The guard would cool faster", "The cooling rate would be the same", "The guard would warm up to 37.0 C",
                "Newton's Law of Cooling: dT/dt = -k(T - T_env). A warmer room makes the difference (T - T_env) smaller, so heat is lost more slowly."),
            "ev_fingerprint_beaker" => Print(id, "The canister print is only partial. Why can it still identify a person?",
                "Enough matching minutiae in the same positions are very unlikely by chance", "The missing part can simply be guessed", "All fingerprints have the same centre", "The size of the finger is enough",
                "Examiners compare the type, position and direction of minutiae such as ridge endings and bifurcations. Several matching points together are extremely rare in two different people."),
            _ => null
        };

        private static StemQuizQuestion Case04(string id) => id switch
        {
            "ev_ransom_note" => Note(id, "In the gallery note, Cyan has Rf = 0.72 and Black has Rf = 0.18. Which pigment is held more strongly by the paper?",
                "Black, because it moved less", "Cyan, because it moved more", "Both are held equally", "Rf says nothing about this",
                "A pigment divides its time between the paper (stationary phase) and the solvent (mobile phase). A low Rf means that the pigment is attracted more to the paper and moves slowly."),
            "ev_copper_powder" => Flame(id, "Which equation shows soda ash reacting with hydrochloric acid?",
                "Na2CO3 + 2HCl -> 2NaCl + H2O + CO2", "Na2CO3 + HCl -> NaCO3 + HCl2", "Na2CO3 + 2HCl -> 2NaCl + H2 + CO3", "NaCl + HCl -> NaCl2 + H2",
                "Carbonates react with acids to form a salt, water and carbon dioxide. The CO2 gas makes the fizz. Check the atoms: 2 Na, 1 C, 3 O, 2 H and 2 Cl on both sides."),
            "ev_dna_swab" => Dna(id, "There were only a few skin cells on the brass latch. Which method makes enough DNA for the gel?",
                "PCR (Polymerase Chain Reaction)", "Paper chromatography", "Centrifuging the brass", "Adding more agarose",
                "PCR copies chosen DNA sections again and again. Every cycle can double the amount, so 30 cycles turn one copy into about a billion (2^30)."),
            "ev_luminol_blood" => Blood(id, "Anti-B and Anti-Rh clumped, Anti-A stayed smooth. Which blood type is it?",
                "B+", "A+", "AB-", "O+",
                "Clumping shows which antigens are present. B antigen and Rh(D) antigen are there, the A antigen is missing. That is type B, Rh-positive: B+."),
            "ev_spatter_cooling" => Math(id, "The drop measures 14.0 mm x 19.8 mm. Why is the impact angle about 45 degrees?",
                "Because sin(45) = 0.707 and 14.0 / 19.8 = 0.707", "Because 14.0 + 19.8 is close to 45", "Because all blood drops fall at 45 degrees", "Because tan(45) = 19.8 / 14.0",
                "theta = arcsin(W / L) = arcsin(0.707) = 45 degrees. The rounder the drop, the steeper the impact."),
            "ev_fingerprint_beaker" => Print(id, "Which layer of the skin decides the ridge pattern, so that a small cut on the surface does not change the fingerprint?",
                "The boundary between epidermis and dermis", "The outermost dead cells", "The fat layer below the skin", "The fingernail",
                "The pattern is anchored where the epidermis meets the dermal papillae. New skin cells grow from there, so a shallow cut heals with the same ridges."),
            _ => null
        };

        private static StemQuizQuestion Case05(string id) => id switch
        {
            "ev_ransom_note" => Note(id, "Why must the pencil start line stay above the solvent when you put the strip in the beaker?",
                "Otherwise the ink dissolves into the solvent instead of climbing the paper", "Otherwise the paper becomes too heavy", "Otherwise the pencil line reacts with the ink", "Otherwise all the Rf values become 1",
                "The solvent has to rise through the ink spot by capillary action and carry the pigments along. If the spot is under the surface, the ink simply washes out."),
            "ev_copper_powder" => Flame(id, "The crystals gave a brick-red flame but did not fizz with acid. Which substance fits?",
                "Calcium chloride", "Calcium carbonate", "Sodium carbonate", "Copper sulfate",
                "Brick red means calcium ions. Calcium carbonate would release CO2 with acid. Calcium chloride contains no carbonate, so there is no fizz. It also attracts water, which is why the crystals were damp."),
            "ev_dna_swab" => Dna(id, "The gel is run for much too long. What happens to the 190 bp fragment first?",
                "It runs out of the end of the gel", "It moves back to the wells", "It turns into a 960 bp fragment", "It stops because it has no charge left",
                "The smallest fragments move fastest. If the current stays on too long, they leave the gel first and their bands are lost. That is why a tracking dye is used."),
            "ev_luminol_blood" => Blood(id, "Greta's blood type is O-. Why is O- called the universal donor for red blood cells?",
                "Its cells have no A, B or Rh(D) antigens", "Its cells have all antigens", "Its plasma has no antibodies", "It is the most common type in the world",
                "Antibodies of the receiver attack foreign antigens. O- red cells carry none of the A, B or Rh(D) antigens, so they can be given in an emergency. O- plasma does contain Anti-A and Anti-B."),
            "ev_spatter_cooling" => Math(id, "The drop measures 9.0 mm x 26.3 mm. What does this long, thin shape show?",
                "The blood hit the surface at a shallow angle", "The blood fell straight down", "The blood was very cold", "The drop was larger than normal",
                "sin(theta) = 9.0 / 26.3 = 0.342, so theta is about 20 degrees. The smaller the angle between path and surface, the longer the stain becomes."),
            "ev_fingerprint_beaker" => Print(id, "Why is magnetic powder a good choice for a shiny steel case?",
                "The brush has no bristles, so it does not wipe the ridges away", "The powder dissolves the steel", "Magnets pull the sweat out of the metal", "The powder glows in the dark by itself",
                "With magnetic powder, the grains themselves form the brush. It touches the surface very lightly and the extra powder can be lifted off, so delicate ridge detail survives."),
            _ => null
        };

        private static StemQuizQuestion Case06(string id) => id switch
        {
            "ev_ransom_note" => Note(id, "The solvent front is at 8.0 cm and the Cyan pigment is at 6.72 cm. What is the Rf value?",
                "0.84", "1.19", "0.67", "14.72",
                "Rf = 6.72 cm / 8.0 cm = 0.84. Rf has no unit, because the centimetres cancel, and it always lies between 0 and 1."),
            "ev_copper_powder" => Flame(id, "Case 01's copper carbonate fizzed with acid, but these copper sulfate crystals do not. Why?",
                "Only the carbonate ion releases CO2 with acid", "Copper sulfate contains no copper", "Sulfate is too heavy to fizz", "The acid was too cold",
                "Both substances contain Cu2+, so both give a green flame. The fizz comes from the other ion: CO3^2- + 2H+ -> H2O + CO2. Sulfate does not react this way."),
            "ev_dna_swab" => Dna(id, "Tomas's DNA matches in all four bands, and Grace's matches in none. Why do people have different band patterns?",
                "They have different lengths of repeated DNA sections", "They have different numbers of bones", "Their DNA has a different electric charge", "Their DNA is made of different sugars",
                "At certain places in the genome short sequences are repeated, and the number of repeats differs from person to person. The fragments therefore have different lengths."),
            "ev_luminol_blood" => Blood(id, "Can a person with AB+ blood receive red blood cells from a type B- donor?",
                "Yes, because AB+ plasma has no Anti-A, Anti-B or Anti-Rh antibodies", "No, because AB+ has antibodies against B", "No, only AB+ blood is safe", "Yes, but only after the blood has been boiled",
                "AB+ people carry the A, B and Rh(D) antigens, so their bodies make no antibodies against them. They can receive red cells from every ABO and Rh type."),
            "ev_spatter_cooling" => Math(id, "The drop measures 15.0 mm x 17.3 mm. Which statement is right?",
                "It hit at about 60 degrees, so it is almost round", "It hit at about 15 degrees, so it is almost round", "It hit at exactly 90 degrees", "The angle cannot be found from W and L",
                "sin(theta) = 15.0 / 17.3 = 0.867, so theta is about 60 degrees. At 90 degrees W and L would be equal and the stain would be a circle."),
            "ev_fingerprint_beaker" => Print(id, "Which three basic patterns are used to sort fingerprints?",
                "Loop, whorl and arch", "Circle, square and line", "Thumb, index and ring", "Island, lake and river",
                "Loops are the most common pattern (about 60-65%), then whorls (about 30-35%) and arches (about 5%). The pattern only narrows the search. The minutiae identify the person."),
            _ => null
        };

        private static StemQuizQuestion Note(string id, string question, string right, string b, string c, string d, string why) =>
            Make(LabStationType.Chromatography, id, "STATION A: PAPER CHROMATOGRAPHY", Chem + " (Separation)", question, right, b, c, d, why);
        private static StemQuizQuestion Flame(string id, string question, string right, string b, string c, string d, string why) =>
            Make(LabStationType.FlameTest, id, "STATION B: FLAME & ACID TEST", Chem + " (Ions & Reactions)", question, right, b, c, d, why);
        private static StemQuizQuestion Dna(string id, string question, string right, string b, string c, string d, string why) =>
            Make(LabStationType.GelElectrophoresis, id, "STATION C: DNA GEL ELECTROPHORESIS", Bio + " (Biotechnology)", question, right, b, c, d, why);
        private static StemQuizQuestion Blood(string id, string question, string right, string b, string c, string d, string why) =>
            Make(LabStationType.BloodTyping, id, "STATION D: SEROLOGY & BLOOD TYPING", Bio + " (Immunology)", question, right, b, c, d, why);
        private static StemQuizQuestion Math(string id, string question, string right, string b, string c, string d, string why) =>
            Make(LabStationType.ForensicMath, id, "STATION E: SPATTER & NEWTON'S COOLING", Phys, question, right, b, c, d, why);
        private static StemQuizQuestion Print(string id, string question, string right, string b, string c, string d, string why) =>
            Make(LabStationType.FingerprintMatcher, id, "STATION F: AFIS FINGERPRINT MINUTIAE", Bio + " (Skin & Identification)", question, right, b, c, d, why);

        private static StemQuizQuestion Make(LabStationType station, string id, string label, string tag, string question,
            string right, string b, string c, string d, string why) => new StemQuizQuestion
        {
            station = station, evidenceId = id, stationLabel = label, curriculumTag = tag, question = question,
            options = new[] { right, b, c, d }, correctIndex = 0, scientificExplanation = why
        };

        /// <summary>A copy with its options in random order and lettered A) to D).</summary>
        public static StemQuizQuestion Shuffled(StemQuizQuestion q)
        {
            int n = q.options.Length;
            var order = new int[n];
            for (int i = 0; i < n; i++)
            {
                int j = Random.Range(0, i + 1);
                order[i] = order[j];
                order[j] = i;
            }

            var options = new string[n];
            for (int i = 0; i < n; i++)
            {
                string text = q.options[order[i]];
                if (text.Length > 3 && text[1] == ')') text = text.Substring(3); // drop the old letter
                options[i] = $"{(char)('A' + i)}) {text}";
            }

            return new StemQuizQuestion
            {
                station = q.station, evidenceId = q.evidenceId, stationLabel = q.stationLabel, curriculumTag = q.curriculumTag,
                question = q.question, options = options, correctIndex = System.Array.IndexOf(order, q.correctIndex),
                scientificExplanation = q.scientificExplanation
            };
        }
    }
}
