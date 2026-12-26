using System.Collections.Generic;
using UnityEngine;

namespace ForensicLab.Core
{
    /// <summary>
    /// Cases 04 to 06. Every case has the same eight clues under the same evidence ids:
    /// six for the lab stations and two records that need no lab test.
    /// </summary>
    public partial class CaseDataSO
    {
        /// <summary>Case 04: Sodium (yellow flame, soda ash), blood type B+, 45 degree impact.</summary>
        public void InitializeCase04()
        {
            Describe("CASE-04", 4, "The Midnight Museum Heist", "Na+ Yellow Flame • Soda Ash pH 11.4 • Blood Type B+",
                "The Sunstone Mask is gone from the Royal Gallery and night guard Walter Finch was found unconscious. " +
                "Identify the white powder on the smashed display case, date the attack, and find out who had a perfect copy ready.",
                "CASE SOLVED: Restoration artist Anton Brandt swapped the Sunstone Mask for his own copy. Sodium (Na+) yellow flame and pH 11.4 soda ash, " +
                "Blood Type B+, the varnish jar AFIS print and DNA [900, 610, 365, 165 bp] prove his guilt. " +
                "Dr. Meera's 10:00 PM statement was refuted by cooling math, and Rosa's note matched Rf [0.72, 0.60, 0.26, 0.18].");
            briefingBeats = new[]
            {
                "11:15 PM — The Royal Gallery. Night guard Walter Finch was attacked, and the display case is smashed...",
                "The Sunstone Mask is missing. White powder covers the broken glass, and a note was dropped on the marble floor...",
                "A curator, a restorer, a guide. One of them took a four-hundred-year-old treasure. Find the proof."
            };
            topicTimeLabel = "ASK ABOUT 9:00 PM";
            topicPlaceLabel = "ASK ABOUT THE MASK";

            Clues("Royal Gallery", "Restoration Workshop", "Delivery Bay", "suspect_anton",
                blood: ("Luminol Blood Trail (B+)",
                    "[UV CHEMILUMINESCENCE]\nWiped droplets leading away from the smashed display case.",
                    "Blood that someone mopped off the marble floor after cutting a hand on the display glass.",
                    "Serology: Agglutinated in Anti-B & Anti-Rh, smooth in Anti-A -> Blood Type B+ (matches Anton Brandt)."),
                note: ("Folded Gallery Note",
                    "\"CAMERA 3 IS OFF UNTIL ELEVEN. USE THE SIDE DOOR.\"",
                    "Handwritten note found on the visitor bench of the Royal Gallery.",
                    "Chromatography Rf: [0.72, 0.60, 0.26, 0.18] matches Rosa Delgado's pen."),
                powder: ("White Powder on Display Glass (pH 11.4)",
                    "SAMPLE TAG #MU-05: Fine white powder from the edge of the cut glass. pH = 11.4 (Strongly alkaline).",
                    "White powder left around the hole in the display case. It fizzes when acid touches it.",
                    "Flame Test: Intense Yellow (Na+ Sodium) + Acid Fizz -> Sodium Carbonate, the soda ash used to clean stone (Anton Brandt)."),
                dna: ("Display Case Latch DNA Swab",
                    "SWAB #MU-08: Skin cells from the forced brass latch.",
                    "Biological swab from the latch of the Sunstone Mask display case.",
                    "Gel Electrophoresis: 4-band profile [900, 610, 365, 165 bp] matches Anton Brandt."),
                thermal: ("Guard's Thermal Log & Blood Drop",
                    "MEDIC LOG: Ambient = 19.0 C | Guard Core = 32.7 C | Discovery = 11:15 PM | Drop: 14.0mm x 19.8mm.",
                    "Blood drop (14.0mm x 19.8mm) and the guard's core temperature, 32.7 C in the 19.0 C workshop.",
                    "Impact Angle = 45.0 deg; Cooling places the attack at ~9:00 PM, breaking Meera's 10:00 PM claim."),
                print: ("Varnish Jar AFIS Latent Print",
                    "VARNISH JAR #11: Clear thumbprint on the glass shoulder. Dust & align 3 AFIS minutiae.",
                    "Latent fingerprint on a jar of fresh varnish, the same varnish that covers the copied mask.",
                    "AFIS 3-Minutiae Match: Bifurcation, Ridge Ending & Loop match Anton Brandt."),
                log: ("Gallery Door Log",
                    "DOOR TERMINAL: \"20:52 — Keycard #07 (A. BRANDT) -> ROYAL GALLERY.\"",
                    "Digital door record that contradicts Anton Brandt's workshop alibi.",
                    "The door log proves Anton Brandt entered the Royal Gallery at 8:52 PM."),
                trace: ("Restorer's Gloves (Na+ Trace)",
                    "GLOVES (A. BRANDT): Soda ash in the seams and a fresh cut in the right palm.",
                    "Leather work gloves left on a delivery crate, dusted with white soda ash.",
                    "The gloves carry Sodium (Na+) soda ash that matches the display case."));

            suspects = new List<SuspectProfile>
            {
                Suspect("suspect_meera", "Dr. Meera Iyer", "Chief Curator", "10:00 PM",
                    "I wished Walter good night at 10:00 PM. He was perfectly fine and the mask was in its case.",
                    "Newton's Cooling places the attack at ~9:00 PM, so Meera cannot have spoken to a healthy guard at 10:00 PM.",
                    BloodTypeEnum.A_Positive, ChemicalIonType.Calcium_Ca,
                    new[] { 0.64f, 0.46f, 0.20f, 0.10f }, new[] { 990, 720, 410, 210 },
                    new[] { new Vector2(0.23f, 0.71f), new Vector2(0.55f, 0.41f), new Vector2(0.79f, 0.23f) },
                    ("\"I was not in the museum at 9:00 PM. I had an interview with another museum, and nobody here was supposed to know. So I invented the good night at ten.\"",
                        "Motive: Secretly Leaving for a Rival Museum", true),
                    ("\"The mask left its case only once this year, for cleaning. Anton kept it in the workshop for five whole weeks. A cleaning takes three days.\"",
                        "Intel: Anton kept the mask for five weeks", false)),
                Suspect("suspect_anton", "Anton Brandt", "Restoration Artist", "All Evening",
                    "I was varnishing a picture frame in the workshop all evening. I have not entered the Royal Gallery for days.",
                    "Na+ yellow flame, soda ash, B+ blood, DNA and the varnish jar print prove Anton cut open the display case.",
                    BloodTypeEnum.B_Positive, ChemicalIonType.Sodium_Na,
                    new[] { 0.58f, 0.50f, 0.30f, 0.12f }, new[] { 900, 610, 365, 165 },
                    new[] { new Vector2(0.30f, 0.75f), new Vector2(0.53f, 0.45f), new Vector2(0.74f, 0.28f) },
                    ("\"At 9:00 PM I was waiting for varnish to dry. Yes, they are closing my workshop after thirty years, and nobody even asked me! But being angry is not a crime.\"",
                        "Motive: His Workshop is Being Closed", true),
                    ("\"That mask? Nobody would notice if it were a copy. The weight, the crack on the left cheek, everything can be made again... in theory.\"",
                        "Slip-up: Knows exactly how to copy the mask", true)),
                Suspect("suspect_rosa", "Rosa Delgado", "Gallery Guide", "8:00 PM",
                    "I finished my last tour at 8:00 PM and went home. I never wrote any note.",
                    "Chromatography Rf [0.72, 0.60, 0.26, 0.18] proves Rosa wrote the gallery note.",
                    BloodTypeEnum.O_Positive, ChemicalIonType.Potassium_K,
                    new[] { 0.72f, 0.60f, 0.26f, 0.18f }, new[] { 830, 520, 290, 140 },
                    new[] { new Vector2(0.18f, 0.63f), new Vector2(0.46f, 0.52f), new Vector2(0.81f, 0.34f) },
                    ("\"Fine, the note is mine. I let two art students in through the side door so they could draw without the crowds. They left at 8:30 PM. I would lose my job for that!\"",
                        "Motive: Let Students In After Closing", true),
                    ("\"When we left, I saw Anton push a covered trolley towards the Royal Gallery. He said it was a picture frame. It was much too small for a frame.\"",
                        "Intel: Saw Anton with a covered trolley", false))
            };

            Lab("suspect_anton", BloodTypeEnum.B_Positive, "suspect_rosa", new[] { 0.72f, 0.60f, 0.26f, 0.18f },
                ChemicalIonType.Sodium_Na, 11.4f, true,
                new BloodSpatterAndCoolingParams
                {
                    spatterWidthMm = 14.0f, spatterLengthMm = 19.8f, ambientTempC = 19.0f, bodyCoreTempC = 32.7f,
                    coolingConstantK = 0.12f, discoveryHour24 = 23.25f, affectedSuspectId = "suspect_meera"
                });
        }

        /// <summary>Case 05: Calcium chloride (brick red but no fizz), blood type O-, 20 degree impact.</summary>
        public void InitializeCase05()
        {
            Describe("CASE-05", 5, "The Night Express Mystery", "Ca2+ Without Fizz • 20° Impact Angle • Blood Type O-",
                "Somewhere in the snow, diamond courier Edmund Vale was attacked on board the Northern Star express and his case was emptied. " +
                "Nobody has left the train. Tell calcium chloride from calcium carbonate and work out when it really happened.",
                "CASE SOLVED: Train manager Greta Lindqvist robbed the diamond courier. Calcium (Ca2+) brick-red flame without any fizz (de-icing salt), " +
                "Blood Type O-, the courier case AFIS print and DNA [960, 650, 380, 190 bp] prove her guilt. " +
                "Farah's 8:45 PM dessert was refuted by cooling math, and Ravi's card matched Rf [0.78, 0.44, 0.36, 0.08].");
            briefingBeats = new[]
            {
                "10:30 PM — The Northern Star express, stopped by snow. Diamond courier Edmund Vale was found in the luggage van...",
                "His steel case is open and empty. In the dining car: a used cup, white crystals, and a message on a menu card...",
                "The doors have been locked since the last station. The thief is still on board. Follow the evidence."
            };
            topicTimeLabel = "ASK ABOUT 7:30 PM";
            topicPlaceLabel = "ASK ABOUT THE LUGGAGE";

            Clues("Dining Car", "Luggage Van", "Guard's Cabin", "suspect_greta",
                blood: ("Luminol Blood Trail (O-)",
                    "[UV CHEMILUMINESCENCE]\nDroplets on the carpet, washed with soda water.",
                    "Blood trail beside the fallen chair, cleaned in a hurry before dinner was served.",
                    "Serology: Smooth in Anti-A, Anti-B & Anti-Rh -> Blood Type O- (matches Greta Lindqvist)."),
                note: ("Message on a Menu Card",
                    "\"TABLE 3 AFTER THE SOUP. BRING MY LETTERS.\"",
                    "Handwritten message on the back of a dining car menu.",
                    "Chromatography Rf: [0.78, 0.44, 0.36, 0.08] matches Ravi Menon's fountain pen."),
                powder: ("White Crystals on the Tray (pH 6.5)",
                    "SAMPLE TAG #NX-04: Damp white crystals from the serving tray. pH = 6.5 (Nearly neutral).",
                    "White crystals that pull water from the air. They stay calm when acid touches them.",
                    "Flame Test: Brick Red (Ca2+ Calcium), No Fizz -> Calcium Chloride, the salt that keeps train steps free of ice (Greta Lindqvist)."),
                dna: ("Teacup Rim DNA Swab",
                    "SWAB #NX-07: Saliva from the cup beside the courier's plate.",
                    "Biological swab from a cup that did not belong to the courier.",
                    "Gel Electrophoresis: 4-band profile [960, 650, 380, 190 bp] matches Greta Lindqvist."),
                thermal: ("Courier's Thermal Log & Blood Drop",
                    "TRAIN DOCTOR: Ambient = 14.0 C | Courier Core = 30.0 C | Discovery = 10:30 PM | Drop: 9.0mm x 26.3mm.",
                    "Long blood drop (9.0mm x 26.3mm) and the courier's core temperature, 30.0 C in the 14.0 C luggage van.",
                    "Impact Angle = 20.0 deg; Cooling places the attack at ~7:30 PM, breaking Farah's 8:45 PM claim."),
                print: ("Courier Case AFIS Latent Print",
                    "STEEL CASE #NX-01: Thumbprint on the inside of the lid. Dust & align 3 AFIS minutiae.",
                    "Latent fingerprint inside the courier's emptied diamond case.",
                    "AFIS 3-Minutiae Match: Bifurcation, Ridge Ending & Loop match Greta Lindqvist."),
                log: ("Master Key Log",
                    "DOOR SYSTEM: \"19:24 — MASTER KEY (G. LINDQVIST) -> LUGGAGE VAN.\"",
                    "Electronic lock record that contradicts Greta Lindqvist's engine alibi.",
                    "The key log proves Greta Lindqvist opened the luggage van at 7:24 PM."),
                trace: ("Snow Boots (Ca2+ Trace)",
                    "BOOTS (G. LINDQVIST): White salt crystals in the treads, still damp.",
                    "Heavy snow boots in the guard's cabin, with white crystals stuck in the soles.",
                    "The boots carry Calcium Chloride (Ca2+) that matches the dining car tray."));

            suspects = new List<SuspectProfile>
            {
                Suspect("suspect_farah", "Farah Qureshi", "Antique Dealer", "8:45 PM",
                    "I shared a dessert with Mr. Vale at 8:45 PM. He was in an excellent mood.",
                    "Newton's Cooling places the attack at ~7:30 PM, so Farah cannot have eaten with the courier at 8:45 PM.",
                    BloodTypeEnum.B_Negative, ChemicalIonType.Copper_Cu,
                    new[] { 0.67f, 0.39f, 0.23f, 0.13f }, new[] { 1020, 700, 440, 220 },
                    new[] { new Vector2(0.22f, 0.68f), new Vector2(0.58f, 0.42f), new Vector2(0.78f, 0.21f) },
                    ("\"There was no dessert. At 7:30 PM I was in my cabin, repairing a vase that I had sold as undamaged. I needed a witness, so I said that I was with him.\"",
                        "Motive: Hiding a Broken Antique", true),
                    ("\"I asked for my trunk after dinner. Greta told me the luggage van was closed because of the snow. Strange, because its light was on.\"",
                        "Intel: Greta kept passengers out of the luggage van", false)),
                Suspect("suspect_greta", "Greta Lindqvist", "Train Manager", "All Evening",
                    "I was with the driver in the engine all evening because of the snow. I never went near the luggage van.",
                    "Ca2+ brick-red flame, O- blood, DNA, the case print and the master key log prove Greta robbed the courier.",
                    BloodTypeEnum.O_Negative, ChemicalIonType.Calcium_Ca,
                    new[] { 0.61f, 0.53f, 0.28f, 0.15f }, new[] { 960, 650, 380, 190 },
                    new[] { new Vector2(0.32f, 0.72f), new Vector2(0.55f, 0.48f), new Vector2(0.77f, 0.30f) },
                    ("\"At 7:30 PM I was in the engine, ask anyone! Yes, this line closes in spring and I will be out of work. Everybody on this train has worries.\"",
                        "Motive: The Railway Line is Closing", true),
                    ("\"The luggage van? A steel case with foam slots is hard to miss, even under three blankets... I mean, that is where I would hide one.\"",
                        "Slip-up: Knew where the courier hid his case", true)),
                Suspect("suspect_ravi", "Ravi Menon", "Concert Pianist", "8:00 PM",
                    "I played the piano until 8:00 PM. I did not write to anybody.",
                    "Chromatography Rf [0.78, 0.44, 0.36, 0.08] proves Ravi wrote the message on the menu card.",
                    BloodTypeEnum.A_Positive, ChemicalIonType.Sodium_Na,
                    new[] { 0.78f, 0.44f, 0.36f, 0.08f }, new[] { 850, 540, 310, 150 },
                    new[] { new Vector2(0.16f, 0.64f), new Vector2(0.49f, 0.53f), new Vector2(0.83f, 0.36f) },
                    ("\"All right, I wrote the card. Vale had bought my private letters and wanted to sell them to a newspaper. I only wanted to buy them back.\"",
                        "Motive: The Courier Had His Private Letters", true),
                    ("\"During my second song Greta walked past the piano with wet boots and a blanket over her arm. She left white footprints on the carpet.\"",
                        "Intel: Saw Greta with wet boots and a blanket", false))
            };

            Lab("suspect_greta", BloodTypeEnum.O_Negative, "suspect_ravi", new[] { 0.78f, 0.44f, 0.36f, 0.08f },
                ChemicalIonType.Calcium_Ca, 6.5f, false,
                new BloodSpatterAndCoolingParams
                {
                    spatterWidthMm = 9.0f, spatterLengthMm = 26.3f, ambientTempC = 14.0f, bodyCoreTempC = 30.0f,
                    coolingConstantK = 0.12f, discoveryHour24 = 22.5f, affectedSuspectId = "suspect_farah"
                });
        }

        /// <summary>Case 06: Copper sulfate (green flame, acidic, no fizz), blood type AB+, 60 degree impact.</summary>
        public void InitializeCase06()
        {
            Describe("CASE-06", 6, "The Cricket Final Sabotage", "Cu2+ Without Fizz • 60° Impact Angle • Blood Type AB+",
                "On the night before the cricket final, umpire Dennis Hale was attacked and the pitch was poisoned with a blue-green chemical. " +
                "Test the crystals, find the real time of the attack, and name the saboteur before the first ball.",
                "CASE SOLVED: Head groundskeeper Tomas Pereira sabotaged the cricket final. Copper (Cu2+) green flame at pH 4.2 without fizz (copper sulfate), " +
                "Blood Type AB+, the water flask AFIS print and DNA [930, 580, 350, 170 bp] prove his guilt. " +
                "Kabir's 9:45 PM meeting was refuted by cooling math, and Grace's cue card matched Rf [0.84, 0.50, 0.24, 0.10].");
            briefingBeats = new[]
            {
                "11:00 PM — The night before the cricket final. Umpire Dennis Hale was found unconscious in the grounds store...",
                "Blue-green crystals burn the grass of the pitch. In the dressing room: more crystals and a strange cue card...",
                "Fifty thousand fans arrive in the morning. A captain, a groundskeeper, a producer. Who wanted to stop the match?"
            };
            topicTimeLabel = "ASK ABOUT 8:30 PM";
            topicPlaceLabel = "ASK ABOUT THE PITCH";

            Clues("Dressing Room", "Grounds Store", "Players' Tunnel", "suspect_tomas",
                blood: ("Luminol Blood Trail (AB+)",
                    "[UV CHEMILUMINESCENCE]\nDroplets on the dressing room floor, washed off with a sponge.",
                    "Blood trail beside the spilled kit bag, leading towards the grounds store.",
                    "Serology: Agglutinated in Anti-A, Anti-B & Anti-Rh -> Blood Type AB+ (matches Tomas Pereira)."),
                note: ("Broadcast Cue Card",
                    "\"DELAY THE TOSS. WE NEED TWENTY MORE MINUTES.\"",
                    "Handwritten cue card found on the dressing room table.",
                    "Chromatography Rf: [0.84, 0.50, 0.24, 0.10] matches Grace Whitlock's marker."),
                powder: ("Blue-Green Crystals (pH 4.2)",
                    "SAMPLE TAG #CF-03: Blue-green crystals from the dressing room table. pH = 4.2 (Acidic).",
                    "Blue-green crystals like the ones on the burnt grass. They stay calm when acid touches them.",
                    "Flame Test: Emerald Green (Cu2+ Copper), No Fizz -> Copper Sulfate, a lawn fungicide (Tomas Pereira)."),
                dna: ("Umpire's Whistle DNA Swab",
                    "SWAB #CF-06: Skin cells from the torn whistle cord.",
                    "Biological swab from the cord that was pulled off the umpire's neck.",
                    "Gel Electrophoresis: 4-band profile [930, 580, 350, 170 bp] matches Tomas Pereira."),
                thermal: ("Umpire's Thermal Log & Blood Drop",
                    "TEAM DOCTOR: Ambient = 22.0 C | Umpire Core = 33.1 C | Discovery = 11:00 PM | Drop: 15.0mm x 17.3mm.",
                    "Almost round blood drop (15.0mm x 17.3mm) and the umpire's core temperature, 33.1 C in the 22.0 C store.",
                    "Impact Angle = 60.1 deg; Cooling places the attack at ~8:30 PM, breaking Kabir's 9:45 PM claim."),
                print: ("Water Flask AFIS Latent Print",
                    "STEEL FLASK #CF-09: Thumbprint below the cap. Dust & align 3 AFIS minutiae.",
                    "Latent fingerprint on the steel flask that was used to mix the chemical.",
                    "AFIS 3-Minutiae Match: Bifurcation, Ridge Ending & Loop match Tomas Pereira."),
                log: ("Tunnel Gate Log",
                    "GATE TERMINAL: \"20:21 — KEY #02 (T. PEREIRA) -> DRESSING ROOM.\"",
                    "Digital gate record that contradicts Tomas Pereira's early-night alibi.",
                    "The gate log proves Tomas Pereira entered the dressing room at 8:21 PM."),
                trace: ("Grounds Boots (Cu2+ Trace)",
                    "BOOTS (T. PEREIRA): Blue-green crystals and pitch clay in the treads.",
                    "Work boots left in the tunnel, with blue-green crystals stuck in the soles.",
                    "The boots carry Copper Sulfate (Cu2+) that matches the dressing room crystals."));

            suspects = new List<SuspectProfile>
            {
                Suspect("suspect_kabir", "Kabir Anand", "Team Captain", "9:45 PM",
                    "I discussed the pitch with the umpire at 9:45 PM, right here in the dressing room.",
                    "Newton's Cooling places the attack at ~8:30 PM, so Kabir cannot have met the umpire at 9:45 PM.",
                    BloodTypeEnum.O_Negative, ChemicalIonType.Sodium_Na,
                    new[] { 0.65f, 0.41f, 0.29f, 0.17f }, new[] { 1000, 690, 450, 205 },
                    new[] { new Vector2(0.20f, 0.66f), new Vector2(0.56f, 0.39f), new Vector2(0.76f, 0.25f) },
                    ("\"I was with a doctor at 8:30 PM. My shoulder is injured, and if the selectors find out, I do not play tomorrow. I made up the meeting to hide it.\"",
                        "Motive: Hiding a Shoulder Injury", true),
                    ("\"The pitch was perfect this morning. Tomas would not let anyone walk on it, not even me. He said tomorrow nobody would need it anyway.\"",
                        "Intel: Tomas said nobody would need the pitch", false)),
                Suspect("suspect_tomas", "Tomas Pereira", "Head Groundskeeper", "7:00 PM",
                    "I locked my store at 7:00 PM and went to bed early. A final starts early for a groundskeeper.",
                    "Cu2+ green flame, AB+ blood, DNA, the flask print and the gate log prove Tomas attacked the umpire and ruined the pitch.",
                    BloodTypeEnum.AB_Positive, ChemicalIonType.Copper_Cu,
                    new[] { 0.59f, 0.55f, 0.32f, 0.14f }, new[] { 930, 580, 350, 170 },
                    new[] { new Vector2(0.28f, 0.76f), new Vector2(0.52f, 0.44f), new Vector2(0.73f, 0.31f) },
                    ("\"I was asleep at 8:30 PM! After this final they roll out plastic grass and send me home. Twenty-two years I looked after that field. Would you not be bitter?\"",
                        "Motive: To be Replaced by Artificial Grass", true),
                    ("\"Blue-green crystals on the grass? They must have been mixed in a steel flask, nobody would notice that... At least, that is what I imagine.\"",
                        "Slip-up: Knew about the crystals and the flask", true)),
                Suspect("suspect_grace", "Grace Whitlock", "Broadcast Producer", "8:15 PM",
                    "I was in the broadcast van from 8:15 PM. That cue card is not my handwriting.",
                    "Chromatography Rf [0.84, 0.50, 0.24, 0.10] proves Grace wrote the cue card.",
                    BloodTypeEnum.A_Negative, ChemicalIonType.Potassium_K,
                    new[] { 0.84f, 0.50f, 0.24f, 0.10f }, new[] { 820, 500, 305, 135 },
                    new[] { new Vector2(0.17f, 0.60f), new Vector2(0.45f, 0.51f), new Vector2(0.84f, 0.37f) },
                    ("\"Yes, I wrote it. Our main camera was broken and I wanted the toss to start later. A short delay hurts nobody. I was too embarrassed to say so.\"",
                        "Motive: Covering up a Broken Camera", true),
                    ("\"Our test camera showed someone on the pitch around 8:00 PM with a watering can. Who waters grass in the dark? The person wore a wide hat, like Tomas does.\"",
                        "Intel: Camera saw a wide hat on the pitch", false))
            };

            Lab("suspect_tomas", BloodTypeEnum.AB_Positive, "suspect_grace", new[] { 0.84f, 0.50f, 0.24f, 0.10f },
                ChemicalIonType.Copper_Cu, 4.2f, false,
                new BloodSpatterAndCoolingParams
                {
                    spatterWidthMm = 15.0f, spatterLengthMm = 17.3f, ambientTempC = 22.0f, bodyCoreTempC = 33.1f,
                    coolingConstantK = 0.12f, discoveryHour24 = 23.0f, affectedSuspectId = "suspect_kabir"
                });
        }

        // ------------------------------------------------------------------ Helpers

        private void Describe(string id, int number, string title, string tagline, string brief, string solved)
        {
            caseId = id;
            caseNumber = number;
            caseTitle = title;
            caseTagline = tagline;
            isUnlockedByDefault = false;
            briefing = brief;
            caseSolvedSummary = solved;
            requiredLinksToSolve = 3;
            hasDualAngleBallistics = false;
        }

        /// <summary>The culprit matches blood, DNA, fingerprint and powder; the note and the cooling time belong to the other two.</summary>
        private void Lab(string culprit, BloodTypeEnum blood, string noteWriter, float[] noteRf,
            ChemicalIonType ion, float ph, bool fizzes, BloodSpatterAndCoolingParams math)
        {
            primaryCulpritId = serologyMatchingSuspectId = dnaMatchingSuspectId = afisMatchingSuspectId = culprit;
            sceneBloodType = blood;
            chromatographyParams = new ChromatographyCaseParams { solventFrontCm = 10.0f, crimeNoteRf = noteRf, matchingSuspectId = noteWriter };
            toxicologyParams = new ToxicologyCaseParams { mysteryIon = ion, samplePh = ph, fizzesWithAcid = fizzes, matchingSuspectId = culprit };
            mathParams = math;
            foreach (var s in suspects) s.isCulprit = s.suspectId == culprit;
        }

        private void Clues(string main, string vault, string dock, string culprit,
            (string title, string written, string about, string result) blood,
            (string title, string written, string about, string result) note,
            (string title, string written, string about, string result) powder,
            (string title, string written, string about, string result) dna,
            (string title, string written, string about, string result) thermal,
            (string title, string written, string about, string result) print,
            (string title, string written, string about, string result) log,
            (string title, string written, string about, string result) trace)
        {
            EvidenceItemData Clue(string id, string key, string room, (string title, string written, string about, string result) text,
                EvidenceCategory category, LabStationType station) => new EvidenceItemData
            {
                evidenceId = id, locationKey = key, locationName = room,
                title = text.title, writtenContent = text.written, description = text.about, labResultSummary = text.result,
                category = category, targetStation = station
            };

            evidenceItems = new List<EvidenceItemData>
            {
                Clue("ev_luminol_blood", "lab4b", main, blood, EvidenceCategory.BiologicalLuminol, LabStationType.BloodTyping),
                Clue("ev_ransom_note", "lab4b", main, note, EvidenceCategory.ChromatographyNote, LabStationType.Chromatography),
                Clue("ev_copper_powder", "lab4b", main, powder, EvidenceCategory.ToxicologyPowder, LabStationType.FlameTest),
                Clue("ev_dna_swab", "lab4b", main, dna, EvidenceCategory.DNASample, LabStationType.GelElectrophoresis),
                Clue("ev_spatter_cooling", "vault", vault, thermal, EvidenceCategory.BloodSpatter, LabStationType.ForensicMath),
                Clue("ev_fingerprint_beaker", "vault", vault, print, EvidenceCategory.FingerprintLatent, LabStationType.FingerprintMatcher),
                Clue("ev_dock_logbook", "dock", dock, log, EvidenceCategory.ChromatographyNote, LabStationType.Chromatography),
                Clue("ev_dock_boots", "dock", dock, trace, EvidenceCategory.ToxicologyPowder, LabStationType.FlameTest)
            };
            evidenceItems[0].requiresLuminolAndUV = true;
            for (int i = 6; i < 8; i++)
            {
                evidenceItems[i].noLabNeeded = true;
                evidenceItems[i].linkedSuspectId = culprit;
            }
        }

        private static SuspectProfile Suspect(string id, string name, string role, string alibiTime, string alibi, string broken,
            BloodTypeEnum blood, ChemicalIonType ion, float[] rf, int[] dna, Vector2[] minutiae,
            (string line, string tag, bool nervous) time, (string line, string tag, bool nervous) place) => new SuspectProfile
        {
            suspectId = id, fullName = name, role = role, alibiTime = alibiTime, alibiStatement = alibi, alibiBrokenExplanation = broken,
            bloodType = blood, traceIon = ion, penRfValues = rf, dnaFragmentSizesBp = dna, fingerprintMinutiae = minutiae,
            timeAnswer = time.line, timeMotive = time.tag, timeNervous = time.nervous,
            placeAnswer = place.line, placeMotive = place.tag, placeNervous = place.nervous
        };
    }
}
