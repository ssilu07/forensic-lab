using System.Collections.Generic;
using ForensicLab.Core;
using ForensicLab.CrimeScene;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ForensicLab.Editor
{
    /// <summary>
    /// Builds the crime scene rooms of Case 02 and later in the open scene.
    /// This file holds Case 02 (charity gala), Case 03 (bio-vault) and the shared building blocks.
    /// Every case has three rooms, stored under the same location keys as Case 01: "lab4b" (main room), "vault", "dock".
    /// To give a new case its own rooms, add a Build method and list it in <see cref="Build"/>.
    /// </summary>
    public static partial class CaseLocationBuilder
    {
        private const string MatFolder = "Assets/ForensicLab/Materials/Locations";
        private const string MeshFolder = "Assets/ForensicLab/Models/Locations";
        private const float Half = 4.6f;   // the player can walk to 4.2 m
        private const float Height = 3.6f;

        [MenuItem("ForensicLab/Build Case Locations")]
        public static void BuildInOpenScene()
        {
            var gsm = Object.FindFirstObjectByType<GameStateManager>(FindObjectsInactive.Include);
            if (gsm == null || gsm.crimeSceneRoot == null)
            {
                Debug.LogError("No GameStateManager with a crime scene root in the open scene.");
                return;
            }
            Build(gsm);
            EditorUtility.SetDirty(gsm);
            EditorSceneManager.MarkSceneDirty(gsm.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        public static void Build(GameStateManager gsm)
        {
            EnsureFolder("Assets/ForensicLab/Materials", "Locations");
            EnsureFolder("Assets/ForensicLab/Models", "Locations");

            foreach (var set in gsm.extraCaseLocations)
            {
                foreach (var room in new[] { set.mainRoot, set.vaultRoot, set.dockRoot })
                    if (room != null) Object.DestroyImmediate(room);
            }
            gsm.extraCaseLocations.Clear();

            Transform root = gsm.crimeSceneRoot.transform;
            gsm.extraCaseLocations.Add(new CaseLocationSet
            {
                caseId = "CASE-02",
                mainRoot = BuildGalaLounge(root),
                vaultRoot = BuildWineCellar(root),
                dockRoot = BuildServicePantry(root),
                mainTab = "VIP LOUNGE", vaultTab = "WINE CELLAR", dockTab = "PANTRY",
                luminolSpot = "the broken glass tray"
            });
            gsm.extraCaseLocations.Add(new CaseLocationSet
            {
                caseId = "CASE-03",
                mainRoot = BuildAirlock(root),
                vaultRoot = BuildCryoChamber(root),
                dockRoot = BuildSecurityBay(root),
                mainTab = "AIRLOCK", vaultTab = "CRYO-CORE", dockTab = "SECURITY BAY",
                luminolSpot = "the shattered blast glass"
            });
            BuildCampaign2(gsm, root);
            DressCase01(gsm);
        }

        // ------------------------------------------------------------------ CASE 02

        private static GameObject BuildGalaLounge(Transform root)
        {
            var wall = Mat("Gala_Wall", 0.36f, 0.09f, 0.12f);
            var wood = Mat("Gala_Wood", 0.24f, 0.12f, 0.06f, 0f, 0.45f);
            var gold = Mat("Gold", 0.85f, 0.62f, 0.24f, 0.75f, 0.6f);
            var cream = Mat("Cream", 0.80f, 0.74f, 0.62f);
            var cloth = Mat("Tablecloth", 0.40f, 0.34f, 0.26f, 0f, 0.1f);
            var carpet = Mat("Gala_Carpet", 0.42f, 0.04f, 0.08f, 0f, 0.1f);
            var curtain = Mat("Gala_Curtain", 0.52f, 0.05f, 0.09f, 0f, 0.2f);
            var night = Glow("Gala_NightSky", 0.05f, 0.10f, 0.24f, 0.6f);
            var bulb = Glow("WarmBulb", 1f, 0.80f, 0.45f, 2.2f);
            var glass = Glass("ClearGlass", 0.70f, 0.85f, 0.95f, 0.16f);
            var wine = Mat("RedWine", 0.42f, 0.01f, 0.06f, 0f, 0.5f);
            var leaf = Mat("Leaf", 0.12f, 0.32f, 0.14f);
            var rose = Mat("Rose", 0.75f, 0.10f, 0.16f);

            Transform r = Room(root, "Loc_Gala_VIPLounge", new Color(0.46f, 0.32f, 0.22f), PBRSurfaceKind.WoodCorkboard, wall, Mat("Gala_Ceiling", 0.42f, 0.36f, 0.28f));
            WallBand(r, 0.5f, 1.0f, 0.06f, wood);
            WallBand(r, 1.03f, 0.06f, 0.09f, gold);
            WallBand(r, Height - 0.12f, 0.14f, 0.09f, gold);
            Box(r, new Vector3(0f, 0.004f, 0.4f), new Vector3(4.3f, 0.008f, 7.2f), gold);
            Box(r, new Vector3(0f, 0.008f, 0.4f), new Vector3(4.1f, 0.012f, 7.0f), carpet);

            for (int i = -1; i <= 1; i++)
            {
                float x = i * 2.6f;
                Box(r, new Vector3(x, 1.95f, 4.55f), new Vector3(1.3f, 2.3f, 0.06f), night);
                Box(r, new Vector3(x, 1.95f, 4.51f), new Vector3(0.05f, 2.3f, 0.05f), gold);
                Box(r, new Vector3(x, 2.2f, 4.51f), new Vector3(1.3f, 0.05f, 0.05f), gold);
                for (int side = -1; side <= 1; side += 2)
                    for (int fold = 0; fold < 3; fold++)
                        Cylinder(r, new Vector3(x + side * (0.66f + fold * 0.10f), 1.85f, 4.44f), 0.07f, 2.7f, curtain);
                Cylinder(r, new Vector3(x, 3.22f, 4.42f), 0.03f, 1.95f, gold, new Vector3(0f, 0f, 90f));
            }

            var column = Lathe("Column", 20, (0.30f, 0f), (0.30f, 0.12f), (0.22f, 0.20f), (0.19f, 0.30f), (0.16f, 3.1f), (0.22f, 3.25f), (0.29f, 3.35f), (0.29f, Height));
            foreach (float x in new[] { -3.75f, 3.75f })
                foreach (float z in new[] { 0.2f, 3.7f })
                    Part(r, new Vector3(x, 0f, z), column, cream);

            // VIP table with the reserve decanter
            var round = Lathe("RoundTable", 28, (0.86f, 0.02f), (0.80f, 0.40f), (0.77f, 0.77f), (0.75f, 0.79f), (0f, 0.79f));
            Part(r, new Vector3(0f, 0f, 1.2f), round, cloth);
            var plate = Lathe("Plate", 18, (0.07f, 0f), (0.13f, 0.015f), (0.12f, 0.018f), (0f, 0.010f));
            foreach (var p in new[] { new Vector3(-0.5f, 0.79f, 1.35f), new Vector3(0.5f, 0.79f, 1.4f), new Vector3(0.05f, 0.79f, 1.72f) })
                Part(r, p, plate, cream);
            Candelabra(r, new Vector3(0f, 0.79f, 1.4f), gold, cream, bulb);
            Goblet(r, new Vector3(-0.34f, 0.79f, 1.55f), glass, wine);
            Goblet(r, new Vector3(0.36f, 0.79f, 1.62f), glass, wine);

            Chair(r, new Vector3(-1.2f, 0f, 1.35f), 90f, gold, curtain);
            Chair(r, new Vector3(1.2f, 0f, 1.5f), -90f, gold, curtain);
            Chair(r, new Vector3(0f, 0f, 2.4f), 180f, gold, curtain);
            var fallen = Chair(r, new Vector3(1.55f, 0.24f, 0.25f), 35f, gold, curtain);
            fallen.localRotation = Quaternion.Euler(-90f, 35f, 0f);

            foreach (float x in new[] { -2.75f, 2.75f })
            {
                Part(r, new Vector3(x, 0f, 2.9f), round, cloth, 0.85f);
                Part(r, new Vector3(x, 0.67f, 2.9f), Lathe("Vase", 16, (0.06f, 0f), (0.10f, 0.10f), (0.05f, 0.24f), (0.07f, 0.28f)), gold);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    var c = new Vector3(x + Mathf.Cos(a) * 0.11f, 1.02f + (i % 2) * 0.07f, 2.9f + Mathf.Sin(a) * 0.11f);
                    Sphere(r, c, 0.13f, i % 3 == 0 ? leaf : rose);
                }
                Goblet(r, new Vector3(x - 0.3f, 0.67f, 2.7f), glass, wine);
                Goblet(r, new Vector3(x + 0.3f, 0.67f, 2.65f), glass, wine);
            }

            // Chandelier
            var hub = Lathe("ChandelierHub", 16, (0f, -0.30f), (0.09f, -0.18f), (0.05f, 0f), (0.12f, 0.08f), (0.03f, 0.20f), (0.02f, 0.75f));
            Part(r, new Vector3(0f, 2.85f, 1.2f), hub, gold);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Cylinder(r, new Vector3(0f, 2.87f, 1.2f) + dir * 0.3f, 0.014f, 0.6f, gold, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                Sphere(r, new Vector3(0f, 2.95f, 1.2f) + dir * 0.6f, 0.09f, bulb);
            }
            Sign(r, "GRAND CHARITY GALA", new Vector3(0f, 3.0f, 4.36f), 0f, 2.6f, 0.28f, new Color(0.10f, 0.03f, 0.04f), new Color(1f, 0.82f, 0.42f));

            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(1.0f, 0.02f, -0.7f), 22f);

            // Clues
            var card = Clue(r, "Clue_SeatingCard", new Vector3(-0.42f, 0.79f, 0.88f), 14f, "ev_ransom_note", new Vector3(0.30f, 0.24f, 0.24f));
            Box(card, new Vector3(0f, 0.075f, 0f), new Vector3(0.20f, 0.15f, 0.008f), cream, new Vector3(16f, 0f, 0f));
            Box(card, new Vector3(0f, 0.075f, 0.042f), new Vector3(0.20f, 0.15f, 0.008f), cream, new Vector3(-16f, 0f, 0f));
            Sign(card, "TABLE 1\nVIP RESERVE", new Vector3(0f, 0.077f, -0.007f), 0f, 0.18f, 0.12f, new Color(0.93f, 0.88f, 0.76f), new Color(0.05f, 0.04f, 0.10f), 16f);

            var spilled = Clue(r, "Clue_PoisonedGlass", new Vector3(0.42f, 0.79f, 0.82f), 0f, "ev_copper_powder", new Vector3(0.34f, 0.28f, 0.30f));
            Goblet(spilled, Vector3.zero, glass, wine);
            var powder = Mat("WhitePowder", 0.92f, 0.92f, 0.88f, 0f, 0.05f);
            Part(spilled, new Vector3(0.11f, 0f, -0.03f), Lathe("PowderHeap", 14, (0.055f, 0f), (0.03f, 0.012f), (0f, 0.022f)), powder);
            Part(spilled, new Vector3(0f, 0.205f, 0f), Lathe("PowderRim", 16, (0.042f, 0f), (0.046f, 0.006f), (0.040f, 0.008f)), powder);

            var decanter = Clue(r, "Clue_ReserveDecanter", new Vector3(0f, 0.79f, 0.85f), 0f, "ev_dna_swab", new Vector3(0.26f, 0.42f, 0.26f));
            Part(decanter, Vector3.zero, Lathe("DecanterWine", 20, (0f, 0.008f), (0.100f, 0.010f), (0.112f, 0.06f), (0.075f, 0.12f), (0f, 0.12f)), wine);
            Part(decanter, Vector3.zero, Lathe("Decanter", 20, (0.105f, 0f), (0.122f, 0.06f), (0.085f, 0.13f), (0.032f, 0.19f), (0.028f, 0.29f), (0.045f, 0.32f)), glass);
            Part(decanter, new Vector3(0f, 0.255f, 0f), Lathe("DecanterCollar", 16, (0.032f, 0f), (0.036f, 0.01f), (0.032f, 0.02f)), gold);

            // The nicked finger left blood where the crystal tray broke
            var tray = Group(r, "BrokenStemwareTray", new Vector3(-1.45f, 0.015f, 0.15f), 25f);
            Part(tray, Vector3.zero, plate, gold, 1.9f);
            for (int i = 0; i < 9; i++)
                Box(tray, new Vector3(Mathf.Sin(i * 2.4f) * (0.10f + i * 0.035f), 0.03f, Mathf.Cos(i * 2.4f) * (0.10f + i * 0.035f)), new Vector3(0.05f, 0.004f, 0.09f), glass, new Vector3(i * 11f, i * 47f, i * 7f));
            LuminolTrail(r, new Vector3(-1.15f, 0.03f, 0.55f), 25f);

            Spot(r, "Gala_ChandelierKey", new Vector3(0f, 3.4f, 0.9f), new Vector3(90f, 0f, 0f), new Color(1f, 0.84f, 0.60f), 9f, 9f, 118f, true);
            Fill(r, "Gala_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(1f, 0.88f, 0.72f), 6f, 11f);
            Fill(r, "Gala_BackGlow", new Vector3(0f, 2.3f, 3.3f), new Color(1f, 0.70f, 0.42f), 4f, 7f);
            return Finish(r);
        }

        private static GameObject BuildWineCellar(Transform root)
        {
            var stone = Mat("Cellar_Stone", 0.34f, 0.30f, 0.26f);
            var stoneDark = Mat("Cellar_StoneDark", 0.22f, 0.19f, 0.17f);
            var oak = Mat("Cellar_Oak", 0.40f, 0.23f, 0.11f, 0f, 0.3f);
            var oakDark = Mat("Cellar_OakDark", 0.22f, 0.12f, 0.06f, 0f, 0.3f);
            var iron = Mat("Iron", 0.16f, 0.16f, 0.18f, 0.7f, 0.4f);
            var bottleGreen = Mat("BottleGreen", 0.05f, 0.20f, 0.10f, 0f, 0.85f);
            var bottleRed = Mat("BottleRed", 0.26f, 0.03f, 0.06f, 0f, 0.85f);
            var bulb = Glow("WarmBulb", 1f, 0.80f, 0.45f, 2.2f);
            var glass = Glass("ClearGlass", 0.70f, 0.85f, 0.95f, 0.16f);

            Transform r = Room(root, "Loc_Gala_WineCellar", new Color(0.36f, 0.30f, 0.25f), PBRSurfaceKind.WoodCorkboard, stone, stoneDark);

            // Stone courses and timber beams
            for (int i = 0; i < 5; i++) WallBand(r, 0.45f + i * 0.66f, 0.025f, 0.02f, stoneDark);
            for (int i = 0; i < 5; i++) NoShadow(Box(r, new Vector3(0f, 3.42f, -3.4f + i * 1.8f), new Vector3(9.2f, 0.24f, 0.22f), oakDark));

            // Wine wall
            for (int i = 0; i <= 4; i++) Box(r, new Vector3(-2.6f + i * 1.3f, 1.35f, 4.25f), new Vector3(0.08f, 2.7f, 0.55f), oak);
            for (int i = 0; i <= 5; i++) Box(r, new Vector3(0f, 0.1f + i * 0.51f, 4.25f), new Vector3(5.3f, 0.05f, 0.55f), oak);
            var bottle = Lathe("Bottle", 10, (0f, 0f), (0.045f, 0f), (0.045f, 0.20f), (0.017f, 0.26f), (0.017f, 0.33f), (0f, 0.33f));
            var green = new List<Matrix4x4>();
            var red = new List<Matrix4x4>();
            for (int bay = 0; bay < 4; bay++)
                for (int shelf = 0; shelf < 5; shelf++)
                    for (int b = 0; b < 7; b++)
                    {
                        if ((bay * 5 + shelf * 3 + b) % 9 == 0) continue; // a few empty slots
                        var pos = new Vector3(-2.41f + bay * 1.3f + b * 0.152f, 0.175f + shelf * 0.51f, 4.38f);
                        ((bay + shelf) % 2 == 0 ? green : red).Add(Matrix4x4.TRS(pos, Quaternion.Euler(-90f, 0f, 0f), Vector3.one));
                    }
            Part(r, Vector3.zero, Combined("CellarBottlesGreen", bottle, green), bottleGreen);
            Part(r, Vector3.zero, Combined("CellarBottlesRed", bottle, red), bottleRed);

            // Barrels
            Barrel(r, new Vector3(-3.5f, 0.42f, 2.1f), true, oak, iron);
            Barrel(r, new Vector3(-3.5f, 0.42f, 1.15f), true, oak, iron);
            Barrel(r, new Vector3(-3.5f, 1.14f, 1.62f), true, oak, iron);
            Barrel(r, new Vector3(3.3f, 0f, 2.7f), false, oak, iron);
            Barrel(r, new Vector3(2.5f, 0f, 3.2f), false, oak, iron);
            Barrel(r, new Vector3(3.6f, 0f, 1.7f), false, oak, iron);

            // Tasting table
            Box(r, new Vector3(0f, 0.86f, 1.2f), new Vector3(2.2f, 0.08f, 0.95f), oak);
            foreach (float x in new[] { -0.9f, 0.9f })
            {
                Box(r, new Vector3(x, 0.43f, 1.2f), new Vector3(0.10f, 0.82f, 0.75f), oakDark);
                Box(r, new Vector3(x, 0.06f, 1.2f), new Vector3(0.16f, 0.12f, 0.90f), oakDark);
            }
            Box(r, new Vector3(0f, 0.32f, 1.2f), new Vector3(1.8f, 0.08f, 0.08f), oakDark);
            Part(r, new Vector3(-0.92f, 0.90f, 1.42f), bottle, bottleGreen);
            Part(r, new Vector3(0.90f, 0.90f, 1.45f), bottle, bottleRed);
            Candelabra(r, new Vector3(0f, 0.90f, 1.45f), iron, Mat("Cream", 0.80f, 0.74f, 0.62f), bulb);

            // Hanging lanterns
            foreach (float x in new[] { -2.2f, 2.2f })
            {
                Cylinder(r, new Vector3(x, 3.05f, 1.1f), 0.012f, 0.55f, iron);
                Part(r, new Vector3(x, 2.5f, 1.1f), Lathe("Lantern", 8, (0.13f, 0f), (0.13f, 0.03f), (0.02f, 0.03f), (0.02f, 0.26f), (0.15f, 0.26f), (0.02f, 0.38f)), iron);
                Sphere(r, new Vector3(x, 2.62f, 1.1f), 0.13f, bulb);
            }
            Sign(r, "RESERVE CELLAR", new Vector3(0f, 2.95f, 3.95f), 0f, 1.8f, 0.24f, new Color(0.16f, 0.08f, 0.04f), new Color(0.95f, 0.78f, 0.45f));
            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(0.7f, 0.01f, -0.7f), -18f);

            // Clues
            var goblet = Clue(r, "Clue_CrystalGoblet", new Vector3(0.45f, 0.90f, 0.95f), 0f, "ev_fingerprint_beaker", new Vector3(0.26f, 0.32f, 0.26f));
            Goblet(goblet, Vector3.zero, glass, Mat("RedWine", 0.42f, 0.01f, 0.06f, 0f, 0.5f), 1.25f);
            ThermalClue(r, new Vector3(-0.5f, 0.90f, 0.95f));

            Spot(r, "Cellar_LanternKey", new Vector3(0f, 3.25f, 0.9f), new Vector3(90f, 0f, 0f), new Color(1f, 0.74f, 0.42f), 9f, 9f, 118f, true);
            Fill(r, "Cellar_FrontFill", new Vector3(0f, 2.4f, -1.8f), new Color(1f, 0.82f, 0.60f), 5f, 11f);
            Fill(r, "Cellar_RackGlow", new Vector3(0f, 2.2f, 2.9f), new Color(1f, 0.66f, 0.34f), 4f, 6f);
            return Finish(r);
        }

        private static GameObject BuildServicePantry(Transform root)
        {
            var wall = Mat("Pantry_Wall", 0.40f, 0.47f, 0.42f);
            var steel = Mat("Pantry_Steel", 0.55f, 0.58f, 0.60f, 0.6f, 0.55f);
            var steelDark = Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f);
            var white = Mat("OffWhite", 0.78f, 0.77f, 0.72f);
            var copper = Mat("CopperPan", 0.72f, 0.36f, 0.18f, 0.8f, 0.6f);
            var wood = Mat("Cellar_Oak", 0.40f, 0.23f, 0.11f, 0f, 0.3f);
            var tomato = Mat("Rose", 0.75f, 0.10f, 0.16f);
            var spice = Mat("Spice", 0.70f, 0.42f, 0.10f);
            var leaf = Mat("Leaf", 0.12f, 0.32f, 0.14f);

            Transform r = Room(root, "Loc_Gala_ServicePantry", new Color(0.52f, 0.54f, 0.50f), PBRSurfaceKind.LabTiles, wall, white);
            WallBand(r, 1.25f, 0.10f, 0.03f, Mat("Pantry_Stripe", 0.14f, 0.34f, 0.28f));

            // Walk-in cold store with the keycard terminal
            Box(r, new Vector3(1.9f, 1.35f, 3.6f), new Vector3(2.6f, 2.7f, 1.8f), steel);
            Box(r, new Vector3(2.15f, 1.2f, 2.68f), new Vector3(1.25f, 2.25f, 0.06f), white);
            Box(r, new Vector3(1.68f, 1.2f, 2.61f), new Vector3(0.06f, 0.5f, 0.08f), steelDark);
            Sign(r, "VIP RESERVE CELLAR", new Vector3(2.15f, 2.12f, 2.64f), 0f, 1.05f, 0.18f, new Color(0.08f, 0.20f, 0.16f), Color.white);

            // Shelves with jars and tins
            foreach (float y in new[] { 0.35f, 0.95f, 1.55f, 2.15f }) Box(r, new Vector3(-1.9f, y, 4.25f), new Vector3(3.4f, 0.05f, 0.6f), steel);
            foreach (float x in new[] { -3.55f, -1.9f, -0.25f }) Box(r, new Vector3(x, 1.15f, 4.25f), new Vector3(0.05f, 2.3f, 0.58f), steelDark);
            var jar = Lathe("Jar", 12, (0f, 0f), (0.09f, 0f), (0.09f, 0.22f), (0.07f, 0.25f), (0.07f, 0.30f), (0f, 0.30f));
            var jars = new[] { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
            for (int shelf = 0; shelf < 4; shelf++)
                for (int j = 0; j < 13; j++)
                    jars[(shelf * 2 + j / 2) % 4].Add(Matrix4x4.TRS(new Vector3(-3.38f + j * 0.245f, 0.375f + shelf * 0.6f, 4.2f), Quaternion.identity, new Vector3(1f, 0.8f + (j * 7 + shelf) % 4 * 0.14f, 1f)));
            var jarMats = new[] { white, tomato, spice, leaf };
            for (int i = 0; i < 4; i++) Part(r, Vector3.zero, Combined($"PantryJars{i}", jar, jars[i]), jarMats[i]);

            // Prep island, sink side and hanging pans
            Box(r, new Vector3(0f, 0.86f, 1.2f), new Vector3(2.3f, 0.07f, 0.95f), steel);
            Box(r, new Vector3(0f, 0.30f, 1.2f), new Vector3(2.1f, 0.04f, 0.85f), steel);
            foreach (float x in new[] { -1.05f, 1.05f })
                foreach (float z in new[] { 0.82f, 1.58f })
                    Box(r, new Vector3(x, 0.43f, z), new Vector3(0.06f, 0.84f, 0.06f), steelDark);
            Box(r, new Vector3(0.35f, 0.91f, 1.15f), new Vector3(0.55f, 0.03f, 0.35f), wood);
            Box(r, new Vector3(0.45f, 0.93f, 1.12f), new Vector3(0.24f, 0.008f, 0.04f), steelDark, new Vector3(0f, 24f, 0f));
            foreach (var p in new[] { new Vector3(0.18f, 0.97f, 1.2f), new Vector3(0.26f, 0.97f, 1.26f), new Vector3(0.85f, 0.94f, 1.3f) }) Sphere(r, p, 0.09f, tomato);
            var pot = Lathe("CookingPot", 18, (0f, 0f), (0.16f, 0f), (0.17f, 0.20f), (0.185f, 0.21f), (0.15f, 0.20f), (0.14f, 0.02f), (0f, 0.02f));
            Part(r, new Vector3(-0.65f, 0.32f, 1.2f), pot, copper);
            Part(r, new Vector3(-0.2f, 0.32f, 1.2f), pot, steel);
            Part(r, new Vector3(0.45f, 0.32f, 1.2f), pot, copper, 1.15f);
            Box(r, new Vector3(0f, 2.45f, 1.3f), new Vector3(2.2f, 0.04f, 0.04f), steelDark);
            foreach (float x in new[] { -1.05f, 1.05f }) Cylinder(r, new Vector3(x, 3.02f, 1.3f), 0.012f, 1.15f, steelDark);
            var pan = Lathe("Pan", 18, (0f, 0f), (0.13f, 0f), (0.17f, 0.05f), (0.16f, 0.05f), (0.12f, 0.012f), (0f, 0.012f));
            for (int i = 0; i < 5; i++)
            {
                float x = -0.8f + i * 0.4f;
                Box(r, new Vector3(x, 2.31f, 1.3f), new Vector3(0.03f, 0.26f, 0.012f), steelDark);
                Part(r, new Vector3(x, 2.04f, 1.32f), pan, i % 2 == 0 ? copper : steel, 0.95f, new Vector3(-90f, 0f, 0f));
            }

            // Crates and sacks
            Crate(r, new Vector3(3.6f, 0f, 1.0f), 12f, wood);
            Crate(r, new Vector3(3.65f, 0.5f, 1.0f), -6f, wood);
            Crate(r, new Vector3(3.5f, 0f, 0.1f), -10f, wood);
            var sack = Lathe("Sack", 14, (0f, 0f), (0.24f, 0.02f), (0.28f, 0.22f), (0.22f, 0.44f), (0.08f, 0.54f), (0.12f, 0.62f), (0f, 0.60f));
            Part(r, new Vector3(-3.7f, 0f, 2.6f), sack, Mat("Burlap", 0.58f, 0.46f, 0.28f));
            Part(r, new Vector3(-3.4f, 0f, 2.05f), sack, Mat("Burlap", 0.58f, 0.46f, 0.28f), 0.9f, new Vector3(0f, 40f, 0f));

            // Clues
            TerminalClue(r, new Vector3(1.05f, 1.42f, 2.66f), "KEYCARD #114\nJ. MOREAU\n20:38 RESERVE CELLAR", new Color(0.55f, 1f, 0.72f));

            Cylinder(r, new Vector3(-1.75f, 0.95f, 1.9f), 0.025f, 1.9f, wood);
            Part(r, new Vector3(-1.75f, 0f, 1.9f), Lathe("StandBase", 16, (0.24f, 0f), (0.22f, 0.04f), (0.03f, 0.09f)), wood);
            var apron = Clue(r, "Clue_SommelierApron", new Vector3(-1.75f, 0.80f, 1.80f), 0f, "ev_dock_boots", new Vector3(0.62f, 1.05f, 0.24f), new Vector3(0f, 0.52f, 0f));
            var linen = Mat("ApronCloth", 0.12f, 0.13f, 0.18f, 0f, 0.1f);
            Box(apron, new Vector3(0f, 0.32f, 0f), new Vector3(0.52f, 0.62f, 0.035f), linen);
            Box(apron, new Vector3(0f, 0.76f, 0f), new Vector3(0.30f, 0.30f, 0.035f), linen);
            foreach (int s in new[] { -1, 1 })
            {
                Box(apron, new Vector3(s * 0.08f, 0.98f, 0.01f), new Vector3(0.03f, 0.20f, 0.02f), linen, new Vector3(0f, 0f, s * 30f));
                Box(apron, new Vector3(s * 0.31f, 0.60f, 0.01f), new Vector3(0.14f, 0.03f, 0.02f), linen, new Vector3(0f, 0f, s * -35f));
            }
            Box(apron, new Vector3(0f, 0.38f, -0.025f), new Vector3(0.28f, 0.18f, 0.02f), Mat("ApronPocket", 0.24f, 0.26f, 0.34f, 0f, 0.1f));
            var dust = Mat("WhitePowder", 0.92f, 0.92f, 0.88f, 0f, 0.05f);
            for (int i = 0; i < 7; i++)
                Box(apron, new Vector3(-0.11f + i * 0.036f, 0.465f - (i % 3) * 0.022f, -0.037f), Vector3.one * (0.012f + (i % 2) * 0.007f), dust, new Vector3(i * 30f, i * 50f, 0f));

            Spot(r, "Pantry_CeilingKey", new Vector3(0f, 3.4f, 0.9f), new Vector3(90f, 0f, 0f), new Color(0.98f, 0.96f, 0.86f), 8f, 9f, 118f, true);
            Fill(r, "Pantry_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(1f, 0.95f, 0.84f), 5f, 11f);
            Fill(r, "Pantry_BackFill", new Vector3(-0.6f, 2.5f, 2.6f), new Color(0.86f, 1f, 0.92f), 3f, 6f);
            return Finish(r);
        }

        // ------------------------------------------------------------------ CASE 03

        private static GameObject BuildAirlock(Transform root)
        {
            var panel = Mat("Vault_Panel", 0.27f, 0.32f, 0.38f, 0.3f, 0.4f);
            var panelDark = Mat("Vault_PanelDark", 0.13f, 0.16f, 0.20f, 0.3f, 0.4f);
            var steel = Mat("Vault_Steel", 0.48f, 0.52f, 0.57f, 0.65f, 0.5f);
            var yellow = Mat("HazardYellow", 0.90f, 0.66f, 0.06f);
            var black = Mat("HazardBlack", 0.05f, 0.05f, 0.06f);
            var red = Glow("AlarmRed", 1f, 0.08f, 0.06f, 2.0f);
            var cyan = Glow("CyanStrip", 0.15f, 0.80f, 1f, 1.6f);
            var glass = Glass("BlastGlass", 0.45f, 0.80f, 0.90f, 0.16f);
            var scorch = Mat("Scorch", 0.04f, 0.035f, 0.03f, 0f, 0.05f);

            Transform r = Room(root, "Loc_BioVault_Airlock", new Color(0.32f, 0.37f, 0.42f), PBRSurfaceKind.BrushedSteel, panel, panelDark);
            PanelSeams(r, panelDark);
            WallBand(r, 0.12f, 0.24f, 0.08f, panelDark);
            WallBand(r, 2.75f, 0.05f, 0.05f, cyan);

            // Round vault door, blown off its seal and left ajar
            var ring = Lathe("VaultRing", 40, (1.12f, -0.18f), (1.42f, -0.18f), (1.42f, 0.18f), (1.12f, 0.18f), (1.12f, -0.18f));
            Part(r, new Vector3(0.9f, 1.5f, 4.35f), ring, steel, 1f, new Vector3(-90f, 0f, 0f));
            Cylinder(r, new Vector3(0.9f, 1.5f, 4.53f), 1.13f, 0.04f, black, new Vector3(90f, 0f, 0f));
            var door = Group(r, "VaultDoor", new Vector3(2.02f, 1.5f, 4.10f), 0f);
            door.localRotation = Quaternion.Euler(0f, -115f, 0f);
            Cylinder(door, new Vector3(-1.08f, 0f, 0f), 1.08f, 0.22f, steel, new Vector3(90f, 0f, 0f));
            Cylinder(door, new Vector3(-1.08f, 0f, -0.13f), 0.78f, 0.06f, panelDark, new Vector3(90f, 0f, 0f));
            Part(door, new Vector3(-1.08f, 0f, -0.24f), Lathe("DoorWheel", 24, (0.32f, -0.03f), (0.38f, -0.03f), (0.38f, 0.03f), (0.32f, 0.03f), (0.32f, -0.03f)), yellow, 1f, new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 3; i++) Box(door, new Vector3(-1.08f, 0f, -0.24f), new Vector3(0.68f, 0.045f, 0.04f), yellow, new Vector3(0f, 0f, i * 60f));
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5f;
                Cylinder(door, new Vector3(-1.08f + Mathf.Cos(a) * 0.94f, Mathf.Sin(a) * 0.94f, -0.13f), 0.05f, 0.06f, steel, new Vector3(90f, 0f, 0f));
            }
            for (int i = 0; i < 9; i++)
            {
                float a = (150f + i * 9f) * Mathf.Deg2Rad;
                Box(r, new Vector3(0.9f + Mathf.Cos(a) * 1.28f, 1.5f + Mathf.Sin(a) * 1.28f, 4.15f), new Vector3(0.16f + i % 3 * 0.05f, 0.16f, 0.02f), scorch, new Vector3(0f, 0f, i * 33f));
            }

            // Blast glass screen (first bullet hole) and bulkhead behind it (second)
            Box(r, new Vector3(-2.35f, 0.45f, 2.45f), new Vector3(2.1f, 0.9f, 0.14f), panelDark);
            foreach (float x in new[] { -3.36f, -1.34f }) Box(r, new Vector3(x, 1.35f, 2.45f), new Vector3(0.09f, 2.7f, 0.12f), steel);
            Box(r, new Vector3(-2.35f, 2.66f, 2.45f), new Vector3(2.1f, 0.09f, 0.12f), steel);
            Box(r, new Vector3(-2.75f, 1.76f, 2.45f), new Vector3(1.15f, 1.72f, 0.025f), glass);
            Box(r, new Vector3(-1.72f, 2.33f, 2.45f), new Vector3(0.70f, 0.55f, 0.025f), glass);
            for (int i = 0; i < 12; i++)
                Box(r, new Vector3(-1.75f + Mathf.Sin(i * 2.1f) * 0.45f, 0.02f, 2.0f + Mathf.Cos(i * 1.7f) * 0.35f), new Vector3(0.07f, 0.006f, 0.11f), glass, new Vector3(i * 9f, i * 53f, 0f));
            Box(r, new Vector3(-2.4f, 1.3f, 4.3f), new Vector3(1.9f, 2.6f, 0.62f), panel);
            Hazard(r, new Vector3(-2.4f, 0.12f, 3.97f), 1.9f, yellow, black);
            BulletHole(r, "Ballistics_ShatteredGlass", new Vector3(-2.0f, 1.45f, 2.45f), 0);
            BulletHole(r, "Ballistics_WallImpact", new Vector3(-2.3f, 1.32f, 3.95f), 1);

            // Control console
            Box(r, new Vector3(0f, 0.42f, 1.3f), new Vector3(2.1f, 0.84f, 0.65f), panelDark);
            Box(r, new Vector3(0f, 0.88f, 1.2f), new Vector3(2.25f, 0.07f, 0.90f), steel);
            Box(r, new Vector3(0f, 1.12f, 1.55f), new Vector3(1.5f, 0.42f, 0.06f), black, new Vector3(-12f, 0f, 0f));
            Sign(r, "AIRLOCK BREACHED\nCRYO-SENSOR B2: OFF", new Vector3(0f, 1.12f, 1.51f), 0f, 1.4f, 0.36f, new Color(0.20f, 0.02f, 0.02f), new Color(1f, 0.55f, 0.45f), -12f);
            Hazard(r, new Vector3(0f, 0.10f, 0.96f), 2.1f, yellow, black);

            // Pipes, warning lamps, crates
            foreach (float y in new[] { 3.15f, 3.35f }) Cylinder(r, new Vector3(-4.35f, y, 0f), 0.07f, 9f, steel, new Vector3(90f, 0f, 0f));
            foreach (float z in new[] { -1.5f, 1.2f, 3.4f }) Cylinder(r, new Vector3(4.42f, 1.6f, z), 0.08f, 3.2f, steel);
            foreach (float x in new[] { -0.8f, 2.6f }) Sphere(r, new Vector3(x, 3.0f, 4.45f), 0.20f, red);
            SteelCrate(r, new Vector3(3.55f, 0f, 2.3f), 8f, panelDark, yellow);
            SteelCrate(r, new Vector3(3.5f, 0.56f, 2.3f), -5f, panel, yellow);
            SteelCrate(r, new Vector3(-3.7f, 0f, 0.8f), 80f, panelDark, yellow);
            Sign(r, "BIO-VAULT  LEVEL 4", new Vector3(0.9f, 3.22f, 4.42f), 0f, 1.9f, 0.24f, new Color(0.85f, 0.62f, 0.05f), new Color(0.05f, 0.05f, 0.05f));
            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(1.4f, 0.01f, -0.6f), 40f);
            Model(r, "Tools_Clues/Tool_BallisticsTripod.glb", new Vector3(-2.9f, 0f, 1.2f), 22f);

            // Clues
            var slip = Clue(r, "Clue_OverrideSlip", new Vector3(-0.70f, 0.915f, 0.98f), 10f, "ev_ransom_note", new Vector3(0.34f, 0.14f, 0.34f));
            Box(slip, new Vector3(0f, 0.006f, 0f), new Vector3(0.24f, 0.010f, 0.30f), Mat("Clipboard", 0.30f, 0.18f, 0.10f));
            Box(slip, new Vector3(0f, 0.013f, -0.01f), new Vector3(0.21f, 0.004f, 0.26f), Mat("OffWhite", 0.78f, 0.77f, 0.72f));
            Box(slip, new Vector3(0f, 0.018f, 0.135f), new Vector3(0.10f, 0.014f, 0.03f), steel);
            for (int i = 0; i < 5; i++) Box(slip, new Vector3(-0.01f, 0.0155f, 0.075f - i * 0.04f), new Vector3(0.16f - i % 2 * 0.04f, 0.002f, 0.010f), black);

            var dust = Clue(r, "Clue_BreachDust", new Vector3(1.95f, 0f, 2.6f), 0f, "ev_copper_powder", new Vector3(0.75f, 0.35f, 0.65f));
            var chalk = Mat("ChalkDust", 0.88f, 0.86f, 0.80f, 0f, 0.05f);
            var heap = Lathe("PowderHeap", 14, (0.055f, 0f), (0.03f, 0.012f), (0f, 0.022f));
            Part(dust, Vector3.zero, heap, chalk, 4.6f);
            Part(dust, new Vector3(0.22f, 0f, 0.12f), heap, chalk, 2.8f);
            for (int i = 0; i < 7; i++)
                Box(dust, new Vector3(Mathf.Sin(i * 2.2f) * 0.26f, 0.03f, Mathf.Cos(i * 2.2f) * 0.20f), Vector3.one * (0.045f + i % 3 * 0.02f), i % 2 == 0 ? scorch : steel, new Vector3(i * 31f, i * 47f, i * 13f));

            var lever = Clue(r, "Clue_BreachLever", new Vector3(0.66f, 0.915f, 1.05f), 0f, "ev_dna_swab", new Vector3(0.34f, 0.46f, 0.34f));
            Box(lever, new Vector3(0f, 0.03f, 0f), new Vector3(0.24f, 0.06f, 0.24f), yellow);
            Box(lever, new Vector3(0f, 0.065f, 0f), new Vector3(0.05f, 0.012f, 0.20f), black);
            Cylinder(lever, new Vector3(0f, 0.20f, -0.045f), 0.018f, 0.30f, steel, new Vector3(-18f, 0f, 0f));
            Sphere(lever, new Vector3(0f, 0.345f, -0.092f), 0.085f, Mat("LeverRed", 0.75f, 0.05f, 0.04f, 0f, 0.6f));

            LuminolTrail(r, new Vector3(-1.85f, 0.015f, 1.35f), 25f);

            Spot(r, "Airlock_Key", new Vector3(0f, 3.4f, 0.9f), new Vector3(90f, 0f, 0f), new Color(0.80f, 0.92f, 1f), 9f, 9f, 118f, true);
            Fill(r, "Airlock_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(0.75f, 0.90f, 1f), 6f, 11f);
            Fill(r, "Airlock_AlarmGlow", new Vector3(0.9f, 2.7f, 3.1f), new Color(1f, 0.28f, 0.20f), 4f, 6f);
            return Finish(r);
        }

        private static GameObject BuildCryoChamber(Transform root)
        {
            var ice = Mat("Cryo_Wall", 0.56f, 0.68f, 0.76f, 0.1f, 0.6f);
            var iceDark = Mat("Cryo_Trim", 0.20f, 0.32f, 0.42f, 0.3f, 0.5f);
            var steel = Mat("Vault_Steel", 0.48f, 0.52f, 0.57f, 0.65f, 0.5f);
            var frost = Mat("Frost", 0.86f, 0.94f, 0.98f, 0f, 0.3f);
            var cyan = Glow("CyanStrip", 0.15f, 0.80f, 1f, 1.6f);
            var glass = Glass("CryoGlass", 0.45f, 0.85f, 1f, 0.32f);
            var yellow = Mat("HazardYellow", 0.90f, 0.66f, 0.06f);
            var black = Mat("HazardBlack", 0.05f, 0.05f, 0.06f);

            Transform r = Room(root, "Loc_BioVault_CryoCore", new Color(0.50f, 0.62f, 0.70f), PBRSurfaceKind.LabTiles, ice, iceDark);
            PanelSeams(r, iceDark);
            WallBand(r, 0.12f, 0.24f, 0.08f, iceDark);
            WallBand(r, 2.95f, 0.06f, 0.06f, cyan);

            // Row of cryo tanks
            var tankBase = Lathe("CryoTankBase", 24, (0.52f, 0f), (0.52f, 0.30f), (0.44f, 0.42f), (0f, 0.42f));
            var tankGlass = Lathe("CryoTankGlass", 24, (0.42f, 0.42f), (0.42f, 2.05f));
            var tankTop = Lathe("CryoTankTop", 24, (0f, 2.05f), (0.45f, 2.05f), (0.50f, 2.15f), (0.42f, 2.40f), (0.12f, 2.52f), (0.12f, 3.5f));
            var glowRing = Lathe("CryoTankRing", 24, (0.525f, 0.14f), (0.54f, 0.16f), (0.54f, 0.20f), (0.525f, 0.22f));
            var core = Lathe("CryoTankCore", 12, (0f, 0.42f), (0.10f, 0.42f), (0.10f, 2.05f), (0f, 2.05f));
            var rack = Lathe("CryoTankRack", 16, (0f, 0f), (0.30f, 0f), (0.30f, 0.05f), (0f, 0.05f));
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-2.7f + i * 1.8f, 0f, 3.75f);
                Part(r, p, tankBase, steel);
                Part(r, p, tankTop, steel);
                Part(r, p, glowRing, cyan);
                Part(r, p, core, cyan);
                for (int k = 0; k < 3; k++) Part(r, p + Vector3.up * (0.75f + k * 0.45f), rack, frost);
                Part(r, p, tankGlass, glass);
                Sign(r, $"CRYO C-0{6 + i}", p + new Vector3(0f, 0.32f, -0.56f), 0f, 0.44f, 0.12f, new Color(0.05f, 0.12f, 0.18f), new Color(0.7f, 0.95f, 1f));
            }

            // Examination bench
            Box(r, new Vector3(0f, 0.88f, 1.2f), new Vector3(2.3f, 0.07f, 0.95f), steel);
            foreach (float x in new[] { -0.85f, 0.85f }) Box(r, new Vector3(x, 0.43f, 1.2f), new Vector3(0.35f, 0.84f, 0.75f), iceDark);
            Box(r, new Vector3(0f, 0.08f, 1.2f), new Vector3(1.4f, 0.06f, 0.7f), iceDark);
            Model(r, "Tools_Clues/Clue_CryoVialRack.glb", new Vector3(0f, 0.915f, 1.4f), 5f);

            // Coolant pipes, frost patches, gas bottles
            foreach (float x in new[] { -1.8f, 0f, 1.8f }) NoShadow(Cylinder(r, new Vector3(x, 3.3f, 0.2f), 0.06f, 7.2f, steel, new Vector3(90f, 0f, 0f)));
            var patch = Lathe("FrostPatch", 14, (0.60f, 0f), (0.45f, 0.012f), (0f, 0.018f));
            Part(r, new Vector3(-1.9f, 0f, 2.7f), patch, frost, 1f);
            Part(r, new Vector3(1.6f, 0f, 2.9f), patch, frost, 1.2f);
            Part(r, new Vector3(2.9f, 0f, 0.4f), patch, frost, 0.8f);
            Part(r, new Vector3(-3.0f, 0f, -0.2f), patch, frost, 0.9f);
            var gas = Lathe("GasBottle", 16, (0f, 0f), (0.15f, 0f), (0.15f, 1.15f), (0.06f, 1.32f), (0.05f, 1.45f), (0f, 1.45f));
            for (int i = 0; i < 3; i++) Part(r, new Vector3(4.1f, 0f, 1.0f + i * 0.4f), gas, i == 1 ? yellow : iceDark);
            Box(r, new Vector3(-4.35f, 1.35f, 1.4f), new Vector3(0.35f, 1.1f, 1.5f), iceDark);
            Sign(r, "CRYO-CORE\n-196 C", new Vector3(-4.16f, 1.45f, 1.4f), -90f, 1.2f, 0.6f, new Color(0.02f, 0.10f, 0.16f), new Color(0.45f, 0.92f, 1f));
            Hazard(r, new Vector3(0f, 0.012f, 3.0f), 6.6f, yellow, black, true);
            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(-0.8f, 0.01f, -0.7f), 15f);

            // Clues
            var canister = Clue(r, "Clue_CryoCanister", new Vector3(0.52f, 0.915f, 0.98f), 24f, "ev_fingerprint_beaker", new Vector3(0.42f, 0.30f, 0.30f), new Vector3(0f, 0.10f, 0f));
            var body = Group(canister, "Body", new Vector3(-0.17f, 0.098f, 0f), 0f);
            body.localRotation = Quaternion.Euler(0f, 0f, -90f);
            Part(body, Vector3.zero, Lathe("CanisterBody", 20, (0f, 0f), (0.085f, 0f), (0.095f, 0.02f), (0.095f, 0.24f), (0.085f, 0.26f), (0f, 0.26f)), Mat("Titanium", 0.70f, 0.72f, 0.76f, 0.6f, 0.65f));
            Part(body, new Vector3(0f, 0.26f, 0f), Lathe("CanisterCap", 20, (0.075f, 0f), (0.075f, 0.05f), (0.03f, 0.07f), (0f, 0.07f)), yellow);
            Part(body, new Vector3(0f, 0.11f, 0f), Lathe("CanisterBand", 20, (0.097f, 0f), (0.099f, 0.01f), (0.097f, 0.03f)), cyan);
            Box(body, new Vector3(-0.098f, 0.19f, 0f), new Vector3(0.02f, 0.08f, 0.05f), black);
            ThermalClue(r, new Vector3(-0.55f, 0.915f, 0.95f));

            Spot(r, "Cryo_Key", new Vector3(0f, 3.4f, 0.9f), new Vector3(90f, 0f, 0f), new Color(0.80f, 0.95f, 1f), 7f, 9f, 118f, true);
            Fill(r, "Cryo_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(0.74f, 0.92f, 1f), 4.5f, 11f);
            Fill(r, "Cryo_TankGlow", new Vector3(0f, 1.8f, 2.8f), new Color(0.20f, 0.78f, 1f), 4f, 6f);
            return Finish(r);
        }

        private static GameObject BuildSecurityBay(Transform root)
        {
            var concrete = Mat("Bay_Concrete", 0.36f, 0.37f, 0.36f);
            var concreteDark = Mat("Bay_ConcreteDark", 0.20f, 0.21f, 0.21f);
            var olive = Mat("Bay_Locker", 0.22f, 0.30f, 0.24f, 0.2f, 0.35f);
            var oliveDark = Mat("Bay_LockerDark", 0.09f, 0.13f, 0.10f, 0.2f, 0.3f);
            var steel = Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f);
            var yellow = Mat("HazardYellow", 0.90f, 0.66f, 0.06f);
            var black = Mat("HazardBlack", 0.05f, 0.05f, 0.06f);
            var screen = Glow("ScreenBlue", 0.10f, 0.34f, 0.52f, 1.1f);
            var screenAlt = Glow("ScreenGreen", 0.08f, 0.40f, 0.26f, 1.0f);
            var lamp = Glow("WarmBulb", 1f, 0.80f, 0.45f, 2.2f);

            Transform r = Room(root, "Loc_BioVault_SecurityBay", new Color(0.36f, 0.36f, 0.35f), PBRSurfaceKind.LabTiles, concrete, concreteDark);
            Hazard(r, new Vector3(0f, 0.012f, 2.6f), 8.6f, yellow, black, true);
            WallBand(r, 1.0f, 0.12f, 0.03f, yellow);

            // Locker row; #2 (Viktor Krol) stands open
            for (int i = 0; i < 5; i++)
            {
                float x = -3.7f + i * 0.72f;
                Box(r, new Vector3(x, 1.05f, 4.25f), new Vector3(0.70f, 2.1f, 0.62f), i == 1 ? oliveDark : olive);
                if (i == 1)
                {
                    Box(r, new Vector3(x - 0.33f, 1.05f, 3.62f), new Vector3(0.04f, 2.0f, 0.62f), olive);
                    Box(r, new Vector3(x, 1.65f, 3.935f), new Vector3(0.60f, 0.04f, 0.02f), steel);
                    Box(r, new Vector3(x + 0.05f, 1.20f, 3.90f), new Vector3(0.36f, 0.75f, 0.08f), Mat("Jacket", 0.10f, 0.12f, 0.16f));
                }
                else
                {
                    Box(r, new Vector3(x, 1.05f, 3.925f), new Vector3(0.64f, 2.02f, 0.03f), olive);
                    for (int s = 0; s < 3; s++) Box(r, new Vector3(x, 1.80f - s * 0.06f, 3.905f), new Vector3(0.34f, 0.02f, 0.02f), oliveDark);
                    Box(r, new Vector3(x + 0.24f, 1.05f, 3.90f), new Vector3(0.03f, 0.14f, 0.03f), steel);
                }
                Sign(r, $"#{i + 1}", new Vector3(x, 2.22f, 3.93f), 0f, 0.30f, 0.16f, new Color(0.08f, 0.10f, 0.09f), Color.white);
            }

            // Camera monitor wall
            for (int row = 0; row < 2; row++)
                for (int c = 0; c < 3; c++)
                {
                    var p = new Vector3(1.1f + c * 1.02f, 1.65f + row * 0.72f, 4.42f);
                    Box(r, p, new Vector3(0.98f, 0.66f, 0.12f), black);
                    Box(r, p + new Vector3(0f, 0f, -0.065f), new Vector3(0.88f, 0.56f, 0.01f), (row + c) % 2 == 0 ? screen : screenAlt);
                    for (int l = 0; l < 3; l++)
                        Box(r, p + new Vector3(-0.2f + l * 0.2f, -0.12f + (l + c + row) % 3 * 0.06f, -0.073f), new Vector3(0.12f, 0.16f + (l + row) % 2 * 0.10f, 0.004f), steel);
                }
            Sign(r, "PERIMETER CAMERAS", new Vector3(2.12f, 2.90f, 4.40f), 0f, 1.6f, 0.20f, new Color(0.05f, 0.06f, 0.07f), new Color(0.7f, 0.95f, 1f));

            // Guard desk
            Box(r, new Vector3(0f, 0.86f, 1.2f), new Vector3(2.3f, 0.07f, 0.95f), steel);
            Box(r, new Vector3(0f, 0.43f, 1.55f), new Vector3(2.2f, 0.82f, 0.05f), concreteDark);
            foreach (float x in new[] { -0.95f, 0.95f }) Box(r, new Vector3(x, 0.43f, 1.2f), new Vector3(0.35f, 0.82f, 0.80f), olive);
            Box(r, new Vector3(0.72f, 0.90f, 1.0f), new Vector3(0.46f, 0.02f, 0.18f), black);
            var mug = Lathe("Mug", 14, (0f, 0f), (0.04f, 0f), (0.042f, 0.10f), (0.036f, 0.10f), (0.034f, 0.02f), (0f, 0.02f));
            Part(r, new Vector3(0.40f, 0.895f, 1.35f), mug, yellow);
            Cylinder(r, new Vector3(0.95f, 1.06f, 1.42f), 0.012f, 0.32f, black);
            Part(r, new Vector3(0.95f, 1.20f, 1.42f), Lathe("LampShade", 16, (0.13f, 0f), (0.05f, 0.11f), (0f, 0.12f)), yellow);
            Sphere(r, new Vector3(0.95f, 1.21f, 1.42f), 0.07f, lamp);

            // Breaching tool rack, with slot #04 empty
            Box(r, new Vector3(4.42f, 1.55f, 1.6f), new Vector3(0.10f, 1.5f, 2.4f), concreteDark);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.75f + i * 0.56f;
                Box(r, new Vector3(4.33f, 1.10f, z), new Vector3(0.10f, 0.05f, 0.26f), yellow);
                Sign(r, $"#0{4 - i}", new Vector3(4.36f, 0.95f, z), 90f, 0.24f, 0.12f, new Color(0.05f, 0.05f, 0.05f), Color.white);
                if (i == 0) continue;
                Cylinder(r, new Vector3(4.28f, 1.55f, z), 0.06f, 0.85f, steel);
                Cylinder(r, new Vector3(4.28f, 1.95f, z), 0.085f, 0.10f, yellow);
            }

            // Road barrier, cones, crates
            Box(r, new Vector3(-3.6f, 0.85f, 1.3f), new Vector3(0.10f, 0.22f, 1.9f), yellow);
            foreach (float z in new[] { 0.55f, 2.05f }) Box(r, new Vector3(-3.6f, 0.45f, z), new Vector3(0.34f, 0.90f, 0.08f), steel);
            var cone = Lathe("TrafficCone", 16, (0.20f, 0f), (0.20f, 0.03f), (0.14f, 0.03f), (0.03f, 0.52f), (0f, 0.52f));
            var orange = Mat("ConeOrange", 0.90f, 0.30f, 0.05f);
            Part(r, new Vector3(-2.9f, 0f, 0.3f), cone, orange);
            Part(r, new Vector3(3.4f, 0f, 3.1f), cone, orange);
            SteelCrate(r, new Vector3(3.5f, 0f, -0.4f), 10f, olive, yellow);
            Sign(r, "PERIMETER SECURITY", new Vector3(-2.26f, 2.85f, 4.50f), 0f, 2.2f, 0.28f, new Color(0.85f, 0.62f, 0.05f), new Color(0.05f, 0.05f, 0.05f));

            // Clues
            var terminal = TerminalClue(r, new Vector3(-0.40f, 1.17f, 1.10f), "ARMORY LOG  20:10\nBREACHER #04\nOUT: V. KROL", new Color(1f, 0.80f, 0.40f), 1.35f);
            Box(terminal, new Vector3(0f, -0.185f, 0.02f), new Vector3(0.16f, 0.03f, 0.12f), black);

            var boots = Clue(r, "Clue_TacticalBoots", new Vector3(-1.75f, 0f, 2.05f), 20f, "ev_dock_boots", new Vector3(0.55f, 0.50f, 0.50f));
            foreach (int s in new[] { -1, 1 }) Boot(boots, new Vector3(s * 0.12f, 0f, s * 0.03f), s * -6f);

            Spot(r, "Bay_Key", new Vector3(0f, 3.4f, 0.9f), new Vector3(90f, 0f, 0f), new Color(1f, 0.88f, 0.66f), 9f, 9f, 118f, true);
            Fill(r, "Bay_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(1f, 0.92f, 0.78f), 5.5f, 11f);
            Fill(r, "Bay_MonitorGlow", new Vector3(1.6f, 1.9f, 3.0f), new Color(0.36f, 0.78f, 1f), 3.5f, 6f);
            return Finish(r);
        }

        // ------------------------------------------------------------------ Shared props

        private static void Goblet(Transform p, Vector3 pos, Material glass, Material wine, float scale = 1f)
        {
            Part(p, pos, Lathe("GobletWine", 16, (0f, 0.118f), (0.030f, 0.125f), (0.040f, 0.155f), (0f, 0.155f)), wine, scale);
            Part(p, pos, Lathe("Goblet", 16, (0.045f, 0f), (0.040f, 0.006f), (0.007f, 0.014f), (0.007f, 0.10f), (0.034f, 0.12f), (0.046f, 0.155f), (0.042f, 0.21f)), glass, scale);
        }

        private static void Candelabra(Transform p, Vector3 pos, Material metal, Material wax, Material flame)
        {
            Part(p, pos, Lathe("CandleStand", 14, (0.09f, 0f), (0.08f, 0.02f), (0.018f, 0.05f), (0.014f, 0.30f), (0.03f, 0.32f), (0f, 0.32f)), metal);
            Box(p, pos + new Vector3(0f, 0.26f, 0f), new Vector3(0.32f, 0.016f, 0.016f), metal);
            for (int i = -1; i <= 1; i++)
            {
                float y = i == 0 ? 0.32f : 0.265f;
                Cylinder(p, pos + new Vector3(i * 0.15f, y + 0.07f, 0f), 0.014f, 0.14f, wax);
                Sphere(p, pos + new Vector3(i * 0.15f, y + 0.165f, 0f), 0.030f, flame);
            }
        }

        private static Transform Chair(Transform p, Vector3 pos, float yaw, Material frame, Material seat)
        {
            var c = Group(p, "Chair", pos, yaw);
            Box(c, new Vector3(0f, 0.46f, 0f), new Vector3(0.42f, 0.06f, 0.42f), seat);
            foreach (int x in new[] { -1, 1 })
            {
                Box(c, new Vector3(x * 0.19f, 0.22f, 0.19f), new Vector3(0.035f, 0.44f, 0.035f), frame);
                Box(c, new Vector3(x * 0.19f, 0.50f, -0.19f), new Vector3(0.035f, 1.0f, 0.035f), frame);
            }
            foreach (float y in new[] { 0.66f, 0.82f, 0.97f }) Box(c, new Vector3(0f, y, -0.19f), new Vector3(0.40f, 0.035f, 0.025f), frame);
            return c;
        }

        private static void Barrel(Transform p, Vector3 pos, bool lying, Material wood, Material hoop)
        {
            var b = Group(p, "Barrel", pos, 0f);
            if (lying)
            {
                b.localRotation = Quaternion.Euler(0f, 0f, 90f);
                b.localPosition += new Vector3(0.5f, 0f, 0f);
            }
            Part(b, Vector3.zero, Lathe("Barrel", 20, (0f, 0.03f), (0.31f, 0.03f), (0.31f, 0f), (0.39f, 0.25f), (0.42f, 0.50f), (0.39f, 0.75f), (0.31f, 1.0f), (0.29f, 0.97f), (0f, 0.97f)), wood);
            var ring = Lathe("BarrelHoop", 20, (0.385f, 0f), (0.405f, 0.01f), (0.405f, 0.05f), (0.385f, 0.06f));
            Part(b, new Vector3(0f, 0.19f, 0f), ring, hoop);
            Part(b, new Vector3(0f, 0.75f, 0f), ring, hoop);
        }

        private static void Crate(Transform p, Vector3 pos, float yaw, Material wood)
        {
            var c = Group(p, "WoodCrate", pos, yaw);
            var dark = Mat("Cellar_OakDark", 0.22f, 0.12f, 0.06f, 0f, 0.3f);
            Box(c, new Vector3(0f, 0.24f, 0f), new Vector3(0.70f, 0.46f, 0.55f), dark);
            for (int i = 0; i < 3; i++) Box(c, new Vector3(0f, 0.09f + i * 0.15f, 0f), new Vector3(0.74f, 0.11f, 0.59f), wood);
        }

        private static void SteelCrate(Transform p, Vector3 pos, float yaw, Material body, Material edge)
        {
            var c = Group(p, "SteelCrate", pos, yaw);
            Box(c, new Vector3(0f, 0.28f, 0f), new Vector3(0.90f, 0.54f, 0.65f), body);
            Box(c, new Vector3(0f, 0.38f, 0f), new Vector3(0.92f, 0.04f, 0.67f), edge);
        }

        private static void Boot(Transform p, Vector3 pos, float yaw, Material dust = null)
        {
            var leather = Mat("BootLeather", 0.09f, 0.08f, 0.08f, 0f, 0.35f);
            var sole = Mat("BootSole", 0.05f, 0.05f, 0.05f);
            if (dust == null) dust = Mat("ChalkDust", 0.88f, 0.86f, 0.80f, 0f, 0.05f);
            var b = Group(p, "Boot", pos, yaw);
            Box(b, new Vector3(0f, 0.012f, -0.03f), new Vector3(0.108f, 0.024f, 0.30f), dust);
            Box(b, new Vector3(0f, 0.036f, -0.03f), new Vector3(0.112f, 0.028f, 0.31f), sole);
            var toe = Sphere(b, new Vector3(0f, 0.075f, -0.095f), 1f, leather);
            toe.localScale = new Vector3(0.108f, 0.115f, 0.185f);
            Box(b, new Vector3(0f, 0.09f, 0.03f), new Vector3(0.100f, 0.10f, 0.17f), leather);
            Part(b, new Vector3(0f, 0.12f, 0.055f), Lathe("BootShaft", 14, (0.056f, 0f), (0.060f, 0.12f), (0.066f, 0.20f), (0.072f, 0.21f), (0.066f, 0.235f), (0.052f, 0.235f), (0.050f, 0.10f), (0f, 0.10f)), leather);
            for (int i = 0; i < 4; i++) Box(b, new Vector3(0f, 0.15f + i * 0.04f, -0.008f), new Vector3(0.065f, 0.010f, 0.012f), dust);
        }

        /// <summary>Thermometer, scale ruler and blood drop: the clue for the Forensic Math station.</summary>
        private static void ThermalClue(Transform r, Vector3 pos)
        {
            var c = Clue(r, "Clue_ThermalLog", pos, 12f, "ev_spatter_cooling", new Vector3(0.50f, 0.26f, 0.42f));
            Model(c, "Lab_Stations/ForensicThermometer.glb", Vector3.zero, 0f, 1.6f);
            Model(c, "Lab_Stations/L_PhotoScaleRuler.glb", new Vector3(0.12f, 0f, -0.06f), 0f, 1.2f);
        }

        private static Transform TerminalClue(Transform r, Vector3 pos, string text, Color ink, float scale = 1f)
        {
            var c = Clue(r, "Clue_LogTerminal", pos, 0f, "ev_dock_logbook", new Vector3(0.40f, 0.36f, 0.20f), Vector3.zero);
            c.localScale = Vector3.one * scale;
            Box(c, Vector3.zero, new Vector3(0.34f, 0.28f, 0.05f), Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f));
            Sign(c, text, new Vector3(0f, 0.02f, -0.028f), 0f, 0.31f, 0.20f, new Color(0.02f, 0.05f, 0.06f), ink);
            Box(c, new Vector3(0f, -0.112f, -0.028f), new Vector3(0.24f, 0.018f, 0.010f), Glow("ScreenGreen", 0.08f, 0.40f, 0.26f, 1.0f));
            return c;
        }

        private static void BulletHole(Transform r, string name, Vector3 pos, int index)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(r, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(0.22f, 0.22f, 0.07f);
            go.GetComponent<Renderer>().sharedMaterial = Mat("BallisticsMarker", 0.95f, 0.25f, 0.20f);
            var ev = go.AddComponent<EvidenceInteractable>();
            ev.isBallisticsImpactPoint = true;
            ev.ballisticsPointIndex = index;
        }

        private static void LuminolTrail(Transform r, Vector3 pos, float yaw)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Ev_LuminolBloodTrail";
            quad.transform.SetParent(r, false);
            quad.transform.localPosition = pos;
            quad.transform.localRotation = Quaternion.Euler(90f, yaw, 0f);
            quad.transform.localScale = new Vector3(1.6f, 2.2f, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/ForensicLab/Materials/LuminolTrailMat.mat");
            var ev = quad.AddComponent<EvidenceInteractable>();
            ev.evidenceId = "ev_luminol_blood";
            ev.requiresLuminolReveal = true;
        }

        private static void Hazard(Transform r, Vector3 center, float width, Material yellow, Material black, bool onFloor = false)
        {
            int n = Mathf.Max(4, Mathf.RoundToInt(width / 0.3f));
            float step = width / n;
            var size = onFloor ? new Vector3(step, 0.012f, 0.16f) : new Vector3(step, 0.16f, 0.03f);
            var cells = new[] { new List<Matrix4x4>(), new List<Matrix4x4>() };
            for (int i = 0; i < n; i++)
                cells[i % 2].Add(Matrix4x4.TRS(new Vector3(-width / 2f + (i + 0.5f) * step, 0f, 0f), Quaternion.identity, size));
            string key = $"Hazard_{(onFloor ? "Floor" : "Wall")}_{Mathf.RoundToInt(width * 100f)}";
            Part(r, center, Combined(key + "_A", CubeMesh, cells[0]), yellow);
            Part(r, center, Combined(key + "_B", CubeMesh, cells[1]), black);
        }

        // ------------------------------------------------------------------ Room shell and lights

        private static Transform Room(Transform root, string name, Color floorColor, PBRSurfaceKind floorKind, Material wall, Material ceiling)
        {
            var r = Group(root, name, Vector3.zero, 0f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); // keeps its collider: Luminol is sprayed at the floor
            floor.name = "RoomFloor";
            floor.transform.SetParent(r, false);
            floor.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            floor.transform.localScale = new Vector3(Half * 2f, 0.1f, Half * 2f);
            floor.GetComponent<Renderer>().sharedMaterial =
                ProceduralPBRTextures.CreateUpgradedBlockMaterial($"Floor_{name}", floorColor, floorKind, new Vector2(6f, 6f));

            // The shell never casts shadows, otherwise it would shut out the scene's directional light
            NoShadow(Box(r, new Vector3(0f, Height + 0.05f, 0f), new Vector3(Half * 2f, 0.1f, Half * 2f), ceiling));
            NoShadow(Box(r, new Vector3(0f, Height / 2f, Half + 0.05f), new Vector3(Half * 2f, Height, 0.1f), wall));
            NoShadow(Box(r, new Vector3(0f, Height / 2f, -Half - 0.05f), new Vector3(Half * 2f, Height, 0.1f), wall));
            NoShadow(Box(r, new Vector3(Half + 0.05f, Height / 2f, 0f), new Vector3(0.1f, Height, Half * 2f), wall));
            NoShadow(Box(r, new Vector3(-Half - 0.05f, Height / 2f, 0f), new Vector3(0.1f, Height, Half * 2f), wall));
            return r;
        }

        private static void WallBand(Transform r, float y, float height, float depth, Material mat)
        {
            float d = Half - depth / 2f;
            NoShadow(Box(r, new Vector3(0f, y, d), new Vector3(Half * 2f, height, depth), mat));
            NoShadow(Box(r, new Vector3(0f, y, -d), new Vector3(Half * 2f, height, depth), mat));
            NoShadow(Box(r, new Vector3(d, y, 0f), new Vector3(depth, height, Half * 2f), mat));
            NoShadow(Box(r, new Vector3(-d, y, 0f), new Vector3(depth, height, Half * 2f), mat));
        }

        private static void PanelSeams(Transform r, Material mat)
        {
            var seams = new List<Matrix4x4>();
            for (int i = -2; i <= 2; i++)
            {
                float p = i * 1.6f;
                foreach (float s in new[] { -1f, 1f })
                {
                    seams.Add(Matrix4x4.TRS(new Vector3(p, Height / 2f, s * (Half - 0.01f)), Quaternion.identity, new Vector3(0.04f, Height, 0.03f)));
                    seams.Add(Matrix4x4.TRS(new Vector3(s * (Half - 0.01f), Height / 2f, p), Quaternion.identity, new Vector3(0.03f, Height, 0.04f)));
                }
            }
            NoShadow(Part(r, Vector3.zero, Combined("PanelSeams", CubeMesh, seams), mat));
        }

        private static GameObject Finish(Transform room)
        {
            room.gameObject.SetActive(false);
            return room.gameObject;
        }

        // The mobile renderer allows 4 extra lights per object: 3 per room plus the player's torch.
        private static void Spot(Transform r, string name, Vector3 pos, Vector3 euler, Color color, float intensity, float range, float angle, bool shadows)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(r, false);
            l.transform.localPosition = pos;
            l.transform.localRotation = Quaternion.Euler(euler);
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.7f;
            l.shadowBias = 0.02f;
            l.shadowNormalBias = 0.4f;
        }

        private static void Fill(Transform r, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(r, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ Building blocks

        private static Transform Group(Transform parent, string name, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        /// <summary>An empty clue the player can tap; add its visible parts as children.</summary>
        private static Transform Clue(Transform r, string name, Vector3 pos, float yaw, string evidenceId, Vector3 touchSize, Vector3? touchCenter = null)
        {
            var t = Group(r, name, pos, yaw);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.size = touchSize;
            col.center = touchCenter ?? new Vector3(0f, touchSize.y / 2f, 0f);
            t.gameObject.AddComponent<EvidenceInteractable>().evidenceId = evidenceId;
            return t;
        }

        private static Transform Primitive(Transform p, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>()); // props must not block taps on clues
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static Transform Box(Transform p, Vector3 pos, Vector3 size, Material mat, Vector3 euler = default) =>
            Primitive(p, PrimitiveType.Cube, pos, size, mat, euler);

        private static Transform Cylinder(Transform p, Vector3 center, float radius, float height, Material mat, Vector3 euler = default) =>
            Primitive(p, PrimitiveType.Cylinder, center, new Vector3(radius * 2f, height / 2f, radius * 2f), mat, euler);

        private static Transform Sphere(Transform p, Vector3 center, float diameter, Material mat) =>
            Primitive(p, PrimitiveType.Sphere, center, Vector3.one * diameter, mat, Vector3.zero);

        private static Transform Part(Transform p, Vector3 pos, Mesh mesh, Material mat, float scale = 1f, Vector3 euler = default)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static void Model(Transform p, string relPath, Vector3 pos, float yaw, float scale = 1f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/ForensicLab/Models/{relPath}");
            if (prefab == null)
            {
                Debug.LogWarning($"[CaseLocationBuilder] Missing model {relPath}");
                return;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, p);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            ProceduralPBRTextures.ApplyPBRToInstance(go, relPath);
        }

        private static void NoShadow(Transform t) =>
            t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        /// <summary>A flat text panel, readable from its -Z side.</summary>
        private static void Sign(Transform p, string text, Vector3 pos, float yaw, float width, float height, Color back, Color ink, float pitch = 0f)
        {
            const float unitsPerPixel = 0.002f;
            float scale = Mathf.Min(unitsPerPixel, height / 60f);
            var go = new GameObject("Sign", typeof(RectTransform), typeof(Canvas), typeof(Image));
            go.transform.SetParent(p, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height) / scale;
            rt.localPosition = pos;
            rt.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            rt.localScale = Vector3.one * scale;
            var img = go.GetComponent<Image>();
            img.color = back;
            img.raycastTarget = false;

            var label = new GameObject("Text", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(go.transform, false);
            var lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.04f, 0.06f);
            lrt.anchorMax = new Vector2(0.96f, 0.94f);
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            var t = label.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = ink;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 6;
            t.resizeTextMaxSize = 90;
            t.raycastTarget = false;
        }

        // ------------------------------------------------------------------ Assets

        private static Mesh CubeMesh => Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        private static Material Mat(string name, float r, float g, float b, float metallic = 0f, float smoothness = 0.25f)
        {
            var m = LoadMaterial(name);
            m.SetColor("_BaseColor", new Color(r, g, b));
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Glow(string name, float r, float g, float b, float strength)
        {
            var m = Mat(name, r, g, b);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", new Color(r, g, b) * strength);
            return m;
        }

        private static Material Glass(string name, float r, float g, float b, float alpha)
        {
            var m = Mat(name, r, g, b, 0f, 0.92f);
            m.SetColor("_BaseColor", new Color(r, g, b, alpha));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        private static Material LoadMaterial(string name)
        {
            string path = $"{MatFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            return m;
        }

        /// <summary>Turns a (radius, height) outline, listed from bottom to top on the outside, around the Y axis.</summary>
        private static Mesh Lathe(string name, int segments, params (float r, float y)[] outline)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < outline.Length - 1; i++)
            {
                var (r0, y0) = outline[i];
                var (r1, y1) = outline[i + 1];
                var slope = new Vector2(y1 - y0, r0 - r1).normalized; // outward, up
                int start = verts.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float a = s * Mathf.PI * 2f / segments;
                    float c = Mathf.Cos(a), n = Mathf.Sin(a);
                    verts.Add(new Vector3(r0 * c, y0, r0 * n));
                    verts.Add(new Vector3(r1 * c, y1, r1 * n));
                    var normal = new Vector3(slope.x * c, slope.y, slope.x * n);
                    normals.Add(normal);
                    normals.Add(normal);
                }
                for (int s = 0; s < segments; s++)
                {
                    int k = start + s * 2;
                    if (r0 > 0f) tris.AddRange(new[] { k, k + 1, k + 2 });
                    if (r1 > 0f) tris.AddRange(new[] { k + 2, k + 1, k + 3 });
                }
            }
            return SaveMesh(name, m =>
            {
                m.SetVertices(verts);
                m.SetNormals(normals);
                m.SetUVs(0, verts.ConvertAll(v => new Vector2(v.x + v.z, v.y)));
                m.SetTriangles(tris, 0);
            });
        }

        /// <summary>Many copies of one small mesh as a single draw call.</summary>
        private static Mesh Combined(string name, Mesh mesh, List<Matrix4x4> copies)
        {
            var parts = copies.ConvertAll(m => new CombineInstance { mesh = mesh, transform = m }).ToArray();
            return SaveMesh(name, m => m.CombineMeshes(parts, true, true));
        }

        private static Mesh SaveMesh(string name, System.Action<Mesh> fill)
        {
            string path = $"{MeshFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = name;
            fill(mesh);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
