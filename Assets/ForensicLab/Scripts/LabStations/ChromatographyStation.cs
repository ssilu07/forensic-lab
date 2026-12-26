using System;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Station A: Paper Chromatography (Ink & Pen Analysis).
    /// Features translucent blue ethanol liquid with a visible meniscus, smoothly lowering filter strips,
    /// soft-gradient spreading CMYK dye bands, and a draggable 3D Digital Vernier Caliper with a live laser readout.
    /// </summary>
    public class ChromatographyStation : MonoBehaviour, ILabStationGuided
    {
        [Header("3D Strip & Beaker References")]
        public Transform[] stripTransforms; // 0: Crime Note, 1: Elena, 2: Marcus, 3: Liam
        public Transform solventFrontMarker;
        public Transform digitalRulerTransform;
        public Transform beakerTarget;
        public Transform filterPaperPackTransform;

        [Header("Simulation Parameters")]
        public float stripLengthUnits = 0.24f; // 10 cm mapped to 0.24m
        public float maxSolventCm = 10.0f;
        public float capillaryDuration = 4.5f;

        [Header("Runtime State")]
        public bool isDipped = false;
        public bool separationComplete = false;
        public bool matchSubmitted = false;
        public float currentSolventCm = 0f;
        public float rulerMeasuredCm = 5.0f;
        public int selectedBandIndex = 0; // 0=Cyan, 1=Magenta, 2=Yellow, 3=Black

        public event Action<string> OnStationFeedback;
        public event Action<float, float, float> OnRulerMeasured; // (D_pigment cm, D_solvent cm, Rf)
        public event Action OnGuideStateChanged;

        private float _elapsed = 0f;
        private float[][] _stripRfProfiles;
        private Vector3[] _initialStripLocalPos;
        private LabDraggable3D _rulerDraggable;
        private LabDraggable3D _packDraggable;
        private LineRenderer _caliperLaserLine;
        private LabWorldLabel3D _caliperReadoutLabel;
        private Texture2D _softBandTex;
        private bool _caliperMovedAfterSeparation = false;

        private readonly string[] _bandNames = { "Cyan", "Magenta", "Yellow", "Black" };
        private readonly Color[] _cmykColors =
        {
            new Color(0.05f, 0.85f, 0.95f, 0.92f),
            new Color(0.95f, 0.15f, 0.65f, 0.92f),
            new Color(0.98f, 0.88f, 0.10f, 0.92f),
            new Color(0.12f, 0.12f, 0.16f, 0.92f)
        };

        private void Start()
        {
            LoadCaseProfiles();
            AutoBindReferences();
            BuildEthanolLiquidAndMeniscus();
            BuildSoftBandGradientMaterials();
            BuildCaliperLaserReadout();
            AttachWorldLabels();
            Setup3DInteractions();
            UpdateVisualBands(0f);
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnCaseChanged += _ => ResetForNewCase();
            }
            OnGuideStateChanged?.Invoke();
        }

        private void AutoBindReferences()
        {
            if (beakerTarget == null)
                beakerTarget = FindChildContaining("ChromatographyJar");
            if (filterPaperPackTransform == null)
                filterPaperPackTransform = FindChildContaining("FilterPaperStrips");
            if (digitalRulerTransform == null)
                digitalRulerTransform = FindChildContaining("VernierCaliper") ?? FindChildContaining("DigitalRuler");

            if (stripTransforms != null && _initialStripLocalPos == null)
            {
                _initialStripLocalPos = new Vector3[stripTransforms.Length];
                for (int i = 0; i < stripTransforms.Length; i++)
                {
                    if (stripTransforms[i] != null)
                        _initialStripLocalPos[i] = stripTransforms[i].localPosition;
                }
            }
        }

        private Transform FindChildContaining(string partialName)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c.name.IndexOf(partialName, StringComparison.OrdinalIgnoreCase) >= 0)
                    return c;
            }
            return null;
        }

        private void BuildEthanolLiquidAndMeniscus()
        {
            if (beakerTarget == null) return;
            if (transform.Find("EthanolLiquidPool") != null) return;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var liquidGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            liquidGo.name = "EthanolLiquidPool";
            liquidGo.transform.SetParent(transform, false);
            liquidGo.transform.localPosition = new Vector3(beakerTarget.localPosition.x, 0.032f, beakerTarget.localPosition.z);
            liquidGo.transform.localScale = new Vector3(0.165f, 0.028f, 0.165f);
            Destroy(liquidGo.GetComponent<Collider>());

            var liqMat = new Material(lit);
            liqMat.SetFloat("_Surface", 1f);
            liqMat.SetFloat("_Blend", 0f);
            liqMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            liqMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            liqMat.SetInt("_ZWrite", 0);
            liqMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            liqMat.renderQueue = 3000;
            liqMat.color = new Color(0.22f, 0.68f, 0.98f, 0.42f);
            liqMat.SetFloat("_Smoothness", 0.94f);
            liquidGo.GetComponent<Renderer>().sharedMaterial = liqMat;

            // Visible curved meniscus ring at top of ethanol surface
            var meniscusGo = new GameObject("EthanolMeniscus");
            meniscusGo.transform.SetParent(transform, false);
            meniscusGo.transform.localPosition = new Vector3(beakerTarget.localPosition.x, 0.061f, beakerTarget.localPosition.z);
            var lr = meniscusGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 36;
            lr.startWidth = 0.005f;
            lr.endWidth = 0.005f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var menMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            menMat.color = new Color(0.65f, 0.94f, 1f, 0.85f);
            lr.sharedMaterial = menMat;
            for (int i = 0; i < 36; i++)
            {
                float a = (i / 36f) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.082f, 0f, Mathf.Sin(a) * 0.082f));
            }
        }

        private void BuildSoftBandGradientMaterials()
        {
            // Feathered vertical gradient texture so CMYK dye bands spread with soft realistic edges
            _softBandTex = new Texture2D(16, 64, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < 64; y++)
            {
                float ny = y / 63f;
                float alphaY = Mathf.Sin(ny * Mathf.PI); // 0 at top/bottom, 1 in middle
                alphaY = Mathf.Pow(alphaY, 0.65f);
                for (int x = 0; x < 16; x++)
                {
                    float nx = x / 15f;
                    float alphaX = Mathf.Sin(nx * Mathf.PI);
                    float a = Mathf.Clamp01(alphaY * Mathf.Pow(alphaX, 0.35f));
                    _softBandTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            _softBandTex.Apply();

            if (stripTransforms == null) return;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            for (int s = 0; s < stripTransforms.Length; s++)
            {
                if (stripTransforms[s] == null) continue;
                for (int b = 0; b < 4; b++)
                {
                    Transform band = stripTransforms[s].Find($"Band_{b}");
                    if (band == null) continue;
                    var r = band.GetComponent<Renderer>();
                    if (r == null) continue;

                    var mat = new Material(lit);
                    mat.SetFloat("_Surface", 1f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = 3010;
                    mat.mainTexture = _softBandTex;
                    Color c = _cmykColors[b];
                    c.a = 0f;
                    mat.color = c;
                    r.material = mat;
                }
            }
        }

        private void BuildCaliperLaserReadout()
        {
            if (digitalRulerTransform == null) return;

            var laserGo = new GameObject("CaliperLaserBeam");
            laserGo.transform.SetParent(digitalRulerTransform, false);
            _caliperLaserLine = laserGo.AddComponent<LineRenderer>();
            _caliperLaserLine.useWorldSpace = false;
            _caliperLaserLine.positionCount = 2;
            _caliperLaserLine.startWidth = 0.0035f;
            _caliperLaserLine.endWidth = 0.0035f;
            _caliperLaserLine.SetPosition(0, new Vector3(-0.18f, 0f, -0.01f));
            _caliperLaserLine.SetPosition(1, new Vector3(0.18f, 0f, -0.01f));
            var laserMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            laserMat.color = new Color(1f, 0.25f, 0.22f, 0.95f);
            _caliperLaserLine.sharedMaterial = laserMat;

            _caliperReadoutLabel = LabWorldLabel3D.Attach(
                digitalRulerTransform,
                "Digital Caliper (0.0 cm)",
                new Vector3(0f, 0.14f, 0f),
                LabStationType.Chromatography,
                new Color(1f, 0.80f, 0.18f));
        }

        private void AttachWorldLabels()
        {
            LabWorldLabel3D.Attach(beakerTarget, "Solvent Beaker (Ethanol)", new Vector3(0f, 0.22f, 0f), LabStationType.Chromatography);
            LabWorldLabel3D.Attach(filterPaperPackTransform, "Filter Paper Strips", new Vector3(0f, 0.18f, 0f), LabStationType.Chromatography);
        }

        private void Setup3DInteractions()
        {
            if (filterPaperPackTransform != null)
            {
                _packDraggable = filterPaperPackTransform.GetComponent<LabDraggable3D>()
                    ?? filterPaperPackTransform.gameObject.AddComponent<LabDraggable3D>();
                _packDraggable.dragMode = LabDragMode.PlaneXZ;
                _packDraggable.dragLiftY = 0.08f;
                _packDraggable.returnToRestOnRelease = true;
                _packDraggable.clampLocalBounds = true;
                _packDraggable.localMin = new Vector3(-0.35f, -0.02f, -0.25f);
                _packDraggable.localMax = new Vector3(0.35f, 0.25f, 0.25f);
                _packDraggable.CaptureRestPose();
                _packDraggable.EnsureCollider(0.06f);
                _packDraggable.OnDragMoved += _ => CheckStripDropIntoBeaker(filterPaperPackTransform.position);
                _packDraggable.OnDragEnded += _ => CheckStripDropIntoBeaker(filterPaperPackTransform.position);
                _packDraggable.OnClicked += () =>
                {
                    if (!isDipped) DipStripsInSolvent();
                };
            }

            if (stripTransforms != null)
            {
                for (int i = 0; i < stripTransforms.Length; i++)
                {
                    var st = stripTransforms[i];
                    if (st == null) continue;
                    var drag = st.GetComponent<LabDraggable3D>() ?? st.gameObject.AddComponent<LabDraggable3D>();
                    drag.dragMode = LabDragMode.PlaneXY;
                    drag.returnToRestOnRelease = false;
                    drag.clampLocalBounds = true;
                    drag.localMin = new Vector3(-0.28f, -0.02f, -0.15f);
                    drag.localMax = new Vector3(0.28f, 0.30f, 0.15f);
                    drag.CaptureRestPose();
                    drag.EnsureCollider(0.04f);

                    int idx = i;
                    drag.OnDragMoved += pos => { if (!isDipped) CheckStripDropIntoBeaker(pos); };
                    drag.OnDragEnded += pos =>
                    {
                        if (!isDipped)
                        {
                            CheckStripDropIntoBeaker(pos);
                            if (!isDipped && _initialStripLocalPos != null && idx < _initialStripLocalPos.Length)
                                st.localPosition = _initialStripLocalPos[idx];
                        }
                    };
                }
            }

            if (digitalRulerTransform != null)
            {
                _rulerDraggable = digitalRulerTransform.GetComponent<LabDraggable3D>()
                    ?? digitalRulerTransform.gameObject.AddComponent<LabDraggable3D>();
                _rulerDraggable.dragMode = LabDragMode.AxisY;
                _rulerDraggable.returnToRestOnRelease = false;
                _rulerDraggable.clampLocalBounds = true;
                _rulerDraggable.localMin = new Vector3(-0.35f, 0.002f, -0.15f);
                _rulerDraggable.localMax = new Vector3(0.35f, stripLengthUnits + 0.01f, 0.15f);
                _rulerDraggable.CaptureRestPose();
                _rulerDraggable.EnsureCollider(0.05f);
                _rulerDraggable.OnDragMoved += _ => HandleCaliperDragged();
                _rulerDraggable.OnDragEnded += _ => HandleCaliperDragged(true);
            }
        }

        private void CheckStripDropIntoBeaker(Vector3 draggedWorldPos)
        {
            if (isDipped) return;
            Vector3 targetPos = beakerTarget != null ? beakerTarget.position : transform.position;
            float horizDist = Vector2.Distance(
                new Vector2(draggedWorldPos.x, draggedWorldPos.z),
                new Vector2(targetPos.x, targetPos.z));

            if (horizDist < 0.22f && draggedWorldPos.y <= targetPos.y + 0.36f)
            {
                DipStripsInSolvent();
            }
        }

        private void HandleCaliperDragged(bool playAudio = false)
        {
            if (digitalRulerTransform == null) return;
            float y = Mathf.Clamp(digitalRulerTransform.localPosition.y, 0.002f, stripLengthUnits);
            float cm = (y / Mathf.Max(0.01f, stripLengthUnits)) * maxSolventCm;
            rulerMeasuredCm = Mathf.Clamp(cm, 0.1f, maxSolventCm);

            if (separationComplete && !_caliperMovedAfterSeparation)
            {
                _caliperMovedAfterSeparation = true;
                OnGuideStateChanged?.Invoke();
            }

            float rf = GetCalculatedRf();
            UpdateCaliperReadoutText(rf);
            OnRulerMeasured?.Invoke(rulerMeasuredCm, currentSolventCm, rf);

            if (separationComplete)
            {
                string targetLabel = IdentifyAlignedBandLabel(y);
                OnStationFeedback?.Invoke($"{targetLabel}: D_pigment = {rulerMeasuredCm:F2} cm | D_solvent = {currentSolventCm:F2} cm | Rf = {rf:F2}");
            }
            else
            {
                OnStationFeedback?.Invoke($"Caliper Position: {rulerMeasuredCm:F2} cm (Dip strips in beaker first to measure bands)");
            }

            if (playAudio)
                ForensicAudioManager.Instance?.PlayMicropipetteClick();
        }

        private void UpdateCaliperReadoutText(float rf)
        {
            if (_caliperReadoutLabel == null) return;
            _caliperReadoutLabel.SetText($"Caliper: {rulerMeasuredCm:F1} cm | Solv: {currentSolventCm:F1} cm | Rf {rf:F2}");
        }

        private string IdentifyAlignedBandLabel(float caliperLocalY)
        {
            if (solventFrontMarker != null && Mathf.Abs(caliperLocalY - solventFrontMarker.localPosition.y) < 0.014f)
                return "Solvent Front (D_solvent)";

            if (_stripRfProfiles != null && _stripRfProfiles.Length > 0)
            {
                float bestDist = float.MaxValue;
                int bestBand = -1;
                for (int b = 0; b < 4; b++)
                {
                    float bandY = _stripRfProfiles[0][b] * stripLengthUnits;
                    float d = Mathf.Abs(caliperLocalY - bandY);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestBand = b;
                    }
                }
                if (bestBand >= 0 && bestDist < 0.018f)
                {
                    selectedBandIndex = bestBand;
                    return $"Crime Note {_bandNames[bestBand]} Band";
                }
            }
            return "Vernier Caliper";
        }

        public void LoadCaseProfiles()
        {
            var c = GameStateManager.Instance?.activeCase;
            if (c != null && c.suspects.Count >= 3)
            {
                _stripRfProfiles = new float[][]
                {
                    c.chromatographyParams.crimeNoteRf,
                    c.suspects[0].penRfValues,
                    c.suspects[1].penRfValues,
                    c.suspects[2].penRfValues
                };
                maxSolventCm = c.chromatographyParams.solventFrontCm;
            }
            else
            {
                _stripRfProfiles = new float[][]
                {
                    new[] { 0.82f, 0.56f, 0.34f, 0.14f },
                    new[] { 0.70f, 0.45f, 0.25f, 0.10f },
                    new[] { 0.65f, 0.50f, 0.30f, 0.12f },
                    new[] { 0.82f, 0.56f, 0.34f, 0.14f }
                };
            }
        }

        public void DipStripsInSolvent()
        {
            if (isDipped) return;
            LoadCaseProfiles();
            isDipped = true;
            separationComplete = false;
            _elapsed = 0f;
            if (stripTransforms != null)
            {
                for (int s = 0; s < stripTransforms.Length; s++)
                {
                    if (stripTransforms[s] == null) continue;
                    var drag = stripTransforms[s].GetComponent<LabDraggable3D>();
                    if (drag != null) drag.interactable = false;
                    if (_initialStripLocalPos != null && s < _initialStripLocalPos.Length)
                        stripTransforms[s].localPosition = _initialStripLocalPos[s];
                }
            }
            ForensicAudioManager.Instance?.PlayMicropipetteClick();
            OnStationFeedback?.Invoke("Strips lowered into blue ethanol solvent! Capillary action is separating the ink dyes...");
            OnGuideStateChanged?.Invoke();
        }

        private void Update()
        {
            if (!isDipped || separationComplete) return;

            _elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(_elapsed / capillaryDuration);
            float washburnProgress = Mathf.Sqrt(progress);
            currentSolventCm = washburnProgress * maxSolventCm;

            UpdateVisualBands(washburnProgress);
            UpdateCaliperReadoutText(GetCalculatedRf());
            OnRulerMeasured?.Invoke(rulerMeasuredCm, currentSolventCm, GetCalculatedRf());

            if (progress >= 1f)
            {
                separationComplete = true;
                ForensicAudioManager.Instance?.PlayEvidenceTagged();
                OnStationFeedback?.Invoke("Capillary separation complete! Drag the 3D Digital Caliper over the dye bands to measure Rf.");
                OnGuideStateChanged?.Invoke();
            }
        }

        private void UpdateVisualBands(float progress)
        {
            if (solventFrontMarker != null)
            {
                Vector3 p = solventFrontMarker.localPosition;
                p.y = progress * stripLengthUnits;
                solventFrontMarker.localPosition = p;
            }

            if (stripTransforms == null) return;
            for (int s = 0; s < stripTransforms.Length; s++)
            {
                if (stripTransforms[s] == null) continue;
                Vector3 sp = stripTransforms[s].localPosition;
                // Smoothly lower strip into ethanol meniscus at start
                float dipLerp = isDipped ? Mathf.Clamp01(_elapsed * 1.4f) : 0f;
                float startY = _initialStripLocalPos != null && s < _initialStripLocalPos.Length ? _initialStripLocalPos[s].y : 0.18f;
                sp.y = Mathf.Lerp(startY, startY - 0.055f, dipLerp);
                stripTransforms[s].localPosition = sp;

                for (int b = 0; b < 4; b++)
                {
                    Transform band = stripTransforms[s].Find($"Band_{b}");
                    if (band == null) continue;
                    float targetRf = _stripRfProfiles[s][b];
                    float height = (targetRf * progress - 0.5f) * 1.0f; // relative to strip height
                    // Keep band inside strip local bounds (-0.42 to +0.45)
                    float localBandY = Mathf.Lerp(-0.40f, 0.44f, targetRf * progress);
                    band.localPosition = new Vector3(0f, localBandY, -0.008f);
                    // Stretch band slightly as it diffuses upward
                    float spreadScale = Mathf.Lerp(0.04f, 0.11f, progress);
                    band.localScale = new Vector3(0.96f, spreadScale, 1.45f);

                    var r = band.GetComponent<Renderer>();
                    if (r != null)
                    {
                        Color c = _cmykColors[b];
                        c.a = Mathf.Clamp01(progress * 1.35f) * 0.92f;
                        r.material.color = c;
                    }
                }
            }
        }

        public void SetRulerPositionCm(float cm)
        {
            rulerMeasuredCm = Mathf.Clamp(cm, 0.1f, maxSolventCm);
            if (digitalRulerTransform != null)
            {
                Vector3 p = digitalRulerTransform.localPosition;
                p.y = (rulerMeasuredCm / maxSolventCm) * stripLengthUnits;
                digitalRulerTransform.localPosition = p;
            }
            if (separationComplete && !_caliperMovedAfterSeparation)
            {
                _caliperMovedAfterSeparation = true;
                OnGuideStateChanged?.Invoke();
            }
            float rf = GetCalculatedRf();
            UpdateCaliperReadoutText(rf);
            OnRulerMeasured?.Invoke(rulerMeasuredCm, currentSolventCm, rf);
        }

        public float GetCalculatedRf()
        {
            float denom = Mathf.Max(0.1f, currentSolventCm);
            return Mathf.Clamp01(rulerMeasuredCm / denom);
        }

        public float[] GetCrimeNoteRfProfile() => _stripRfProfiles != null ? _stripRfProfiles[0] : new[] { 0.82f, 0.56f, 0.34f, 0.14f };

        public bool SubmitPenMatch(string suspectId)
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsReadyForLab("ev_ransom_note", out string notReady))
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                OnStationFeedback?.Invoke(notReady);
                return false;
            }

            if (!separationComplete)
            {
                OnStationFeedback?.Invoke("Drag the filter strips into the beaker and wait for capillary separation first!");
                return false;
            }

            var gm = GameStateManager.Instance;
            string target = gm?.activeCase?.chromatographyParams.matchingSuspectId ?? "suspect_liam";
            if (suspectId == target)
            {
                matchSubmitted = true;
                string suspectName = gm != null ? gm.GetSuspectName(suspectId) : "Suspect";
                gm?.CompleteEvidenceAnalysis("ev_ransom_note", suspectId);
                OnStationFeedback?.Invoke($"MATCH CONFIRMED! Rf profile matches {suspectName}'s pen.");
                OnGuideStateChanged?.Invoke();
                return true;
            }

            gm?.RecordWrongGuessPenalty();
            OnStationFeedback?.Invoke("Rf profile mismatch! Compare the Cyan & Magenta band heights carefully.");
            return false;
        }

        private void ResetForNewCase()
        {
            LoadCaseProfiles();
            SetRulerPositionCm(5.0f);
            ResetStation();
        }

        public void ResetStation()
        {
            isDipped = false;
            separationComplete = false;
            matchSubmitted = false;
            _caliperMovedAfterSeparation = false;
            currentSolventCm = 0f;
            _elapsed = 0f;
            UpdateVisualBands(0f);
            if (stripTransforms != null)
            {
                for (int s = 0; s < stripTransforms.Length; s++)
                {
                    if (stripTransforms[s] == null) continue;
                    var drag = stripTransforms[s].GetComponent<LabDraggable3D>();
                    if (drag != null) drag.interactable = true;
                    if (_initialStripLocalPos != null && s < _initialStripLocalPos.Length)
                        stripTransforms[s].localPosition = _initialStripLocalPos[s];
                }
            }
            UpdateCaliperReadoutText(0f);
            OnRulerMeasured?.Invoke(rulerMeasuredCm, 0f, 0f);
            OnGuideStateChanged?.Invoke();
        }

        public LabStationGuideSnapshot GetGuideSnapshot()
        {
            int step = 0;
            Transform target = filterPaperPackTransform != null ? filterPaperPackTransform : (stripTransforms != null && stripTransforms.Length > 0 ? stripTransforms[0] : null);
            string hint = "CLICK / DRAG TO BEAKER";
            string happening = "Black ink looks like one color, but it is a blend of hidden dyes! Drag or click the Filter Paper Strips to dip them into the ethanol solvent.";

            if (isDipped && !separationComplete)
            {
                step = 0;
                target = beakerTarget;
                hint = "SEPARATING...";
                happening = "Capillary action is pulling the ink dyes upward—lighter dyes travel faster than heavier dyes!";
            }
            else if (separationComplete && !_caliperMovedAfterSeparation)
            {
                step = 1;
                target = digitalRulerTransform;
                hint = "DRAG CALIPER UP/DOWN";
                happening = "All 4 CMYK dye bands separated! Drag the 3D Digital Vernier Caliper up and down to measure each band's Rf ratio.";
            }
            else if (separationComplete && !matchSubmitted)
            {
                step = 2;
                target = null;
                hint = "PICK MATCHING PEN";
                happening = "Compare the Crime Note's Cyan & Magenta band heights against the 3 suspect pens, then select the matching suspect on the right!";
            }
            else if (matchSubmitted)
            {
                step = 3;
                target = null;
                hint = "COMPLETE";
                happening = "Pen ink matched! Every pen brand has a unique chemical Rf fingerprint.";
            }

            return new LabStationGuideSnapshot
            {
                station = LabStationType.Chromatography,
                stationTitle = "Ink Chromatography",
                activeStepIndex = step,
                stepTitles = new[]
                {
                    "Dip Filter Paper Strips in Solvent",
                    "Measure Dye Bands with 3D Caliper",
                    "Match the Suspect's Pen Ink"
                },
                whatIsHappening = happening,
                whyDoesThisMatter = "Pen manufacturers use unique dye mixtures. Even if two black pens look identical on paper, separating their dyes proves which pen wrote the ransom note!",
                targetObject = target,
                targetActionHint = hint
            };
        }
    }
}
