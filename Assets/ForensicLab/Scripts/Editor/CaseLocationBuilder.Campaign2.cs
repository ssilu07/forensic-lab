using System.Collections.Generic;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.Editor
{
    /// <summary>
    /// Rooms of Case 04 (museum), Case 05 (night train) and Case 06 (cricket stadium),
    /// and the walls and props of Case 01's Cold Vault and Loading Dock.
    /// </summary>
    public static partial class CaseLocationBuilder
    {
        private static readonly Color WarmLight = new Color(1f, 0.88f, 0.70f);
        private static readonly Color CoolLight = new Color(0.80f, 0.92f, 1f);

        private static void BuildCampaign2(GameStateManager gsm, Transform root)
        {
            gsm.extraCaseLocations.Add(new CaseLocationSet
            {
                caseId = "CASE-04",
                mainRoot = BuildRoyalGallery(root),
                vaultRoot = BuildRestorationWorkshop(root),
                dockRoot = BuildDeliveryBay(root),
                mainTab = "GALLERY", vaultTab = "WORKSHOP", dockTab = "DELIVERY",
                luminolSpot = "the smashed display case"
            });
            gsm.extraCaseLocations.Add(new CaseLocationSet
            {
                caseId = "CASE-05",
                mainRoot = BuildDiningCar(root),
                vaultRoot = BuildLuggageVan(root),
                dockRoot = BuildGuardsCabin(root),
                mainTab = "DINING CAR", vaultTab = "LUGGAGE", dockTab = "CABIN",
                luminolSpot = "the fallen chair"
            });
            gsm.extraCaseLocations.Add(new CaseLocationSet
            {
                caseId = "CASE-06",
                mainRoot = BuildDressingRoom(root),
                vaultRoot = BuildGroundsStore(root),
                dockRoot = BuildPlayersTunnel(root),
                mainTab = "DRESSING RM", vaultTab = "STORE", dockTab = "TUNNEL",
                luminolSpot = "the spilled kit bag"
            });
        }

        // ------------------------------------------------------------------ CASE 04

        private static GameObject BuildRoyalGallery(Transform root)
        {
            var wall = Mat("Museum_Wall", 0.09f, 0.24f, 0.25f);
            var wood = Mat("Museum_Wood", 0.20f, 0.11f, 0.06f, 0f, 0.45f);
            var gold = Mat("Gold", 0.85f, 0.62f, 0.24f, 0.75f, 0.6f);
            var marble = Mat("Museum_Marble", 0.40f, 0.38f, 0.35f, 0f, 0.55f);
            var slab = Mat("Museum_Slab", 0.07f, 0.13f, 0.13f, 0f, 0.7f); // dark, so the white powder stands out
            var velvet = Mat("Museum_Velvet", 0.44f, 0.04f, 0.10f, 0f, 0.1f);
            var clay = Mat("Museum_Clay", 0.58f, 0.28f, 0.14f);
            var black = Mat("HazardBlack", 0.05f, 0.05f, 0.06f);
            var glass = Glass("ClearGlass", 0.70f, 0.85f, 0.95f, 0.16f);
            var pane = Glass("CasePane", 0.45f, 0.62f, 0.68f, 0.06f); // several panes lie behind each other
            var powder = Mat("WhitePowder", 0.92f, 0.92f, 0.88f, 0f, 0.05f);

            Transform r = Room(root, "Loc_Museum_RoyalGallery", new Color(0.92f, 0.80f, 0.68f), PBRSurfaceKind.LabTiles, wall, Mat("Museum_Ceiling", 0.38f, 0.36f, 0.32f));
            WallBand(r, 0.45f, 0.90f, 0.06f, wood);
            WallBand(r, 0.93f, 0.05f, 0.09f, gold);
            WallBand(r, Height - 0.14f, 0.16f, 0.10f, gold);

            // Paintings
            Painting(r, new Vector3(-2.9f, 2.0f, 4.5f), 0f, 1.7f, 1.15f, 0);
            Painting(r, new Vector3(2.9f, 2.0f, 4.5f), 0f, 1.7f, 1.15f, 1);
            Painting(r, new Vector3(-4.5f, 2.0f, 2.4f), -90f, 1.5f, 1.1f, 2);
            Painting(r, new Vector3(-4.5f, 2.0f, -0.2f), -90f, 1.2f, 1.4f, 1);
            Painting(r, new Vector3(4.5f, 2.0f, 2.4f), 90f, 1.5f, 1.1f, 0);
            Painting(r, new Vector3(4.5f, 2.0f, -0.2f), 90f, 1.2f, 1.4f, 2);

            // The Sunstone Mask's empty place of honour
            Box(r, new Vector3(0f, 1.7f, 4.5f), new Vector3(2.1f, 2.7f, 0.08f), velvet);
            Sign(r, "THE SUNSTONE MASK", new Vector3(0f, 2.75f, 4.44f), 0f, 1.8f, 0.24f, new Color(0.08f, 0.05f, 0.03f), new Color(1f, 0.82f, 0.42f));
            Sign(r, "ROYAL GALLERY", new Vector3(0f, 3.18f, 4.44f), 0f, 1.5f, 0.20f, new Color(0.05f, 0.14f, 0.15f), new Color(0.9f, 0.86f, 0.74f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * 20f * Mathf.Deg2Rad;
                Box(r, new Vector3(Mathf.Cos(a) * 0.62f, 1.75f + Mathf.Sin(a) * 0.62f, 4.44f), new Vector3(0.32f, 0.05f, 0.02f), gold, new Vector3(0f, 0f, i * 20f));
            }

            // Display case: plinth, broken glass box, empty stand
            Box(r, new Vector3(0f, 0.41f, 1.2f), new Vector3(2.0f, 0.82f, 0.80f), wood);
            Box(r, new Vector3(0f, 0.85f, 1.2f), new Vector3(2.2f, 0.07f, 1.0f), slab);
            Box(r, new Vector3(0f, 0.07f, 1.2f), new Vector3(2.1f, 0.14f, 0.9f), gold);
            foreach (float x in new[] { -0.45f, 0.45f })
                foreach (float z in new[] { 1.12f, 1.60f })
                    Box(r, new Vector3(x, 1.28f, z), new Vector3(0.025f, 0.80f, 0.025f), gold);
            Box(r, new Vector3(0f, 1.68f, 1.36f), new Vector3(0.95f, 0.03f, 0.53f), gold);
            Box(r, new Vector3(0f, 1.28f, 1.60f), new Vector3(0.90f, 0.78f, 0.01f), pane);
            Box(r, new Vector3(-0.45f, 1.28f, 1.36f), new Vector3(0.01f, 0.78f, 0.48f), pane);
            Box(r, new Vector3(0.45f, 1.28f, 1.36f), new Vector3(0.01f, 0.78f, 0.48f), pane);
            Box(r, new Vector3(0f, 1.58f, 1.12f), new Vector3(0.90f, 0.18f, 0.01f), pane);
            Box(r, new Vector3(-0.36f, 1.22f, 1.12f), new Vector3(0.18f, 0.62f, 0.01f), pane);
            Part(r, new Vector3(0f, 0.885f, 1.36f), Lathe("MaskStand", 16, (0.13f, 0f), (0.12f, 0.03f), (0.02f, 0.05f), (0.018f, 0.34f), (0.05f, 0.36f), (0f, 0.38f)), velvet);

            // Rope barrier, one post knocked over
            var post = Lathe("RopePost", 14, (0.15f, 0f), (0.14f, 0.03f), (0.02f, 0.06f), (0.02f, 0.88f), (0.045f, 0.92f), (0f, 0.98f));
            foreach (float x in new[] { -1.6f, 1.6f }) foreach (float z in new[] { 2.2f, 3.3f }) Part(r, new Vector3(x, 0f, z), post, gold);
            foreach (float x in new[] { -1.6f, 1.6f }) Cylinder(r, new Vector3(x, 0.80f, 2.75f), 0.022f, 1.08f, velvet, new Vector3(90f, 0f, 0f));
            Cylinder(r, new Vector3(0f, 0.80f, 3.3f), 0.022f, 3.2f, velvet, new Vector3(0f, 0f, 90f));
            Part(r, new Vector3(2.35f, 0.14f, 0.1f), post, gold, 1f, new Vector3(0f, 25f, 86f));

            // Greek vases on pedestals
            var vase = Lathe("GreekVase", 20, (0.09f, 0f), (0.10f, 0.02f), (0.05f, 0.05f), (0.19f, 0.26f), (0.17f, 0.42f), (0.07f, 0.52f), (0.07f, 0.60f), (0.12f, 0.64f));
            var band = Lathe("GreekVaseBand", 20, (0.186f, 0.25f), (0.196f, 0.27f), (0.194f, 0.33f), (0.184f, 0.35f));
            foreach (var p in new[] { new Vector3(-3.7f, 0f, 3.6f), new Vector3(3.7f, 0f, 3.6f), new Vector3(3.7f, 0f, 1.1f) })
            {
                Box(r, p + Vector3.up * 0.5f, new Vector3(0.50f, 1.0f, 0.50f), marble);
                Box(r, p + Vector3.up * 1.02f, new Vector3(0.58f, 0.05f, 0.58f), marble);
                Part(r, p + Vector3.up * 1.045f, vase, clay);
                Part(r, p + Vector3.up * 1.045f, band, black);
            }

            // Visitor bench with the note
            Box(r, new Vector3(-2.05f, 0.45f, 0.95f), new Vector3(1.15f, 0.12f, 0.50f), velvet);
            foreach (float x in new[] { -2.5f, -1.6f }) Box(r, new Vector3(x, 0.20f, 0.95f), new Vector3(0.08f, 0.40f, 0.42f), gold);
            var note = Clue(r, "Clue_GalleryNote", new Vector3(-1.95f, 0.51f, 0.88f), 16f, "ev_ransom_note", new Vector3(0.42f, 0.16f, 0.36f));
            var paper = Mat("Cream", 0.80f, 0.74f, 0.62f);
            Box(note, new Vector3(-0.06f, 0.012f, 0f), new Vector3(0.16f, 0.006f, 0.22f), paper, new Vector3(0f, 0f, 7f));
            Box(note, new Vector3(0.09f, 0.014f, 0f), new Vector3(0.16f, 0.006f, 0.22f), paper, new Vector3(0f, 0f, -9f));
            for (int i = 0; i < 4; i++) Box(note, new Vector3(-0.06f, 0.017f, 0.07f - i * 0.04f), new Vector3(0.11f - i % 2 * 0.03f, 0.002f, 0.008f), black, new Vector3(0f, 0f, 7f));

            var soda = Clue(r, "Clue_SodaAsh", new Vector3(0.68f, 0.885f, 0.92f), 0f, "ev_copper_powder", new Vector3(0.44f, 0.20f, 0.34f));
            var heap = Lathe("PowderHeap", 14, (0.055f, 0f), (0.03f, 0.012f), (0f, 0.022f));
            Part(soda, Vector3.zero, heap, powder, 2.1f);
            Part(soda, new Vector3(0.13f, 0f, 0.05f), heap, powder, 1.2f);
            for (int i = 0; i < 6; i++)
                Box(soda, new Vector3(-0.15f + i * 0.055f, 0.006f, 0.09f - (i % 3) * 0.075f), new Vector3(0.045f, 0.004f, 0.07f), glass, new Vector3(i * 9f, i * 57f, 0f));

            var latch = Clue(r, "Clue_ForcedLatch", new Vector3(-0.50f, 0.885f, 0.90f), 12f, "ev_dna_swab", new Vector3(0.34f, 0.20f, 0.28f));
            Box(latch, new Vector3(0f, 0.012f, 0f), new Vector3(0.18f, 0.02f, 0.09f), gold);
            Cylinder(latch, new Vector3(0.05f, 0.045f, 0f), 0.022f, 0.06f, gold);
            Box(latch, new Vector3(-0.10f, 0.05f, 0.01f), new Vector3(0.13f, 0.018f, 0.035f), gold, new Vector3(0f, 18f, 34f));

            for (int i = 0; i < 9; i++)
                Box(r, new Vector3(1.25f + Mathf.Sin(i * 2.4f) * (0.08f + i * 0.035f), 0.015f, 0.75f + Mathf.Cos(i * 2.4f) * (0.08f + i * 0.03f)), new Vector3(0.06f, 0.005f, 0.10f), glass, new Vector3(i * 8f, i * 47f, 0f));
            LuminolTrail(r, new Vector3(1.55f, 0.015f, 0.25f), -25f);
            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(-0.7f, 0.01f, -0.7f), -25f);

            Spot(r, "Gallery_Key", new Vector3(0f, 3.4f, 0.9f), new Vector3(90f, 0f, 0f), WarmLight, 8.5f, 9f, 118f, true);
            Fill(r, "Gallery_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(1f, 0.94f, 0.84f), 5.5f, 11f);
            Fill(r, "Gallery_BackGlow", new Vector3(0f, 2.3f, 3.2f), new Color(1f, 0.80f, 0.52f), 4f, 7f);
            return Finish(r);
        }

        private static GameObject BuildRestorationWorkshop(Transform root)
        {
            var wall = Mat("Workshop_Wall", 0.46f, 0.40f, 0.30f);
            var oak = Mat("Cellar_Oak", 0.40f, 0.23f, 0.11f, 0f, 0.3f);
            var oakDark = Mat("Cellar_OakDark", 0.22f, 0.12f, 0.06f, 0f, 0.3f);
            var gold = Mat("Gold", 0.85f, 0.62f, 0.24f, 0.75f, 0.6f);
            var plaster = Mat("Plaster", 0.66f, 0.64f, 0.60f, 0f, 0.15f);
            var iron = Mat("Iron", 0.16f, 0.16f, 0.18f, 0.7f, 0.4f);
            var cloth = Mat("Tablecloth", 0.40f, 0.34f, 0.26f, 0f, 0.1f);
            var bulb = Glow("WarmBulb", 1f, 0.80f, 0.45f, 2.2f);
            var night = Glow("Gala_NightSky", 0.05f, 0.10f, 0.24f, 0.6f);
            var glass = Glass("ClearGlass", 0.70f, 0.85f, 0.95f, 0.16f);
            var pigments = Pigments();

            Transform r = Room(root, "Loc_Museum_Workshop", new Color(1f, 0.92f, 0.78f), PBRSurfaceKind.WoodCorkboard, wall, Mat("Workshop_Ceiling", 0.36f, 0.33f, 0.28f));
            WallBand(r, 0.10f, 0.20f, 0.05f, oakDark);
            WallBand(r, 2.95f, 0.06f, 0.05f, oakDark);

            // Tall studio window
            Box(r, new Vector3(0f, 1.95f, 4.56f), new Vector3(2.2f, 1.9f, 0.05f), night);
            for (int i = 0; i <= 3; i++) Box(r, new Vector3(-1.1f + i * 0.733f, 1.95f, 4.51f), new Vector3(0.06f, 1.95f, 0.07f), oakDark);
            for (int i = 0; i <= 2; i++) Box(r, new Vector3(0f, 1.0f + i * 0.95f, 4.51f), new Vector3(2.26f, 0.06f, 0.07f), oakDark);

            // Pigment shelves
            foreach (float y in new[] { 0.55f, 1.05f, 1.55f, 2.05f }) Box(r, new Vector3(-2.95f, y, 4.32f), new Vector3(2.4f, 0.05f, 0.42f), oak);
            foreach (float x in new[] { -4.12f, -1.78f }) Box(r, new Vector3(x, 1.2f, 4.32f), new Vector3(0.06f, 2.4f, 0.42f), oak);
            var jar = Lathe("PigmentJar", 12, (0f, 0f), (0.075f, 0f), (0.08f, 0.02f), (0.08f, 0.17f), (0.055f, 0.20f), (0.055f, 0.23f), (0f, 0.23f));
            for (int c = 0; c < pigments.Length; c++)
            {
                var copies = new List<Matrix4x4>();
                for (int shelf = 0; shelf < 4; shelf++)
                    for (int j = 0; j < 11; j++)
                        if ((j + shelf * 2) % pigments.Length == c)
                            copies.Add(Matrix4x4.TRS(new Vector3(-3.95f + j * 0.20f, 0.575f + shelf * 0.5f, 4.28f), Quaternion.identity, new Vector3(1f, 0.8f + (j + shelf) % 3 * 0.18f, 1f)));
                Part(r, Vector3.zero, Combined($"PigmentJars{c}", jar, copies), pigments[c]);
            }

            // Easel with a half-cleaned painting, bust and loose frames
            Easel(r, new Vector3(2.7f, 0f, 2.9f), 24f, oak);
            var bust = Group(r, "PlasterBust", new Vector3(3.75f, 0f, 1.2f), 0f);
            Box(bust, new Vector3(0f, 0.5f, 0f), new Vector3(0.44f, 1.0f, 0.44f), oakDark);
            Part(bust, new Vector3(0f, 1.0f, 0f), Lathe("BustBase", 18, (0.13f, 0f), (0.12f, 0.05f), (0.06f, 0.08f), (0.20f, 0.17f), (0.23f, 0.28f), (0.09f, 0.36f), (0.06f, 0.44f)), plaster);
            Sphere(bust, new Vector3(0f, 1.52f, 0f), 1f, plaster).localScale = new Vector3(0.20f, 0.27f, 0.23f);
            for (int i = 0; i < 4; i++)
            {
                float w = 1.0f + i * 0.14f, h = 0.75f + i * 0.12f;
                var frame = Group(r, "LooseFrame", new Vector3(-4.35f + i * 0.09f, h / 2f, 1.0f + i * 0.12f), -90f);
                foreach (int s in new[] { -1, 1 })
                {
                    Box(frame, new Vector3(0f, s * (h / 2f - 0.04f), 0f), new Vector3(w, 0.08f, 0.05f), i % 2 == 0 ? gold : oak);
                    Box(frame, new Vector3(s * (w / 2f - 0.04f), 0f, 0f), new Vector3(0.08f, h, 0.05f), i % 2 == 0 ? gold : oak);
                }
            }

            // Workbench with the copied mask
            Box(r, new Vector3(0f, 0.86f, 1.2f), new Vector3(2.4f, 0.08f, 1.0f), oak);
            foreach (float x in new[] { -1.05f, 1.05f }) foreach (float z in new[] { 0.80f, 1.60f }) Box(r, new Vector3(x, 0.41f, z), new Vector3(0.10f, 0.82f, 0.10f), oakDark);
            Box(r, new Vector3(0f, 0.25f, 1.2f), new Vector3(2.2f, 0.05f, 0.85f), oakDark);
            Box(r, new Vector3(0.02f, 0.905f, 1.38f), new Vector3(0.60f, 0.012f, 0.44f), cloth, new Vector3(0f, 8f, 0f));
            var mask = Group(r, "CopiedMask", new Vector3(0f, 1.02f, 1.42f), 0f);
            mask.localRotation = Quaternion.Euler(28f, 0f, 0f);
            Sphere(mask, Vector3.zero, 1f, gold).localScale = new Vector3(0.22f, 0.28f, 0.12f);
            foreach (int s in new[] { -1, 1 }) Sphere(mask, new Vector3(s * 0.045f, 0.03f, -0.052f), 1f, iron).localScale = new Vector3(0.05f, 0.025f, 0.02f);
            Box(mask, new Vector3(0f, -0.06f, -0.056f), new Vector3(0.07f, 0.015f, 0.012f), iron);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                Box(mask, new Vector3(Mathf.Cos(a) * 0.15f, 0.03f + Mathf.Sin(a) * 0.17f, 0.01f), new Vector3(0.10f, 0.03f, 0.015f), gold, new Vector3(0f, 0f, i * 22.5f));
            }
            var pot = Lathe("BrushPot", 14, (0f, 0f), (0.055f, 0f), (0.06f, 0.12f), (0.052f, 0.12f), (0.048f, 0.02f), (0f, 0.02f));
            Part(r, new Vector3(-0.90f, 0.90f, 1.42f), pot, pigments[1]);
            for (int i = 0; i < 5; i++) Cylinder(r, new Vector3(-0.90f + (i - 2) * 0.018f, 1.09f, 1.42f + (i % 2) * 0.02f), 0.006f, 0.28f, i % 2 == 0 ? oak : iron, new Vector3(0f, 0f, (2 - i) * 7f));
            for (int i = 0; i < 3; i++) Part(r, new Vector3(0.72f + i * 0.17f, 0.90f, 1.45f), jar, pigments[(i * 2) % pigments.Length], 0.85f);
            Cylinder(r, new Vector3(0f, 3.05f, 1.2f), 0.012f, 1.1f, iron);
            Part(r, new Vector3(0f, 2.40f, 1.2f), Lathe("WorkshopLamp", 18, (0.28f, 0f), (0.10f, 0.16f), (0.03f, 0.20f), (0f, 0.20f)), iron);
            Sphere(r, new Vector3(0f, 2.44f, 1.2f), 0.12f, bulb);
            Sign(r, "RESTORATION WORKSHOP", new Vector3(-2.95f, 2.62f, 4.48f), 0f, 2.1f, 0.24f, new Color(0.16f, 0.08f, 0.04f), new Color(0.95f, 0.78f, 0.45f));
            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(0.9f, 0.01f, -0.7f), 18f);

            // Clues
            var varnish = Clue(r, "Clue_VarnishJar", new Vector3(0.50f, 0.90f, 0.95f), 0f, "ev_fingerprint_beaker", new Vector3(0.28f, 0.30f, 0.28f));
            Part(varnish, Vector3.zero, Lathe("VarnishFill", 18, (0f, 0.008f), (0.074f, 0.010f), (0.074f, 0.12f), (0f, 0.12f)), Mat("Varnish", 0.62f, 0.30f, 0.05f, 0f, 0.8f));
            Part(varnish, Vector3.zero, Lathe("VarnishJar", 18, (0.080f, 0f), (0.084f, 0.02f), (0.084f, 0.15f), (0.060f, 0.18f), (0.060f, 0.20f)), glass);
            Part(varnish, new Vector3(0f, 0.195f, 0f), Lathe("VarnishLid", 18, (0.066f, 0f), (0.066f, 0.03f), (0f, 0.032f)), gold);
            ThermalClue(r, new Vector3(-0.50f, 0.90f, 0.95f));

            Spot(r, "Workshop_Key", new Vector3(0f, 3.3f, 0.9f), new Vector3(90f, 0f, 0f), WarmLight, 8.5f, 9f, 118f, true);
            Fill(r, "Workshop_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(1f, 0.90f, 0.74f), 5f, 11f);
            Fill(r, "Workshop_MoonFill", new Vector3(0.4f, 2.3f, 3.2f), new Color(0.62f, 0.78f, 1f), 3.5f, 6f);
            return Finish(r);
        }

        private static GameObject BuildDeliveryBay(Transform root)
        {
            var brick = Mat("Delivery_Brick", 0.36f, 0.20f, 0.15f);
            var mortar = Mat("Delivery_Mortar", 0.24f, 0.14f, 0.11f);
            var wood = Mat("Crate_Pine", 0.52f, 0.36f, 0.19f, 0f, 0.2f);
            var steel = Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f);
            var yellow = Mat("HazardYellow", 0.90f, 0.66f, 0.06f);
            var black = Mat("HazardBlack", 0.05f, 0.05f, 0.06f);
            var burlap = Mat("Burlap", 0.58f, 0.46f, 0.28f);

            Transform r = Room(root, "Loc_Museum_DeliveryBay", new Color(0.70f, 0.62f, 0.56f), PBRSurfaceKind.LabTiles, brick, Mat("Delivery_Ceiling", 0.24f, 0.23f, 0.22f));
            for (int i = 0; i < 9; i++) WallBand(r, 0.35f + i * 0.38f, 0.02f, 0.02f, mortar);
            RollerDoor(r, new Vector3(-1.7f, 0f, 4.45f), 3.2f, 2.8f, steel, yellow, black);
            Hazard(r, new Vector3(-1.7f, 0.012f, 3.8f), 3.2f, yellow, black, true);
            Sign(r, "MUSEUM DELIVERIES", new Vector3(-1.7f, 3.2f, 4.42f), 0f, 2.3f, 0.26f, new Color(0.05f, 0.14f, 0.15f), new Color(0.9f, 0.86f, 0.74f));

            // Art crates, one opened
            var stencil = new Color(0.12f, 0.06f, 0.03f);
            ArtCrate(r, new Vector3(2.2f, 0f, 3.5f), -8f, new Vector3(1.4f, 1.7f, 0.6f), wood, "FRAGILE\nTHIS SIDE UP", stencil);
            ArtCrate(r, new Vector3(3.6f, 0f, 2.7f), -48f, new Vector3(1.1f, 1.1f, 0.7f), wood, "PLASTER\nCOPIES", stencil);
            ArtCrate(r, new Vector3(-3.6f, 0f, 1.6f), 62f, new Vector3(1.2f, 0.9f, 0.8f), wood, "HANDLE\nWITH CARE", stencil);
            Box(r, new Vector3(-3.6f, 0.97f, 1.6f), new Vector3(0.7f, 0.14f, 0.5f), burlap, new Vector3(0f, 40f, 0f));

            // Packing table and crate with the gloves
            Box(r, new Vector3(0.1f, 0.86f, 1.2f), new Vector3(2.2f, 0.07f, 0.95f), wood);
            foreach (float x in new[] { -0.9f, 1.1f }) Box(r, new Vector3(x, 0.42f, 1.2f), new Vector3(0.08f, 0.82f, 0.80f), steel);
            Cylinder(r, new Vector3(0.75f, 1.0f, 1.4f), 0.10f, 0.55f, burlap, new Vector3(0f, 0f, 90f));
            Box(r, new Vector3(0.25f, 0.92f, 1.0f), new Vector3(0.28f, 0.05f, 0.20f), Mat("Cardboard", 0.60f, 0.44f, 0.26f, 0f, 0.1f), new Vector3(0f, 14f, 0f));

            // The covered trolley Rosa saw
            var trolley = Group(r, "CoveredTrolley", new Vector3(2.35f, 0f, 1.1f), -28f);
            Box(trolley, new Vector3(0f, 0.22f, 0f), new Vector3(0.75f, 0.05f, 0.50f), steel);
            Box(trolley, new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.42f, 0.38f), burlap);
            Box(trolley, new Vector3(0.40f, 0.60f, 0f), new Vector3(0.04f, 0.80f, 0.44f), steel);
            foreach (float x in new[] { -0.30f, 0.30f }) foreach (float z in new[] { -0.2f, 0.2f }) Cylinder(trolley, new Vector3(x, 0.09f, z), 0.09f, 0.04f, black, new Vector3(90f, 0f, 0f));

            // Clues
            Box(r, new Vector3(-0.45f, 0.99f, 1.18f), new Vector3(0.20f, 0.20f, 0.14f), steel);
            TerminalClue(r, new Vector3(-0.45f, 1.20f, 1.08f), "KEYCARD #07\nA. BRANDT\n20:52 ROYAL GALLERY", new Color(0.55f, 1f, 0.72f), 1.2f);

            ArtCrate(r, new Vector3(-1.75f, 0f, 1.9f), 14f, new Vector3(0.9f, 0.55f, 0.65f), wood, "RETURN\nTO STORE", stencil);
            var gloves = Clue(r, "Clue_RestorerGloves", new Vector3(-1.75f, 0.55f, 1.80f), 10f, "ev_dock_boots", new Vector3(0.62f, 0.24f, 0.46f));
            Glove(gloves, new Vector3(-0.13f, 0.03f, 0f), -14f, 1f);
            Glove(gloves, new Vector3(0.14f, 0.03f, 0.02f), 22f, -1f);

            Spot(r, "Delivery_Key", new Vector3(0f, 3.4f, 0.9f), new Vector3(90f, 0f, 0f), new Color(1f, 0.90f, 0.72f), 9f, 9f, 118f, true);
            Fill(r, "Delivery_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(1f, 0.92f, 0.80f), 5.5f, 11f);
            Fill(r, "Delivery_BackFill", new Vector3(-0.6f, 2.4f, 2.9f), new Color(0.72f, 0.86f, 1f), 3.5f, 6f);
            return Finish(r);
        }

        // ------------------------------------------------------------------ CASE 05

        private static GameObject BuildDiningCar(Transform root)
        {
            var panel = Mat("Train_Panel", 0.32f, 0.16f, 0.08f, 0f, 0.5f);
            var panelDark = Mat("Train_PanelDark", 0.17f, 0.08f, 0.04f, 0f, 0.5f);
            var cream = Mat("Train_Cream", 0.60f, 0.54f, 0.42f);
            var brass = Mat("Gold", 0.85f, 0.62f, 0.24f, 0.75f, 0.6f);
            var seat = Mat("Train_Seat", 0.08f, 0.22f, 0.34f, 0f, 0.15f);
            var cloth = Mat("Tablecloth", 0.40f, 0.34f, 0.26f, 0f, 0.1f);
            var china = Mat("OffWhite", 0.78f, 0.77f, 0.72f);
            var black = Mat("PianoBlack", 0.03f, 0.03f, 0.035f, 0f, 0.85f);
            var bulb = Glow("WarmBulb", 1f, 0.80f, 0.45f, 2.2f);
            var glass = Glass("ClearGlass", 0.70f, 0.85f, 0.95f, 0.16f);
            var silver = Mat("Pantry_Steel", 0.55f, 0.58f, 0.60f, 0.6f, 0.55f);

            Transform r = Room(root, "Loc_Train_DiningCar", new Color(0.95f, 0.62f, 0.52f), PBRSurfaceKind.WoodCorkboard, cream, cream);
            WallBand(r, 0.55f, 1.10f, 0.06f, panel);
            WallBand(r, 1.12f, 0.05f, 0.09f, brass);
            WallBand(r, 2.72f, 0.22f, 0.08f, panel);
            TrainRibs(r, panelDark);
            foreach (float z in new[] { -1.3f, 0.7f, 2.7f }) foreach (int s in new[] { -1, 1 }) SnowWindow(r, s, z, panelDark, brass, seat);

            // Carpet runner
            Box(r, new Vector3(0f, 0.004f, 0f), new Vector3(3.0f, 0.008f, 9.0f), brass);
            Box(r, new Vector3(0f, 0.008f, 0f), new Vector3(2.85f, 0.012f, 9.0f), seat);

            // Side tables with lamps and benches
            var lampShade = Lathe("TableLampShade", 16, (0.11f, 0f), (0.06f, 0.12f), (0f, 0.125f));
            var lampFoot = Lathe("TableLampFoot", 14, (0.06f, 0f), (0.05f, 0.015f), (0.012f, 0.03f), (0.012f, 0.20f), (0f, 0.20f));
            foreach (int s in new[] { -1, 1 })
                foreach (float z in new[] { 0.7f, 2.7f })
                {
                    Box(r, new Vector3(s * 3.75f, 0.74f, z), new Vector3(1.4f, 0.05f, 0.80f), cloth);
                    Box(r, new Vector3(s * 3.75f, 0.60f, z), new Vector3(1.42f, 0.24f, 0.82f), cloth);
                    Cylinder(r, new Vector3(s * 3.4f, 0.24f, z), 0.05f, 0.48f, brass);
                    Part(r, new Vector3(s * 4.15f, 0.765f, z), lampFoot, brass);
                    Part(r, new Vector3(s * 4.15f, 0.93f, z), lampShade, bulb);
                    Part(r, new Vector3(s * 3.55f, 0.765f, z), Lathe("Plate", 18, (0.07f, 0f), (0.13f, 0.015f), (0.12f, 0.018f), (0f, 0.010f)), china);
                    foreach (int d in new[] { -1, 1 })
                    {
                        Box(r, new Vector3(s * 3.8f, 0.42f, z + d * 0.78f), new Vector3(1.2f, 0.14f, 0.40f), seat);
                        Box(r, new Vector3(s * 3.8f, 0.80f, z + d * 0.97f), new Vector3(1.2f, 0.72f, 0.09f), seat);
                        Box(r, new Vector3(s * 3.8f, 1.18f, z + d * 0.97f), new Vector3(1.24f, 0.05f, 0.11f), brass);
                    }
                }

            // End wall: door to the luggage van and the upright piano
            Box(r, new Vector3(1.35f, 1.15f, 4.50f), new Vector3(1.05f, 2.3f, 0.10f), panelDark);
            Box(r, new Vector3(1.35f, 1.62f, 4.44f), new Vector3(0.55f, 0.80f, 0.04f), Glow("Train_NightSnow", 0.10f, 0.16f, 0.30f, 0.6f));
            Sphere(r, new Vector3(0.95f, 1.05f, 4.42f), 0.07f, brass);
            Sign(r, "LUGGAGE VAN", new Vector3(1.35f, 2.42f, 4.43f), 0f, 0.95f, 0.16f, new Color(0.14f, 0.05f, 0.03f), new Color(1f, 0.82f, 0.42f));
            var piano = Group(r, "UprightPiano", new Vector3(-1.15f, 0f, 4.15f), 0f);
            Box(piano, new Vector3(0f, 0.62f, 0.08f), new Vector3(1.55f, 1.24f, 0.42f), black);
            Box(piano, new Vector3(0f, 0.72f, -0.24f), new Vector3(1.50f, 0.07f, 0.34f), black);
            Box(piano, new Vector3(0f, 0.765f, -0.27f), new Vector3(1.34f, 0.025f, 0.20f), china);
            var keys = new List<Matrix4x4>();
            for (int i = 0; i < 24; i++) if (i % 7 != 2 && i % 7 != 6) keys.Add(Matrix4x4.TRS(new Vector3(-0.63f + i * 0.055f, 0.785f, -0.24f), Quaternion.identity, new Vector3(0.026f, 0.022f, 0.12f)));
            Part(piano, Vector3.zero, Combined("PianoKeys", CubeMesh, keys), black);
            foreach (int s in new[] { -1, 1 }) Box(piano, new Vector3(s * 0.70f, 0.35f, -0.34f), new Vector3(0.07f, 0.70f, 0.07f), black);
            Box(piano, new Vector3(0f, 1.02f, -0.15f), new Vector3(0.44f, 0.26f, 0.015f), china, new Vector3(-10f, 0f, 0f));
            Cylinder(r, new Vector3(-1.15f, 0.46f, 3.35f), 0.19f, 0.08f, seat);
            Cylinder(r, new Vector3(-1.15f, 0.21f, 3.35f), 0.03f, 0.42f, brass);
            Sign(r, "NORTHERN STAR EXPRESS", new Vector3(-0.2f, 2.98f, 4.44f), 0f, 2.6f, 0.24f, new Color(0.06f, 0.10f, 0.20f), new Color(1f, 0.82f, 0.42f));

            // Table 3: where the courier sat
            Box(r, new Vector3(0f, 0.80f, 1.2f), new Vector3(2.0f, 0.05f, 0.95f), cloth);
            Box(r, new Vector3(0f, 0.66f, 1.2f), new Vector3(2.02f, 0.26f, 0.97f), cloth);
            foreach (float x in new[] { -0.7f, 0.7f }) Cylinder(r, new Vector3(x, 0.28f, 1.2f), 0.05f, 0.56f, brass);
            Part(r, new Vector3(0f, 0.825f, 1.50f), lampFoot, brass);
            Part(r, new Vector3(0f, 0.99f, 1.50f), lampShade, bulb);
            var plate = Lathe("Plate", 18, (0.07f, 0f), (0.13f, 0.015f), (0.12f, 0.018f), (0f, 0.010f));
            Part(r, new Vector3(-0.35f, 0.825f, 1.42f), plate, china, 1.15f);
            Part(r, new Vector3(0.42f, 0.825f, 1.42f), plate, china, 1.15f);
            Goblet(r, new Vector3(0.70f, 0.825f, 1.45f), glass, Mat("RedWine", 0.42f, 0.01f, 0.06f, 0f, 0.5f));
            Chair(r, new Vector3(-1.35f, 0f, 1.3f), 90f, panelDark, seat);
            var fallen = Chair(r, new Vector3(1.65f, 0.24f, 0.55f), 30f, panelDark, seat);
            fallen.localRotation = Quaternion.Euler(-90f, 30f, 0f);

            // Clues
            var card = Clue(r, "Clue_MenuCard", new Vector3(-0.52f, 0.825f, 0.95f), 12f, "ev_ransom_note", new Vector3(0.32f, 0.26f, 0.26f));
            Box(card, new Vector3(0f, 0.095f, 0f), new Vector3(0.18f, 0.19f, 0.006f), Mat("Cream", 0.80f, 0.74f, 0.62f), new Vector3(14f, 0f, 0f));
            Sign(card, "MENU\nTABLE 3\nAFTER THE SOUP", new Vector3(0f, 0.096f, -0.006f), 0f, 0.16f, 0.16f, new Color(0.90f, 0.85f, 0.72f), new Color(0.05f, 0.05f, 0.18f), 14f);

            var tray = Clue(r, "Clue_SaltTray", new Vector3(0.50f, 0.825f, 0.94f), -8f, "ev_copper_powder", new Vector3(0.44f, 0.18f, 0.34f));
            Box(tray, new Vector3(0f, 0.008f, 0f), new Vector3(0.36f, 0.014f, 0.25f), silver);
            foreach (int s in new[] { -1, 1 }) Box(tray, new Vector3(s * 0.18f, 0.018f, 0f), new Vector3(0.015f, 0.03f, 0.25f), silver);
            Crystals(tray, new Vector3(0f, 0.015f, 0f), Mat("SaltCrystal", 0.86f, 0.90f, 0.94f, 0f, 0.7f), 1f);

            var cup = Clue(r, "Clue_Teacup", new Vector3(0f, 0.825f, 0.90f), 0f, "ev_dna_swab", new Vector3(0.28f, 0.18f, 0.26f));
            Part(cup, Vector3.zero, plate, china, 0.75f);
            Part(cup, new Vector3(0f, 0.012f, 0f), Lathe("Teacup", 18, (0f, 0f), (0.028f, 0f), (0.050f, 0.035f), (0.056f, 0.075f), (0.051f, 0.075f), (0.044f, 0.035f), (0f, 0.012f)), china, 1.1f);
            Part(cup, new Vector3(0f, 0.070f, 0f), Lathe("TeaSurface", 16, (0.052f, 0f), (0f, 0.001f)), Mat("Tea", 0.30f, 0.12f, 0.03f, 0f, 0.7f));
            Box(cup, new Vector3(0.074f, 0.055f, 0f), new Vector3(0.035f, 0.010f, 0.010f), china);
            Box(cup, new Vector3(0.090f, 0.040f, 0f), new Vector3(0.010f, 0.036f, 0.010f), china);

            LuminolTrail(r, new Vector3(1.35f, 0.022f, 0.15f), 20f);
            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(-0.8f, 0.02f, -0.8f), 20f);

            Spot(r, "Dining_Key", new Vector3(0f, 3.2f, 0.9f), new Vector3(90f, 0f, 0f), new Color(1f, 0.82f, 0.56f), 8.5f, 9f, 118f, true);
            Fill(r, "Dining_FrontFill", new Vector3(0f, 2.4f, -1.8f), new Color(1f, 0.88f, 0.70f), 5.5f, 11f);
            Fill(r, "Dining_BackGlow", new Vector3(0f, 2.2f, 3.0f), new Color(1f, 0.72f, 0.42f), 4f, 7f);
            return Finish(r);
        }

        private static GameObject BuildLuggageVan(Transform root)
        {
            var wall = Mat("Van_Wall", 0.20f, 0.28f, 0.26f, 0.2f, 0.35f);
            var wallDark = Mat("Van_WallDark", 0.10f, 0.15f, 0.14f, 0.2f, 0.35f);
            var steel = Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f);
            var brass = Mat("Gold", 0.85f, 0.62f, 0.24f, 0.75f, 0.6f);
            var leather = Mat("Luggage_Leather", 0.38f, 0.19f, 0.08f, 0f, 0.4f);
            var navy = Mat("Luggage_Navy", 0.08f, 0.14f, 0.28f, 0f, 0.35f);
            var red = Mat("Luggage_Red", 0.44f, 0.08f, 0.08f, 0f, 0.4f);
            var tan = Mat("Luggage_Tan", 0.58f, 0.42f, 0.24f, 0f, 0.3f);
            var strap = Mat("BootLeather", 0.09f, 0.08f, 0.08f, 0f, 0.35f);
            var foam = Mat("Foam", 0.06f, 0.06f, 0.07f, 0f, 0.05f);
            var aluminium = Mat("Titanium", 0.70f, 0.72f, 0.76f, 0.6f, 0.65f);
            var bulb = Glow("WarmBulb", 1f, 0.80f, 0.45f, 2.2f);
            var colors = new[] { leather, navy, red, tan };

            Transform r = Room(root, "Loc_Train_LuggageVan", new Color(0.85f, 0.90f, 0.84f), PBRSurfaceKind.WoodCorkboard, wall, wallDark);
            PanelSeams(r, wallDark);
            TrainRibs(r, steel);
            WallBand(r, 0.10f, 0.20f, 0.08f, wallDark);

            // Racks full of luggage on the back and side walls
            foreach (float y in new[] { 0.30f, 1.15f, 2.0f })
            {
                Box(r, new Vector3(0f, y, 4.15f), new Vector3(6.6f, 0.06f, 0.75f), steel);
                Box(r, new Vector3(0f, y + 0.16f, 3.78f), new Vector3(6.6f, 0.03f, 0.03f), brass);
            }
            for (int i = 0; i <= 4; i++) Box(r, new Vector3(-3.3f + i * 1.65f, 1.35f, 4.15f), new Vector3(0.07f, 2.7f, 0.70f), steel);
            for (int shelf = 0; shelf < 3; shelf++)
                for (int i = 0; i < 8; i++)
                {
                    if ((shelf * 3 + i) % 7 == 3) continue; // a gap here and there
                    float w = 0.56f + (i + shelf) % 3 * 0.08f, h = 0.38f + (i * 2 + shelf) % 3 * 0.10f;
                    Suitcase(r, new Vector3(-2.86f + i * 0.82f, 0.33f + shelf * 0.85f, 4.12f), (i % 3 - 1) * 3f, new Vector3(w, h, 0.46f), colors[(i + shelf * 2) % 4], strap, brass);
                }
            Suitcase(r, new Vector3(-3.7f, 0f, 2.4f), 74f, new Vector3(1.05f, 0.62f, 0.60f), leather, strap, brass);
            Suitcase(r, new Vector3(-3.7f, 0.62f, 2.4f), 82f, new Vector3(0.75f, 0.30f, 0.50f), navy, strap, brass);
            Suitcase(r, new Vector3(3.6f, 0f, 2.6f), -70f, new Vector3(1.10f, 0.66f, 0.62f), red, strap, brass);
            Suitcase(r, new Vector3(3.55f, 0.66f, 2.6f), -62f, new Vector3(0.70f, 0.40f, 0.44f), tan, strap, brass);
            Suitcase(r, new Vector3(2.7f, 0f, 1.6f), 18f, new Vector3(0.62f, 0.44f, 0.24f), navy, strap, brass);
            Suitcase(r, new Vector3(-2.6f, 0f, 1.3f), -24f, new Vector3(0.58f, 0.42f, 0.22f), tan, strap, brass);

            // Sliding side door with snow blown in
            Box(r, new Vector3(4.5f, 1.25f, 0.2f), new Vector3(0.10f, 2.4f, 1.8f), steel);
            Box(r, new Vector3(4.44f, 1.75f, 0.2f), new Vector3(0.03f, 0.55f, 0.9f), Glow("Train_NightSnow", 0.10f, 0.16f, 0.30f, 0.6f));
            Part(r, new Vector3(4.0f, 0f, 0.2f), Lathe("FrostPatch", 14, (0.60f, 0f), (0.45f, 0.012f), (0f, 0.018f)), Mat("IcePatch", 0.30f, 0.42f, 0.50f, 0f, 0.75f), 0.7f);

            // Sorting table with the three blankets
            Box(r, new Vector3(0f, 0.86f, 1.2f), new Vector3(2.3f, 0.07f, 0.95f), Mat("Cellar_Oak", 0.40f, 0.23f, 0.11f, 0f, 0.3f));
            foreach (float x in new[] { -1.0f, 1.0f }) Box(r, new Vector3(x, 0.42f, 1.2f), new Vector3(0.08f, 0.82f, 0.80f), steel);
            for (int i = 0; i < 3; i++) Box(r, new Vector3(0f + i * 0.02f, 0.925f + i * 0.055f, 1.45f), new Vector3(0.52f, 0.05f, 0.34f), i == 1 ? tan : (i == 0 ? navy : red), new Vector3(0f, i * 7f - 6f, 0f));
            Cylinder(r, new Vector3(0f, 3.0f, 1.0f), 0.012f, 0.6f, steel);
            Part(r, new Vector3(0f, 2.55f, 1.0f), Lathe("Lantern", 8, (0.13f, 0f), (0.13f, 0.03f), (0.02f, 0.03f), (0.02f, 0.26f), (0.15f, 0.26f), (0.02f, 0.38f)), steel);
            Sphere(r, new Vector3(0f, 2.67f, 1.0f), 0.13f, bulb);
            Sign(r, "LUGGAGE VAN — STAFF ONLY", new Vector3(0f, 2.92f, 4.44f), 0f, 2.5f, 0.22f, new Color(0.06f, 0.10f, 0.20f), new Color(1f, 0.82f, 0.42f));
            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(0.8f, 0.01f, -0.7f), -18f);

            // Clues
            var box = Clue(r, "Clue_CourierCase", new Vector3(0.52f, 0.895f, 0.98f), -10f, "ev_fingerprint_beaker", new Vector3(0.48f, 0.38f, 0.40f));
            Box(box, new Vector3(0f, 0.045f, 0f), new Vector3(0.40f, 0.09f, 0.28f), aluminium);
            Box(box, new Vector3(0f, 0.092f, 0f), new Vector3(0.36f, 0.006f, 0.24f), foam);
            Box(box, new Vector3(0f, 0.215f, 0.165f), new Vector3(0.40f, 0.27f, 0.04f), aluminium, new Vector3(16f, 0f, 0f));
            Box(box, new Vector3(0f, 0.215f, 0.143f), new Vector3(0.36f, 0.23f, 0.01f), foam, new Vector3(16f, 0f, 0f));
            for (int i = 0; i < 6; i++) Box(box, new Vector3(-0.11f + i % 3 * 0.11f, 0.097f, -0.055f + i / 3 * 0.11f), new Vector3(0.06f, 0.004f, 0.06f), navy, new Vector3(0f, 45f, 0f));
            foreach (int s in new[] { -1, 1 }) Box(box, new Vector3(s * 0.12f, 0.06f, -0.145f), new Vector3(0.05f, 0.03f, 0.012f), brass);
            ThermalClue(r, new Vector3(-0.55f, 0.895f, 0.95f));

            Spot(r, "Van_Key", new Vector3(0f, 3.2f, 0.9f), new Vector3(90f, 0f, 0f), new Color(1f, 0.86f, 0.62f), 9f, 9f, 118f, true);
            Fill(r, "Van_FrontFill", new Vector3(0f, 2.4f, -1.8f), new Color(0.90f, 0.94f, 1f), 5f, 11f);
            Fill(r, "Van_RackGlow", new Vector3(0f, 2.0f, 2.8f), new Color(1f, 0.78f, 0.50f), 4f, 6.5f);
            return Finish(r);
        }

        private static GameObject BuildGuardsCabin(Transform root)
        {
            var wall = Mat("Cabin_Wall", 0.44f, 0.46f, 0.40f);
            var panel = Mat("Train_Panel", 0.32f, 0.16f, 0.08f, 0f, 0.5f);
            var panelDark = Mat("Train_PanelDark", 0.17f, 0.08f, 0.04f, 0f, 0.5f);
            var brass = Mat("Gold", 0.85f, 0.62f, 0.24f, 0.75f, 0.6f);
            var steel = Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f);
            var navy = Mat("Luggage_Navy", 0.08f, 0.14f, 0.28f, 0f, 0.35f);
            var linen = Mat("OffWhite", 0.78f, 0.77f, 0.72f);
            var blanket = Mat("Luggage_Red", 0.44f, 0.08f, 0.08f, 0f, 0.4f);
            var lever = Mat("LeverRed", 0.75f, 0.05f, 0.04f, 0f, 0.6f);
            var salt = Mat("SaltCrystal", 0.86f, 0.90f, 0.94f, 0f, 0.7f);

            Transform r = Room(root, "Loc_Train_GuardsCabin", new Color(1f, 0.82f, 0.62f), PBRSurfaceKind.WoodCorkboard, wall, wall);
            WallBand(r, 0.55f, 1.10f, 0.06f, panel);
            WallBand(r, 1.12f, 0.05f, 0.09f, brass);
            TrainRibs(r, panelDark);
            foreach (float z in new[] { -1.3f, 0.7f }) foreach (int s in new[] { -1, 1 }) SnowWindow(r, s, z, panelDark, brass, navy);

            // Bunk bed
            foreach (float y in new[] { 0.42f, 1.55f })
            {
                Box(r, new Vector3(-3.0f, y, 3.85f), new Vector3(2.6f, 0.10f, 1.2f), panelDark);
                Box(r, new Vector3(-3.0f, y + 0.12f, 3.85f), new Vector3(2.5f, 0.15f, 1.1f), linen);
                Box(r, new Vector3(-2.6f, y + 0.20f, 3.85f), new Vector3(1.7f, 0.06f, 1.14f), blanket);
                Box(r, new Vector3(-3.95f, y + 0.25f, 3.85f), new Vector3(0.45f, 0.12f, 0.75f), linen);
            }
            foreach (float x in new[] { -4.28f, -1.72f }) Box(r, new Vector3(x, 1.0f, 3.27f), new Vector3(0.08f, 2.0f, 0.08f), panelDark);
            for (int i = 0; i < 4; i++) Box(r, new Vector3(-1.95f, 0.45f + i * 0.32f, 3.22f), new Vector3(0.42f, 0.04f, 0.04f), brass);

            // Brake levers and gauges
            Box(r, new Vector3(2.7f, 1.0f, 4.35f), new Vector3(2.4f, 1.9f, 0.35f), steel);
            for (int i = 0; i < 4; i++)
            {
                float x = 1.85f + i * 0.56f;
                Cylinder(r, new Vector3(x, 1.62f, 4.15f), 0.17f, 0.05f, brass, new Vector3(90f, 0f, 0f));
                Cylinder(r, new Vector3(x, 1.62f, 4.12f), 0.145f, 0.02f, linen, new Vector3(90f, 0f, 0f));
                Box(r, new Vector3(x + 0.03f, 1.65f, 4.105f), new Vector3(0.012f, 0.12f, 0.008f), lever, new Vector3(0f, 0f, -50f + i * 34f));
                Cylinder(r, new Vector3(x, 0.95f, 4.0f), 0.022f, 0.62f, steel, new Vector3(-20f + i * 9f, 0f, 0f));
                Sphere(r, new Vector3(x, 1.27f, 3.89f + i * 0.045f), 0.09f, i == 2 ? brass : lever);
            }
            Sign(r, "TRAIN MANAGER  G. LINDQVIST", new Vector3(2.7f, 2.28f, 4.40f), 0f, 2.2f, 0.20f, new Color(0.06f, 0.10f, 0.20f), new Color(1f, 0.82f, 0.42f));
            Sign(r, "GUARD'S CABIN", new Vector3(0f, 2.98f, 4.44f), 0f, 1.6f, 0.24f, new Color(0.14f, 0.05f, 0.03f), new Color(1f, 0.82f, 0.42f));

            // Coat hooks and sack of de-icing salt
            Box(r, new Vector3(4.45f, 1.95f, 2.6f), new Vector3(0.06f, 0.12f, 1.5f), panelDark);
            Box(r, new Vector3(4.32f, 1.42f, 2.3f), new Vector3(0.16f, 0.95f, 0.46f), navy);
            Box(r, new Vector3(4.32f, 1.50f, 2.95f), new Vector3(0.14f, 0.80f, 0.40f), Mat("Museum_Velvet", 0.44f, 0.04f, 0.10f, 0f, 0.1f));
            var sack = Group(r, "SaltSack", new Vector3(2.75f, 0f, 2.1f), -20f);
            Part(sack, Vector3.zero, Lathe("Sack", 14, (0f, 0f), (0.24f, 0.02f), (0.28f, 0.22f), (0.22f, 0.44f), (0.08f, 0.54f), (0.12f, 0.62f), (0f, 0.60f)), Mat("Burlap", 0.58f, 0.46f, 0.28f), 1.15f);
            Sign(sack, "DE-ICING\nSALT", new Vector3(0f, 0.29f, -0.335f), 0f, 0.32f, 0.20f, new Color(0.82f, 0.80f, 0.72f), new Color(0.10f, 0.14f, 0.30f));
            Crystals(sack, new Vector3(-0.34f, 0f, -0.25f), salt, 1.4f);

            // Desk
            Box(r, new Vector3(0f, 0.86f, 1.2f), new Vector3(2.2f, 0.07f, 0.95f), panel);
            foreach (float x in new[] { -0.85f, 0.85f }) Box(r, new Vector3(x, 0.42f, 1.2f), new Vector3(0.40f, 0.82f, 0.85f), panelDark);
            foreach (float x in new[] { -0.85f, 0.85f }) foreach (float y in new[] { 0.22f, 0.48f, 0.72f }) Box(r, new Vector3(x, y, 0.765f), new Vector3(0.12f, 0.025f, 0.02f), brass);
            Box(r, new Vector3(0.45f, 0.905f, 1.05f), new Vector3(0.40f, 0.02f, 0.28f), linen, new Vector3(0f, 10f, 0f));
            Cylinder(r, new Vector3(0.68f, 0.93f, 1.02f), 0.008f, 0.20f, brass, new Vector3(90f, 30f, 0f));
            Part(r, new Vector3(0.90f, 0.895f, 1.42f), Lathe("TableLampFoot", 14, (0.06f, 0f), (0.05f, 0.015f), (0.012f, 0.03f), (0.012f, 0.20f), (0f, 0.20f)), brass);
            Part(r, new Vector3(0.90f, 1.06f, 1.42f), Lathe("TableLampShade", 16, (0.11f, 0f), (0.06f, 0.12f), (0f, 0.125f)), Glow("WarmBulb", 1f, 0.80f, 0.45f, 2.2f));

            // Clues
            Box(r, new Vector3(-0.42f, 1.0f, 1.20f), new Vector3(0.22f, 0.22f, 0.14f), steel);
            TerminalClue(r, new Vector3(-0.42f, 1.20f, 1.08f), "MASTER KEY\nG. LINDQVIST\n19:24 LUGGAGE VAN", new Color(1f, 0.80f, 0.40f), 1.25f);
            var boots = Clue(r, "Clue_SnowBoots", new Vector3(-1.75f, 0f, 1.75f), 18f, "ev_dock_boots", new Vector3(0.60f, 0.50f, 0.55f));
            foreach (int s in new[] { -1, 1 }) Boot(boots, new Vector3(s * 0.12f, 0f, s * 0.03f), s * -6f);
            Crystals(boots, new Vector3(0f, 0f, -0.27f), salt, 1.1f);

            Spot(r, "Cabin_Key", new Vector3(0f, 3.2f, 0.9f), new Vector3(90f, 0f, 0f), new Color(1f, 0.86f, 0.62f), 8.5f, 9f, 118f, true);
            Fill(r, "Cabin_FrontFill", new Vector3(0f, 2.4f, -1.8f), new Color(1f, 0.90f, 0.76f), 5f, 11f);
            Fill(r, "Cabin_BackFill", new Vector3(0.4f, 2.2f, 2.9f), new Color(1f, 0.80f, 0.56f), 3.5f, 6f);
            return Finish(r);
        }

        // ------------------------------------------------------------------ CASE 06

        private static GameObject BuildDressingRoom(Transform root)
        {
            var wall = Mat("Pavilion_Wall", 0.44f, 0.46f, 0.48f);
            var blue = Mat("Team_Blue", 0.05f, 0.18f, 0.44f, 0f, 0.35f);
            var orange = Mat("Team_Orange", 0.80f, 0.36f, 0.06f, 0f, 0.35f);
            var wood = Mat("Willow", 0.66f, 0.50f, 0.30f, 0f, 0.3f);
            var steel = Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f);
            var white = Mat("OffWhite", 0.78f, 0.77f, 0.72f);
            var ball = Mat("CricketBall", 0.52f, 0.05f, 0.05f, 0f, 0.6f);
            var gold = Mat("Gold", 0.85f, 0.62f, 0.24f, 0.75f, 0.6f);
            var black = Mat("HazardBlack", 0.05f, 0.05f, 0.06f);

            Transform r = Room(root, "Loc_Stadium_DressingRoom", new Color(0.80f, 0.78f, 0.74f), PBRSurfaceKind.LabTiles, wall, Mat("Pavilion_Ceiling", 0.42f, 0.42f, 0.42f));
            WallBand(r, 0.35f, 0.70f, 0.05f, blue);
            WallBand(r, 0.74f, 0.07f, 0.06f, orange);

            // Open lockers with shirts along the back wall
            for (int i = 0; i < 7; i++)
            {
                float x = -3.6f + i * 1.2f;
                Box(r, new Vector3(x - 0.58f, 1.2f, 4.25f), new Vector3(0.05f, 2.4f, 0.62f), wood);
                Box(r, new Vector3(x, 2.05f, 4.25f), new Vector3(1.12f, 0.05f, 0.62f), wood);
                if (i == 3) continue; // the trophy stands here
                Shirt(r, new Vector3(x, 1.45f, 4.30f), 0f, i % 2 == 0 ? blue : white, orange, (7 + i * 11).ToString());
                Sphere(r, new Vector3(x, 2.21f, 4.22f), 1f, blue).localScale = new Vector3(0.28f, 0.24f, 0.32f);
                Box(r, new Vector3(x, 2.15f, 4.04f), new Vector3(0.24f, 0.02f, 0.12f), blue);
            }
            Box(r, new Vector3(0f, 1.2f, 4.52f), new Vector3(8.4f, 2.4f, 0.05f), wood);
            foreach (float x in new[] { -2.55f, 2.55f })
            {
                Box(r, new Vector3(x, 0.46f, 3.65f), new Vector3(3.3f, 0.07f, 0.50f), wood);
                foreach (float d in new[] { -1.4f, 0f, 1.4f }) Box(r, new Vector3(x + d, 0.21f, 3.65f), new Vector3(0.06f, 0.42f, 0.42f), steel);
            }

            // The trophy
            Box(r, new Vector3(0f, 0.55f, 4.1f), new Vector3(0.50f, 1.1f, 0.45f), blue);
            Part(r, new Vector3(0f, 1.10f, 4.1f), Lathe("CricketTrophy", 22, (0.13f, 0f), (0.13f, 0.06f), (0.04f, 0.10f), (0.03f, 0.22f), (0.12f, 0.34f), (0.17f, 0.52f), (0.18f, 0.60f), (0.16f, 0.60f), (0.10f, 0.36f), (0f, 0.30f)), gold);
            foreach (int s in new[] { -1, 1 }) Part(r, new Vector3(s * 0.18f, 1.52f, 4.1f), Lathe("TrophyHandle", 16, (0.06f, -0.01f), (0.08f, -0.01f), (0.08f, 0.01f), (0.06f, 0.01f), (0.06f, -0.01f)), gold, 1f, new Vector3(90f, 0f, 0f));
            Sign(r, "THE CRICKET FINAL", new Vector3(0f, 2.85f, 4.50f), 0f, 2.6f, 0.30f, new Color(0.03f, 0.10f, 0.26f), new Color(1f, 0.66f, 0.24f));

            // Tactics board, bats against the wall, ice box
            Box(r, new Vector3(-4.5f, 1.75f, 1.6f), new Vector3(0.06f, 1.3f, 2.0f), white);
            Cylinder(r, new Vector3(-4.46f, 1.75f, 1.6f), 0.50f, 0.01f, Mat("Pitch_Green", 0.16f, 0.42f, 0.14f), new Vector3(0f, 0f, 90f));
            Box(r, new Vector3(-4.45f, 1.75f, 1.6f), new Vector3(0.012f, 0.42f, 0.10f), wood);
            for (int i = 0; i < 8; i++) Sphere(r, new Vector3(-4.44f, 1.75f + Mathf.Sin(i * 0.8f) * 0.36f, 1.6f + Mathf.Cos(i * 0.8f) * 0.36f), 0.05f, i % 2 == 0 ? blue : orange);
            for (int i = 0; i < 4; i++) Bat(r, new Vector3(4.25f, 0f, 0.9f + i * 0.34f), new Vector3(0f, 90f, 0f), 12f, wood, i % 2 == 0 ? blue : orange);
            Box(r, new Vector3(3.8f, 0.25f, 2.7f), new Vector3(0.60f, 0.50f, 0.90f), blue);
            Box(r, new Vector3(3.8f, 0.53f, 2.7f), new Vector3(0.63f, 0.08f, 0.93f), white);

            // Team table
            Box(r, new Vector3(0f, 0.82f, 1.2f), new Vector3(2.2f, 0.06f, 0.95f), wood);
            foreach (float x in new[] { -0.95f, 0.95f }) foreach (float z in new[] { 0.82f, 1.58f }) Box(r, new Vector3(x, 0.40f, z), new Vector3(0.06f, 0.80f, 0.06f), steel);
            var bottle = Lathe("SportsBottle", 14, (0f, 0f), (0.038f, 0f), (0.040f, 0.15f), (0.022f, 0.18f), (0.018f, 0.21f), (0f, 0.21f));
            for (int i = 0; i < 4; i++) Part(r, new Vector3(-0.75f + i * 0.14f, 0.85f, 1.48f + i % 2 * 0.07f), bottle, i % 2 == 0 ? orange : blue);
            Sphere(r, new Vector3(0.75f, 0.886f, 1.45f), 0.072f, ball);
            Sphere(r, new Vector3(0.62f, 0.886f, 1.52f), 0.072f, ball);

            // Spilled kit bag
            var bag = Group(r, "KitBag", new Vector3(1.75f, 0f, 1.1f), -35f);
            Cylinder(bag, new Vector3(0f, 0.18f, 0f), 0.19f, 0.95f, blue, new Vector3(0f, 0f, 90f));
            foreach (float x in new[] { -0.22f, 0.22f }) Cylinder(bag, new Vector3(x, 0.18f, 0f), 0.196f, 0.05f, orange, new Vector3(0f, 0f, 90f));
            Bat(r, new Vector3(1.05f, 0.05f, 0.25f), new Vector3(90f, 55f, 0f), 0f, wood, blue);
            Sphere(r, new Vector3(1.45f, 0.036f, 0.35f), 0.072f, ball);

            // Clues
            var card = Clue(r, "Clue_CueCard", new Vector3(-0.50f, 0.85f, 0.92f), 10f, "ev_ransom_note", new Vector3(0.38f, 0.14f, 0.30f));
            Box(card, new Vector3(0f, 0.008f, 0f), new Vector3(0.30f, 0.008f, 0.20f), Mat("Cream", 0.80f, 0.74f, 0.62f));
            Box(card, new Vector3(0f, 0.0135f, 0.075f), new Vector3(0.30f, 0.003f, 0.035f), Mat("LeverRed", 0.75f, 0.05f, 0.04f, 0f, 0.6f));
            for (int i = 0; i < 3; i++) Box(card, new Vector3(-0.01f, 0.0135f, 0.030f - i * 0.04f), new Vector3(0.24f - i % 2 * 0.05f, 0.002f, 0.014f), black);

            var salt = Clue(r, "Clue_CopperSulfate", new Vector3(0.52f, 0.85f, 0.92f), 0f, "ev_copper_powder", new Vector3(0.40f, 0.18f, 0.32f));
            Part(salt, Vector3.zero, Lathe("Plate", 18, (0.07f, 0f), (0.13f, 0.015f), (0.12f, 0.018f), (0f, 0.010f)), white, 1.1f);
            Crystals(salt, new Vector3(0f, 0.012f, 0f), Mat("CopperSulfate", 0.05f, 0.42f, 0.62f, 0f, 0.75f), 1f);

            var whistle = Clue(r, "Clue_UmpireWhistle", new Vector3(0.02f, 0.85f, 0.90f), -14f, "ev_dna_swab", new Vector3(0.36f, 0.16f, 0.28f));
            Cylinder(whistle, new Vector3(0.05f, 0.028f, 0f), 0.026f, 0.030f, gold, new Vector3(90f, 0f, 0f));
            Box(whistle, new Vector3(0.10f, 0.044f, 0f), new Vector3(0.07f, 0.020f, 0.028f), gold);
            for (int i = 0; i < 7; i++) Cylinder(whistle, new Vector3(0.01f - i * 0.026f, 0.006f, Mathf.Sin(i * 1.1f) * 0.045f), 0.005f, 0.045f, black, new Vector3(90f, 58f * (i % 2 == 0 ? 1 : -1), 0f));

            LuminolTrail(r, new Vector3(1.35f, 0.015f, -0.15f), -30f);
            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(-0.9f, 0.01f, -0.7f), 24f);

            Spot(r, "Dressing_Key", new Vector3(0f, 3.4f, 0.9f), new Vector3(90f, 0f, 0f), new Color(0.98f, 0.98f, 0.94f), 7.5f, 9f, 118f, true);
            Fill(r, "Dressing_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(0.94f, 0.97f, 1f), 5f, 11f);
            Fill(r, "Dressing_TrophyGlow", new Vector3(0f, 2.4f, 3.1f), new Color(1f, 0.84f, 0.58f), 3.5f, 6.5f);
            return Finish(r);
        }

        private static GameObject BuildGroundsStore(Transform root)
        {
            var wall = Mat("Store_Block", 0.38f, 0.38f, 0.34f);
            var joint = Mat("Store_Joint", 0.26f, 0.26f, 0.23f);
            var green = Mat("Store_Green", 0.09f, 0.28f, 0.13f, 0f, 0.3f);
            var steel = Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f);
            var wood = Mat("Cellar_Oak", 0.40f, 0.23f, 0.11f, 0f, 0.3f);
            var red = Mat("Mower_Red", 0.58f, 0.07f, 0.05f, 0.1f, 0.6f);
            var rubber = Mat("BootSole", 0.05f, 0.05f, 0.05f);
            var burlap = Mat("Burlap", 0.58f, 0.46f, 0.28f);
            var yellow = Mat("HazardYellow", 0.90f, 0.66f, 0.06f);
            var titanium = Mat("Titanium", 0.70f, 0.72f, 0.76f, 0.6f, 0.65f);
            var copper = Mat("CopperSulfate", 0.05f, 0.42f, 0.62f, 0f, 0.75f);

            Transform r = Room(root, "Loc_Stadium_GroundsStore", new Color(0.74f, 0.68f, 0.58f), PBRSurfaceKind.LabTiles, wall, Mat("Store_Ceiling", 0.28f, 0.28f, 0.26f));
            for (int i = 0; i < 7; i++) WallBand(r, 0.45f + i * 0.45f, 0.02f, 0.02f, joint);

            // Tool wall
            Box(r, new Vector3(-2.4f, 1.75f, 4.52f), new Vector3(3.4f, 1.9f, 0.05f), green);
            for (int i = 0; i < 6; i++)
            {
                float x = -3.75f + i * 0.54f;
                Cylinder(r, new Vector3(x, 1.75f, 4.42f), 0.018f, 1.55f, wood);
                if (i % 3 == 0) Box(r, new Vector3(x, 0.98f, 4.40f), new Vector3(0.22f, 0.30f, 0.03f), steel);
                else if (i % 3 == 1)
                {
                    Box(r, new Vector3(x, 0.98f, 4.40f), new Vector3(0.40f, 0.03f, 0.03f), steel);
                    for (int t = 0; t < 6; t++) Box(r, new Vector3(x - 0.17f + t * 0.068f, 0.92f, 4.40f), new Vector3(0.012f, 0.11f, 0.012f), steel);
                }
                else Box(r, new Vector3(x, 0.96f, 4.40f), new Vector3(0.34f, 0.16f, 0.06f), yellow);
            }

            // Shelves with seed bags and drums of fungicide
            foreach (float y in new[] { 0.35f, 1.05f, 1.75f }) Box(r, new Vector3(2.4f, y, 4.2f), new Vector3(3.2f, 0.05f, 0.65f), steel);
            foreach (float x in new[] { 0.82f, 3.98f }) Box(r, new Vector3(x, 1.15f, 4.2f), new Vector3(0.06f, 2.3f, 0.65f), steel);
            for (int i = 0; i < 5; i++) SeedBag(r, new Vector3(1.15f + i * 0.62f, 0.375f, 4.15f), i % 2 == 0 ? burlap : green, i % 2 == 0 ? "GRASS\nSEED" : "LAWN\nFEED");
            var tin = Lathe("ChemTin", 16, (0f, 0f), (0.14f, 0f), (0.14f, 0.30f), (0.12f, 0.32f), (0f, 0.32f));
            for (int i = 0; i < 6; i++) Part(r, new Vector3(1.2f + i * 0.48f, 1.075f, 4.15f), tin, i % 3 == 0 ? copper : (i % 3 == 1 ? yellow : red));
            for (int i = 0; i < 5; i++) Part(r, new Vector3(1.3f + i * 0.55f, 1.775f, 4.15f), tin, i % 2 == 0 ? green : burlap, 0.85f);
            Sign(r, "FUNGICIDE — COPPER SULFATE", new Vector3(2.4f, 1.42f, 3.86f), 0f, 1.6f, 0.13f, new Color(0.85f, 0.62f, 0.05f), new Color(0.05f, 0.05f, 0.05f));

            // Pitch roller and mower
            var roller = Group(r, "PitchRoller", new Vector3(-3.3f, 0f, 2.5f), 28f);
            Cylinder(roller, new Vector3(0f, 0.38f, 0f), 0.38f, 1.05f, steel, new Vector3(0f, 0f, 90f));
            foreach (int s in new[] { -1, 1 }) Box(roller, new Vector3(s * 0.57f, 0.62f, -0.30f), new Vector3(0.04f, 0.05f, 0.80f), green, new Vector3(35f, 0f, 0f));
            Box(roller, new Vector3(0f, 0.86f, -0.64f), new Vector3(1.18f, 0.05f, 0.05f), green);
            var mower = Group(r, "Mower", new Vector3(3.45f, 0f, 1.6f), -40f);
            Box(mower, new Vector3(0f, 0.26f, 0f), new Vector3(0.62f, 0.20f, 0.75f), red);
            Cylinder(mower, new Vector3(0f, 0.44f, 0.05f), 0.15f, 0.18f, steel);
            foreach (float x in new[] { -0.34f, 0.34f }) foreach (float z in new[] { -0.28f, 0.28f }) Cylinder(mower, new Vector3(x, 0.14f, z), 0.14f, 0.07f, rubber, new Vector3(0f, 0f, 90f));
            foreach (float x in new[] { -0.24f, 0.24f }) Cylinder(mower, new Vector3(x, 0.68f, -0.62f), 0.015f, 1.0f, steel, new Vector3(-46f, 0f, 0f));
            Cylinder(mower, new Vector3(0f, 1.02f, -0.98f), 0.02f, 0.52f, rubber, new Vector3(0f, 0f, 90f));

            // Watering can the camera saw
            var can = Group(r, "WateringCan", new Vector3(-1.75f, 0f, 1.5f), 30f);
            Part(can, Vector3.zero, Lathe("WateringCan", 18, (0f, 0f), (0.15f, 0f), (0.15f, 0.26f), (0.13f, 0.28f), (0f, 0.28f)), green);
            Cylinder(can, new Vector3(0.24f, 0.22f, 0f), 0.02f, 0.34f, green, new Vector3(0f, 0f, -55f));
            Part(can, new Vector3(0.37f, 0.31f, 0f), Lathe("CanRose", 12, (0.02f, 0f), (0.055f, 0.05f), (0f, 0.06f)), steel, 1f, new Vector3(0f, 0f, -55f));
            Crystals(can, new Vector3(0.20f, 0f, -0.20f), copper, 1.2f);

            // Potting bench
            Box(r, new Vector3(0f, 0.86f, 1.2f), new Vector3(2.3f, 0.07f, 0.95f), wood);
            foreach (float x in new[] { -1.0f, 1.0f }) foreach (float z in new[] { 0.80f, 1.60f }) Box(r, new Vector3(x, 0.42f, z), new Vector3(0.09f, 0.82f, 0.09f), wood);
            Box(r, new Vector3(0f, 0.28f, 1.2f), new Vector3(2.1f, 0.05f, 0.80f), wood);
            var bucket = Lathe("Bucket", 16, (0f, 0f), (0.12f, 0f), (0.16f, 0.28f), (0.15f, 0.28f), (0.11f, 0.02f), (0f, 0.02f));
            Part(r, new Vector3(-0.5f, 0.305f, 1.2f), bucket, steel);
            Part(r, new Vector3(0.3f, 0.305f, 1.2f), bucket, red);
            Part(r, new Vector3(0f, 0.895f, 1.45f), Lathe("ClayPot", 14, (0f, 0f), (0.06f, 0f), (0.09f, 0.14f), (0.10f, 0.14f), (0.10f, 0.17f), (0.08f, 0.17f), (0f, 0.12f)), Mat("Museum_Clay", 0.58f, 0.28f, 0.14f));
            for (int i = 0; i < 9; i++) Box(r, new Vector3(Mathf.Sin(i * 0.7f) * 0.04f, 1.11f, 1.45f + Mathf.Cos(i * 0.7f) * 0.04f), new Vector3(0.010f, 0.16f, 0.004f), Mat("Leaf", 0.12f, 0.32f, 0.14f), new Vector3((i % 3 - 1) * 12f, i * 40f, (i % 2 * 2 - 1) * 9f));
            Sign(r, "GROUNDS STORE", new Vector3(0f, 3.12f, 4.50f), 0f, 1.9f, 0.26f, new Color(0.04f, 0.16f, 0.07f), new Color(0.92f, 0.94f, 0.80f));
            Model(r, "Tools_Clues/Clue_ChalkOutline.glb", new Vector3(0.8f, 0.01f, -0.7f), -20f);

            // Clues
            var flask = Clue(r, "Clue_SteelFlask", new Vector3(0.50f, 0.895f, 0.95f), 0f, "ev_fingerprint_beaker", new Vector3(0.26f, 0.38f, 0.26f));
            Part(flask, Vector3.zero, Lathe("SteelFlask", 18, (0f, 0f), (0.052f, 0f), (0.056f, 0.02f), (0.056f, 0.20f), (0.036f, 0.24f), (0f, 0.24f)), titanium);
            Part(flask, new Vector3(0f, 0.235f, 0f), Lathe("FlaskCap", 16, (0.038f, 0f), (0.040f, 0.05f), (0f, 0.055f)), green);
            Part(flask, new Vector3(0f, 0.07f, 0f), Lathe("FlaskBand", 18, (0.057f, 0f), (0.059f, 0.01f), (0.057f, 0.03f)), copper);
            ThermalClue(r, new Vector3(-0.55f, 0.895f, 0.95f));

            Spot(r, "Store_Key", new Vector3(0f, 3.4f, 0.9f), new Vector3(90f, 0f, 0f), new Color(1f, 0.92f, 0.74f), 9f, 9f, 118f, true);
            Fill(r, "Store_FrontFill", new Vector3(0f, 2.5f, -1.8f), new Color(1f, 0.94f, 0.82f), 5.5f, 11f);
            Fill(r, "Store_BackFill", new Vector3(0f, 2.3f, 2.9f), new Color(0.90f, 1f, 0.82f), 3.5f, 6.5f);
            return Finish(r);
        }

        private static GameObject BuildPlayersTunnel(Transform root)
        {
            var concrete = Mat("Bay_Concrete", 0.36f, 0.37f, 0.36f);
            var concreteDark = Mat("Bay_ConcreteDark", 0.20f, 0.21f, 0.21f);
            var blue = Mat("Team_Blue", 0.05f, 0.18f, 0.44f, 0f, 0.35f);
            var orange = Mat("Team_Orange", 0.80f, 0.36f, 0.06f, 0f, 0.35f);
            var steel = Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f);
            var white = Mat("OffWhite", 0.78f, 0.77f, 0.72f);
            var copper = Mat("CopperSulfate", 0.05f, 0.42f, 0.62f, 0f, 0.75f);
            var flood = Glow("Floodlight", 0.90f, 0.96f, 1f, 2.4f);

            Transform r = Room(root, "Loc_Stadium_PlayersTunnel", new Color(0.62f, 0.62f, 0.62f), PBRSurfaceKind.LabTiles, concrete, concreteDark);
            WallBand(r, 0.90f, 0.22f, 0.04f, blue);
            WallBand(r, 1.08f, 0.08f, 0.05f, orange);
            foreach (float z in new[] { -2.8f, -0.4f, 2.0f }) NoShadow(Box(r, new Vector3(0f, 3.45f, z), new Vector3(9.2f, 0.25f, 0.40f), concreteDark));

            // The mouth of the tunnel: the floodlit ground at night
            Box(r, new Vector3(0f, 2.05f, 4.57f), new Vector3(5.0f, 1.9f, 0.03f), Glow("Stadium_Night", 0.03f, 0.06f, 0.16f, 0.6f));
            Box(r, new Vector3(0f, 0.55f, 4.56f), new Vector3(5.0f, 1.1f, 0.03f), Glow("Stadium_Grass", 0.07f, 0.30f, 0.07f, 0.7f));
            Box(r, new Vector3(0f, 0.52f, 4.54f), new Vector3(0.55f, 1.0f, 0.02f), Glow("Stadium_Pitch", 0.46f, 0.36f, 0.18f, 0.5f));
            for (int i = 0; i < 7; i++) Sphere(r, new Vector3((i % 3 - 1) * 0.15f + 0.05f, 0.30f + i * 0.09f, 4.52f), 0.08f, copper);
            Box(r, new Vector3(0f, 1.28f, 4.55f), new Vector3(5.0f, 0.34f, 0.02f), concreteDark);
            var crowd = new List<Matrix4x4>();
            for (int i = 0; i < 120; i++) crowd.Add(Matrix4x4.TRS(new Vector3(-2.42f + i % 40 * 0.124f, 1.17f + i / 40 * 0.10f, 4.535f), Quaternion.identity, new Vector3(0.075f, 0.055f, 0.01f)));
            Part(r, Vector3.zero, Combined("StadiumSeats", CubeMesh, crowd), blue);
            foreach (float x in new[] { -1.9f, 1.9f })
            {
                Box(r, new Vector3(x, 2.05f, 4.53f), new Vector3(0.05f, 1.2f, 0.02f), steel);
                for (int i = 0; i < 8; i++) Sphere(r, new Vector3(x - 0.21f + i % 4 * 0.14f, 2.66f + i / 4 * 0.14f, 4.52f), 0.09f, flood);
            }
            Box(r, new Vector3(0f, 3.12f, 4.40f), new Vector3(5.5f, 0.34f, 0.34f), blue);
            foreach (float x in new[] { -2.62f, 2.62f }) Box(r, new Vector3(x, 1.5f, 4.40f), new Vector3(0.26f, 3.0f, 0.34f), blue);
            Sign(r, "TO THE PITCH — PLAY FAIR", new Vector3(0f, 3.12f, 4.21f), 0f, 3.2f, 0.26f, new Color(0.03f, 0.10f, 0.26f), new Color(1f, 0.70f, 0.28f));

            // Team banners
            for (int s = -1; s <= 1; s += 2)
                foreach (float z in new[] { 0.4f, 2.6f })
                {
                    Box(r, new Vector3(s * 4.53f, 2.1f, z), new Vector3(0.03f, 1.6f, 0.85f), s < 0 ? blue : orange);
                    Box(r, new Vector3(s * 4.51f, 2.1f, z), new Vector3(0.03f, 1.6f, 0.12f), white);
                }

            // Turnstile rail, stumps rack, barriers
            foreach (float x in new[] { -3.3f, 3.3f })
            {
                foreach (float y in new[] { 0.45f, 0.95f }) Cylinder(r, new Vector3(x, y, 2.2f), 0.025f, 2.4f, steel, new Vector3(90f, 0f, 0f));
                foreach (float z in new[] { 1.0f, 2.2f, 3.4f }) Cylinder(r, new Vector3(x, 0.48f, z), 0.025f, 0.96f, steel);
            }
            var stumps = Group(r, "Stumps", new Vector3(2.35f, 0f, 1.8f), -20f);
            Box(stumps, new Vector3(0f, 0.04f, 0f), new Vector3(0.42f, 0.08f, 0.18f), steel);
            for (int i = -1; i <= 1; i++) Cylinder(stumps, new Vector3(i * 0.11f, 0.44f, 0f), 0.019f, 0.74f, Mat("Willow", 0.66f, 0.50f, 0.30f, 0f, 0.3f));
            Box(stumps, new Vector3(0f, 0.825f, 0f), new Vector3(0.24f, 0.022f, 0.022f), orange);

            // Gate desk
            Box(r, new Vector3(0f, 0.86f, 1.2f), new Vector3(2.0f, 0.07f, 0.80f), steel);
            Box(r, new Vector3(0f, 0.42f, 1.25f), new Vector3(1.9f, 0.82f, 0.60f), blue);
            Box(r, new Vector3(0f, 0.62f, 0.94f), new Vector3(1.9f, 0.07f, 0.02f), orange);
            Box(r, new Vector3(0.50f, 0.905f, 1.10f), new Vector3(0.30f, 0.02f, 0.38f), white, new Vector3(0f, -12f, 0f));
            Part(r, new Vector3(0.80f, 0.895f, 1.35f), Lathe("Mug", 14, (0f, 0f), (0.04f, 0f), (0.042f, 0.10f), (0.036f, 0.10f), (0.034f, 0.02f), (0f, 0.02f)), orange);

            // Clues
            Box(r, new Vector3(-0.40f, 1.0f, 1.20f), new Vector3(0.22f, 0.22f, 0.14f), steel);
            TerminalClue(r, new Vector3(-0.40f, 1.20f, 1.08f), "GATE KEY #02\nT. PEREIRA\n20:21 DRESSING ROOM", new Color(0.55f, 1f, 0.72f), 1.25f);
            var boots = Clue(r, "Clue_GroundsBoots", new Vector3(-1.75f, 0f, 1.65f), 20f, "ev_dock_boots", new Vector3(0.60f, 0.50f, 0.55f));
            foreach (int s in new[] { -1, 1 }) Boot(boots, new Vector3(s * 0.12f, 0f, s * 0.03f), s * -6f, copper);
            Crystals(boots, new Vector3(0f, 0f, -0.27f), copper, 1.1f);

            Spot(r, "Tunnel_Key", new Vector3(0f, 3.3f, 0.9f), new Vector3(90f, 0f, 0f), new Color(0.94f, 0.97f, 1f), 9f, 9f, 118f, true);
            Fill(r, "Tunnel_FrontFill", new Vector3(0f, 2.4f, -1.8f), new Color(0.90f, 0.95f, 1f), 5.5f, 11f);
            Fill(r, "Tunnel_FloodGlow", new Vector3(0f, 2.2f, 3.2f), new Color(0.80f, 0.94f, 1f), 4f, 6.5f);
            return Finish(r);
        }

        // ------------------------------------------------------------------ CASE 01: walls and props for the two bare rooms

        private const string DressingName = "RoomDressing";

        /// <summary>Case 01's rooms keep their own clues and lights; this only adds what stands around them.</summary>
        private static void DressCase01(GameStateManager gsm)
        {
            if (gsm.vaultLocationRoot != null) DressColdVault(NewDressing(gsm.vaultLocationRoot.transform));
            if (gsm.dockLocationRoot != null) DressLoadingDock(NewDressing(gsm.dockLocationRoot.transform));
        }

        private static Transform NewDressing(Transform room)
        {
            var old = room.Find(DressingName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            return Group(room, DressingName, Vector3.zero, 0f);
        }

        private static void Shell(Transform r, Material floor, Material wall, Material ceiling)
        {
            NoShadow(Box(r, new Vector3(0f, -0.06f, 0f), new Vector3(Half * 2f, 0.1f, Half * 2f), floor)); // just below the old, smaller floor
            NoShadow(Box(r, new Vector3(0f, Height + 0.05f, 0f), new Vector3(Half * 2f, 0.1f, Half * 2f), ceiling));
            foreach (int s in new[] { -1, 1 })
            {
                NoShadow(Box(r, new Vector3(0f, Height / 2f, s * (Half + 0.05f)), new Vector3(Half * 2f, Height, 0.1f), wall));
                NoShadow(Box(r, new Vector3(s * (Half + 0.05f), Height / 2f, 0f), new Vector3(0.1f, Height, Half * 2f), wall));
            }
        }

        private static void DressColdVault(Transform r)
        {
            var ice = Mat("Cryo_Wall", 0.56f, 0.68f, 0.76f, 0.1f, 0.6f);
            var trim = Mat("Cryo_Trim", 0.20f, 0.32f, 0.42f, 0.3f, 0.5f);
            var steel = Mat("Vault_Steel", 0.48f, 0.52f, 0.57f, 0.65f, 0.5f);
            var frost = Mat("Frost", 0.86f, 0.94f, 0.98f, 0f, 0.3f);
            var cyan = Glow("CyanStrip", 0.15f, 0.80f, 1f, 1.6f);
            var samples = new[] { Mat("Sample_Violet", 0.36f, 0.16f, 0.50f, 0f, 0.7f), Mat("Sample_Teal", 0.06f, 0.42f, 0.42f, 0f, 0.7f), Mat("Sample_Amber", 0.66f, 0.36f, 0.06f, 0f, 0.7f) };

            Shell(r, trim, ice, trim);
            PanelSeams(r, trim);
            WallBand(r, 0.12f, 0.24f, 0.08f, trim);
            WallBand(r, 2.95f, 0.06f, 0.06f, cyan);

            // Sample shelves with vials
            foreach (float x in new[] { -2.6f, 2.6f })
            {
                foreach (float y in new[] { 0.30f, 0.90f, 1.50f, 2.10f }) Box(r, new Vector3(x, y, 4.2f), new Vector3(2.6f, 0.05f, 0.60f), steel);
                foreach (float d in new[] { -1.3f, 1.3f }) Box(r, new Vector3(x + d, 1.2f, 4.2f), new Vector3(0.05f, 2.4f, 0.60f), steel);
            }
            var vial = Lathe("SampleBottle", 12, (0f, 0f), (0.07f, 0f), (0.07f, 0.18f), (0.03f, 0.23f), (0.03f, 0.29f), (0f, 0.29f));
            for (int c = 0; c < 3; c++)
            {
                var copies = new List<Matrix4x4>();
                for (int side = -1; side <= 1; side += 2)
                    for (int shelf = 0; shelf < 4; shelf++)
                        for (int j = 0; j < 11; j++)
                            if ((j / 2 + shelf + (side + 1) / 2) % 3 == c && (j * 5 + shelf) % 8 != 0)
                                copies.Add(Matrix4x4.TRS(new Vector3(side * 2.6f - 1.12f + j * 0.224f, 0.325f + shelf * 0.6f, 4.15f), Quaternion.identity, Vector3.one));
                Part(r, Vector3.zero, Combined($"VaultSamples{c}", vial, copies), samples[c]);
            }

            // Heavy freezer door in the middle of the back wall
            Box(r, new Vector3(0f, 1.25f, 4.50f), new Vector3(1.9f, 2.5f, 0.16f), steel);
            Box(r, new Vector3(0f, 1.25f, 4.40f), new Vector3(1.6f, 2.2f, 0.08f), trim);
            Part(r, new Vector3(0.45f, 1.25f, 4.28f), Lathe("DoorWheel", 24, (0.32f, -0.03f), (0.38f, -0.03f), (0.38f, 0.03f), (0.32f, 0.03f), (0.32f, -0.03f)), steel, 0.7f, new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 3; i++) Box(r, new Vector3(0.45f, 1.25f, 4.28f), new Vector3(0.48f, 0.035f, 0.03f), steel, new Vector3(0f, 0f, i * 60f));
            Sign(r, "COLD STORAGE  -20 C", new Vector3(0f, 2.72f, 4.44f), 0f, 1.8f, 0.26f, new Color(0.02f, 0.10f, 0.16f), new Color(0.45f, 0.92f, 1f));

            // Frost, pipes, gas bottles, chest freezer
            var patch = Lathe("FrostPatch", 14, (0.60f, 0f), (0.45f, 0.012f), (0f, 0.018f));
            var icePatch = Mat("IcePatch", 0.30f, 0.42f, 0.50f, 0f, 0.75f);
            Part(r, new Vector3(2.0f, 0f, 2.6f), patch, icePatch, 0.8f);
            Part(r, new Vector3(-2.9f, 0f, 0.4f), patch, icePatch, 0.6f);
            Part(r, new Vector3(3.0f, 0f, -0.4f), patch, icePatch, 0.7f);
            foreach (float x in new[] { -1.8f, 1.8f }) NoShadow(Cylinder(r, new Vector3(x, 3.3f, 0.2f), 0.06f, 7.2f, steel, new Vector3(90f, 0f, 0f)));
            var gas = Lathe("GasBottle", 16, (0f, 0f), (0.15f, 0f), (0.15f, 1.15f), (0.06f, 1.32f), (0.05f, 1.45f), (0f, 1.45f));
            for (int i = 0; i < 3; i++) Part(r, new Vector3(4.1f, 0f, 1.0f + i * 0.4f), gas, i == 1 ? samples[2] : trim);
            Box(r, new Vector3(-3.95f, 0.45f, 1.6f), new Vector3(0.85f, 0.90f, 1.7f), Mat("Cryo_Wall", 0.56f, 0.68f, 0.76f, 0.1f, 0.6f));
            Box(r, new Vector3(-3.95f, 0.93f, 1.6f), new Vector3(0.90f, 0.07f, 1.75f), trim);
        }

        private static void DressLoadingDock(Transform r)
        {
            var concrete = Mat("Bay_Concrete", 0.36f, 0.37f, 0.36f);
            var concreteDark = Mat("Bay_ConcreteDark", 0.20f, 0.21f, 0.21f);
            var steel = Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f);
            var yellow = Mat("HazardYellow", 0.90f, 0.66f, 0.06f);
            var black = Mat("HazardBlack", 0.05f, 0.05f, 0.06f);
            var pine = Mat("Crate_Pine", 0.52f, 0.36f, 0.19f, 0f, 0.2f);
            var drumBlue = Mat("Drum_Blue", 0.06f, 0.20f, 0.42f, 0.2f, 0.5f);
            var cardboard = Mat("Cardboard", 0.60f, 0.44f, 0.26f, 0f, 0.1f);
            var stencil = new Color(0.12f, 0.06f, 0.03f);

            Shell(r, concreteDark, concrete, concreteDark);
            WallBand(r, 1.0f, 0.12f, 0.03f, yellow);
            RollerDoor(r, new Vector3(-0.2f, 0f, 4.45f), 3.4f, 2.8f, steel, yellow, black);
            Hazard(r, new Vector3(-0.2f, 0.012f, 3.7f), 3.4f, yellow, black, true);
            Sign(r, "LOADING DOCK B", new Vector3(-0.2f, 3.18f, 4.42f), 0f, 2.0f, 0.28f, new Color(0.85f, 0.62f, 0.05f), new Color(0.05f, 0.05f, 0.05f));

            // Chemical drums, crates and boxes
            var drum = Lathe("ChemDrum", 20, (0f, 0f), (0.29f, 0f), (0.30f, 0.02f), (0.285f, 0.05f), (0.285f, 0.29f), (0.30f, 0.31f), (0.285f, 0.33f), (0.285f, 0.57f), (0.30f, 0.59f), (0.285f, 0.61f), (0.285f, 0.86f), (0.30f, 0.88f), (0.27f, 0.88f), (0f, 0.86f));
            foreach (var p in new[] { new Vector3(-3.9f, 0f, 3.8f), new Vector3(-3.2f, 0f, 3.9f), new Vector3(-3.9f, 0f, 3.1f) }) Part(r, p, drum, drumBlue);
            Part(r, new Vector3(-3.25f, 0f, 3.2f), drum, yellow);
            ArtCrate(r, new Vector3(3.4f, 0f, 3.5f), -22f, new Vector3(1.2f, 1.1f, 0.9f), pine, "LAB GLASS\nFRAGILE", stencil);
            ArtCrate(r, new Vector3(3.4f, 1.1f, 3.5f), -8f, new Vector3(0.9f, 0.7f, 0.7f), pine, "THIS SIDE\nUP", stencil);
            foreach (var (p, yaw, s) in new[] { (new Vector3(-3.7f, 0.12f, 1.2f), 8f, 0.62f), (new Vector3(-3.7f, 0.12f, 1.95f), -6f, 0.55f), (new Vector3(-3.7f, 0.70f, 1.5f), 14f, 0.50f) })
            {
                Box(r, p + Vector3.up * s * 0.42f, new Vector3(s * 1.15f, s * 0.84f, s), cardboard, new Vector3(0f, yaw, 0f));
                Box(r, p + Vector3.up * (s * 0.84f + 0.002f), new Vector3(s * 1.16f, 0.006f, 0.07f), pine, new Vector3(0f, yaw, 0f));
            }
            for (int i = 0; i < 4; i++) Box(r, new Vector3(-3.7f, 0.10f, 0.95f + i * 0.36f), new Vector3(1.0f, 0.03f, 0.20f), pine);
            foreach (float x in new[] { -4.1f, -3.3f }) Box(r, new Vector3(x, 0.05f, 1.5f), new Vector3(0.10f, 0.09f, 1.4f), pine);

            // Hand truck, cones, wheel stops
            var truck = Group(r, "HandTruck", new Vector3(3.7f, 0f, 1.4f), 70f);
            foreach (int s in new[] { -1, 1 })
            {
                Box(truck, new Vector3(s * 0.20f, 0.72f, 0f), new Vector3(0.035f, 1.35f, 0.035f), yellow, new Vector3(-12f, 0f, 0f));
                Cylinder(truck, new Vector3(s * 0.27f, 0.12f, 0.10f), 0.12f, 0.06f, black, new Vector3(0f, 0f, 90f));
            }
            for (int i = 0; i < 4; i++) Box(truck, new Vector3(0f, 0.32f + i * 0.30f, 0.085f - i * 0.063f), new Vector3(0.40f, 0.03f, 0.03f), yellow);
            Box(truck, new Vector3(0f, 0.03f, 0.27f), new Vector3(0.42f, 0.02f, 0.26f), steel);
            var cone = Lathe("TrafficCone", 16, (0.20f, 0f), (0.20f, 0.03f), (0.14f, 0.03f), (0.03f, 0.52f), (0f, 0.52f));
            var orange = Mat("ConeOrange", 0.90f, 0.30f, 0.05f);
            foreach (var p in new[] { new Vector3(-2.2f, 0f, 3.1f), new Vector3(2.0f, 0f, 3.5f) }) Part(r, p, cone, orange);
            foreach (float y in new[] { 3.15f, 3.35f }) Cylinder(r, new Vector3(4.35f, y, 0f), 0.07f, 9f, steel, new Vector3(90f, 0f, 0f));
        }

        // ------------------------------------------------------------------ Props of these rooms

        private static Material[] Pigments() => new[]
        {
            Mat("Pigment_Ultramarine", 0.07f, 0.12f, 0.50f), Mat("Pigment_Vermilion", 0.68f, 0.12f, 0.06f), Mat("Pigment_Ochre", 0.70f, 0.46f, 0.12f),
            Mat("Pigment_Viridian", 0.06f, 0.34f, 0.26f), Mat("Pigment_Umber", 0.26f, 0.15f, 0.08f)
        };

        /// <summary>A framed landscape. Its front looks along -Z before yaw is applied.</summary>
        private static void Painting(Transform r, Vector3 pos, float yaw, float w, float h, int style)
        {
            var paint = Pigments();
            var gold = Mat("Gold", 0.85f, 0.62f, 0.24f, 0.75f, 0.6f);
            var p = Group(r, "Painting", pos, yaw);
            Box(p, Vector3.zero, new Vector3(w + 0.20f, h + 0.20f, 0.06f), gold);
            Box(p, new Vector3(0f, 0f, -0.032f), new Vector3(w + 0.05f, h + 0.05f, 0.01f), Mat("Museum_Wood", 0.20f, 0.11f, 0.06f, 0f, 0.45f));
            var sky = style == 0 ? paint[0] : (style == 1 ? paint[2] : paint[3]);
            var land = style == 0 ? paint[3] : (style == 1 ? paint[4] : paint[0]);
            Box(p, new Vector3(0f, 0f, -0.040f), new Vector3(w, h, 0.01f), sky);
            Box(p, new Vector3(0f, -h * 0.34f, -0.046f), new Vector3(w, h * 0.32f, 0.01f), land);
            Cylinder(p, new Vector3((style - 1) * w * 0.24f + w * 0.08f, h * 0.16f, -0.046f), Mathf.Min(w, h) * 0.13f, 0.012f, style == 1 ? paint[1] : Mat("Cream", 0.80f, 0.74f, 0.62f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 5; i++)
                Box(p, new Vector3(-w * 0.40f + i * w * 0.2f, -h * 0.13f + i % 2 * h * 0.05f, -0.052f), new Vector3(w * 0.05f, h * (0.20f + i % 3 * 0.07f), 0.01f), i % 2 == 0 ? paint[4] : paint[1]);
        }

        private static void Easel(Transform r, Vector3 pos, float yaw, Material wood)
        {
            var e = Group(r, "Easel", pos, yaw);
            foreach (int s in new[] { -1, 1 }) Box(e, new Vector3(s * 0.32f, 0.95f, 0.05f), new Vector3(0.05f, 1.95f, 0.05f), wood, new Vector3(8f, 0f, s * 6f));
            Box(e, new Vector3(0f, 0.90f, 0.42f), new Vector3(0.05f, 1.9f, 0.05f), wood, new Vector3(-16f, 0f, 0f));
            Box(e, new Vector3(0f, 0.86f, -0.05f), new Vector3(0.95f, 0.05f, 0.12f), wood);
            Painting(e, new Vector3(0f, 1.40f, 0.04f), 0f, 0.95f, 0.78f, 0);
            Box(e, new Vector3(-0.24f, 1.40f, -0.02f), new Vector3(0.45f, 0.76f, 0.012f), Mat("Pigment_Umber", 0.26f, 0.15f, 0.08f)); // still dirty
        }

        private static void ArtCrate(Transform r, Vector3 pos, float yaw, Vector3 size, Material wood, string label, Color ink)
        {
            var dark = Mat("Crate_PineDark", 0.36f, 0.23f, 0.11f, 0f, 0.2f);
            var c = Group(r, "ArtCrate", pos, yaw);
            Box(c, new Vector3(0f, size.y / 2f, 0f), size, wood);
            foreach (int s in new[] { -1, 1 })
            {
                Box(c, new Vector3(0f, size.y / 2f + s * (size.y / 2f - 0.05f), 0f), new Vector3(size.x + 0.04f, 0.10f, size.z + 0.04f), dark);
                Box(c, new Vector3(s * (size.x / 2f - 0.05f), size.y / 2f, 0f), new Vector3(0.10f, size.y - 0.01f, size.z + 0.036f), dark);
            }
            Sign(c, label, new Vector3(0f, size.y / 2f, -size.z / 2f - 0.004f), 0f, size.x * 0.62f, size.y * 0.42f, new Color(0.50f, 0.35f, 0.19f), ink);
        }

        private static void RollerDoor(Transform r, Vector3 pos, float w, float h, Material steel, Material yellow, Material black)
        {
            var d = Group(r, "RollerDoor", pos, 0f);
            var slat = Mat("Door_Slat", 0.40f, 0.43f, 0.45f, 0.4f, 0.45f);
            int n = Mathf.RoundToInt(h / 0.2f);
            var slats = new List<Matrix4x4>();
            for (int i = 0; i < n; i++) slats.Add(Matrix4x4.TRS(new Vector3(0f, (i + 0.5f) * h / n, 0f), Quaternion.identity, new Vector3(w, h / n - 0.025f, 0.07f)));
            Box(d, new Vector3(0f, h / 2f, 0.05f), new Vector3(w, h, 0.03f), steel);
            Part(d, Vector3.zero, Combined($"DoorSlats_{Mathf.RoundToInt(w * 10)}", CubeMesh, slats), slat);
            foreach (int s in new[] { -1, 1 }) Box(d, new Vector3(s * (w / 2f + 0.07f), h / 2f, -0.02f), new Vector3(0.14f, h, 0.18f), yellow);
            Box(d, new Vector3(0f, h + 0.09f, -0.04f), new Vector3(w + 0.28f, 0.22f, 0.28f), steel);
            Box(d, new Vector3(0f, 0.35f, -0.05f), new Vector3(0.34f, 0.05f, 0.05f), black);
        }

        private static void Glove(Transform p, Vector3 pos, float yaw, float side)
        {
            var leather = Mat("GloveLeather", 0.48f, 0.30f, 0.15f, 0f, 0.3f);
            var dust = Mat("WhitePowder", 0.92f, 0.92f, 0.88f, 0f, 0.05f);
            var g = Group(p, "Glove", pos, yaw);
            Sphere(g, Vector3.zero, 1f, leather).localScale = new Vector3(0.105f, 0.045f, 0.12f);
            Box(g, new Vector3(0f, 0f, -0.095f), new Vector3(0.095f, 0.045f, 0.09f), Mat("GloveCuff", 0.26f, 0.16f, 0.09f, 0f, 0.3f));
            for (int i = 0; i < 4; i++) Cylinder(g, new Vector3(-0.036f + i * 0.024f, 0f, 0.085f + (i == 1 || i == 2 ? 0.012f : 0f)), 0.012f, 0.085f, leather, new Vector3(90f, 0f, 0f));
            Cylinder(g, new Vector3(side * 0.062f, 0f, 0.015f), 0.013f, 0.075f, leather, new Vector3(90f, side * 40f, 0f));
            for (int i = 0; i < 6; i++) Box(g, new Vector3(-0.03f + i * 0.012f, 0.0225f, -0.03f + i % 3 * 0.03f), new Vector3(0.010f, 0.003f, 0.010f) * (1f + i % 2), dust, new Vector3(0f, i * 40f, 0f));
        }

        /// <summary>A small pile of angular crystals.</summary>
        private static void Crystals(Transform p, Vector3 pos, Material mat, float scale)
        {
            var copies = new List<Matrix4x4>();
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.39996f, d = 0.018f * Mathf.Sqrt(i);
                float s = 0.026f - i * 0.0006f;
                copies.Add(Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * d, s * 0.4f + (i < 7 ? 0.014f : 0f), Mathf.Sin(a) * d), Quaternion.Euler(i * 37f, i * 71f, i * 53f), new Vector3(s, s * 0.7f, s * 1.2f)));
            }
            Part(p, pos, Combined("CrystalPile", CubeMesh, copies), mat, scale);
        }

        private static void TrainRibs(Transform r, Material mat)
        {
            for (int i = 0; i < 5; i++) NoShadow(Box(r, new Vector3(0f, 3.50f, -3.6f + i * 1.8f), new Vector3(9.2f, 0.14f, 0.16f), mat));
        }

        /// <summary>A carriage window with the snowy night outside, on the left (-1) or right (1) wall.</summary>
        private static void SnowWindow(Transform r, int side, float z, Material frame, Material trim, Material curtain)
        {
            var w = Group(r, "SnowWindow", new Vector3(side * 4.55f, 1.90f, z), side * 90f);
            Box(w, Vector3.zero, new Vector3(1.40f, 1.15f, 0.04f), frame);
            Box(w, new Vector3(0f, 0f, -0.022f), new Vector3(1.22f, 0.98f, 0.02f), Glow("Train_NightSnow", 0.10f, 0.16f, 0.30f, 0.6f));
            Box(w, new Vector3(0f, -0.38f, -0.034f), new Vector3(1.22f, 0.22f, 0.01f), Mat("Frost", 0.86f, 0.94f, 0.98f, 0f, 0.3f));
            var flakes = new List<Matrix4x4>();
            for (int i = 0; i < 26; i++) flakes.Add(Matrix4x4.TRS(new Vector3(-0.57f + i * 0.373f % 1.14f, -0.25f + i * 0.231f % 0.70f, -0.036f), Quaternion.Euler(0f, 0f, i * 20f), new Vector3(0.018f, 0.018f, 0.004f)));
            Part(w, Vector3.zero, Combined("Snowflakes", CubeMesh, flakes), Mat("Frost", 0.86f, 0.94f, 0.98f, 0f, 0.3f));
            Box(w, new Vector3(0f, 0.62f, -0.06f), new Vector3(1.6f, 0.05f, 0.05f), trim);
            foreach (int s in new[] { -1, 1 }) for (int f = 0; f < 2; f++) Cylinder(w, new Vector3(s * (0.60f + f * 0.11f), 0f, -0.07f), 0.06f, 1.24f, curtain);
        }

        private static void Suitcase(Transform r, Vector3 pos, float yaw, Vector3 size, Material body, Material strap, Material metal)
        {
            var c = Group(r, "Suitcase", pos, yaw);
            Box(c, new Vector3(0f, size.y / 2f, 0f), size, body);
            foreach (int s in new[] { -1, 1 })
            {
                Box(c, new Vector3(s * size.x * 0.27f, size.y / 2f, 0f), new Vector3(0.045f, size.y + 0.012f, size.z + 0.012f), strap);
                Box(c, new Vector3(s * size.x * 0.27f, size.y * 0.62f, -size.z / 2f - 0.010f), new Vector3(0.06f, 0.045f, 0.012f), metal);
            }
            Box(c, new Vector3(0f, size.y * 0.72f, -size.z / 2f - 0.018f), new Vector3(0.16f, 0.03f, 0.03f), strap);
        }

        private static void Shirt(Transform r, Vector3 pos, float yaw, Material body, Material trim, string number)
        {
            var s = Group(r, "TeamShirt", pos, yaw);
            Box(s, Vector3.zero, new Vector3(0.46f, 0.66f, 0.07f), body);
            foreach (int d in new[] { -1, 1 }) Box(s, new Vector3(d * 0.29f, 0.20f, 0f), new Vector3(0.22f, 0.20f, 0.065f), body, new Vector3(0f, 0f, d * -32f));
            Box(s, new Vector3(0f, -0.28f, -0.004f), new Vector3(0.465f, 0.06f, 0.07f), trim);
            Box(s, new Vector3(0f, 0.39f, 0f), new Vector3(0.02f, 0.14f, 0.02f), Mat("DarkSteel", 0.24f, 0.26f, 0.29f, 0.6f, 0.45f));
            Sign(s, number, new Vector3(0f, 0.04f, -0.042f), 0f, 0.26f, 0.24f, new Color(0f, 0f, 0f, 0f), new Color(1f, 0.62f, 0.20f));
        }

        private static void Bat(Transform r, Vector3 pos, Vector3 euler, float lean, Material wood, Material grip)
        {
            var b = Group(r, "CricketBat", pos, 0f);
            b.localRotation = Quaternion.Euler(euler) * Quaternion.Euler(lean, 0f, 0f);
            Box(b, new Vector3(0f, 0.29f, 0f), new Vector3(0.108f, 0.56f, 0.040f), wood);
            Box(b, new Vector3(0f, 0.25f, 0.022f), new Vector3(0.045f, 0.44f, 0.020f), wood);
            Cylinder(b, new Vector3(0f, 0.71f, 0f), 0.017f, 0.30f, grip);
        }

        private static void SeedBag(Transform r, Vector3 pos, Material body, string label)
        {
            var b = Group(r, "SeedBag", pos, 0f);
            Box(b, new Vector3(0f, 0.25f, 0f), new Vector3(0.44f, 0.50f, 0.26f), body);
            Box(b, new Vector3(0f, 0.52f, 0f), new Vector3(0.40f, 0.05f, 0.08f), body);
            Sign(b, label, new Vector3(0f, 0.27f, -0.134f), 0f, 0.32f, 0.22f, new Color(0.80f, 0.78f, 0.66f), new Color(0.06f, 0.20f, 0.08f));
        }
    }
}
