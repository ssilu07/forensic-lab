using System;
using System.Collections;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Station F: Digital Fingerprint AFIS Matcher.
    /// Features a real-time RenderTexture brush-reveal mask on the 3D fingerprint card,
    /// transparent acetate tape lift animation, and glowing 3D magnifying loupe alignment
    /// over 3 Minutiae points (Bifurcation, Ridge Ending, Loop/Whorl).
    /// </summary>
    public class FingerprintMatcher : MonoBehaviour, ILabStationGuided
    {
        [Header("3D Beaker & Print References")]
        public Renderer latentPrintRenderer;
        public Transform[] minutiaeMarkers; // 0: Bifurcation, 1: Ridge Ending, 2: Loop/Whorl
        public Transform magneticBrushTransform;
        public Transform magnifyingLoupeTransform;

        [Header("Brush Reveal Settings")]
        public int maskResolution = 256;
        public float brushRadiusPixels = 34f;

        [Header("State")]
        [Range(0f, 1f)] public float dustRevealProgress = 0f;
        public bool tapeLifted = false;
        public bool[] minutiaeAligned = new bool[3];
        public bool afisSubmitted = false;

        public event Action<string> OnStationFeedback;
        public event Action OnGuideStateChanged;

        private readonly string[] _minutiaeNames = { "Bifurcation", "Ridge Ending", "Loop/Whorl Core" };

        private RenderTexture _maskRT;
        private Texture2D _fingerprintTex;
        private Texture2D _brushStampTex;
        private Material _revealMat;
        private LabDraggable3D _brushDraggable;
        private LabDraggable3D _loupeDraggable;
        private GameObject _tapeStripObj;

        private const int CoverageGridSize = 10;
        private bool[,] _coverageGrid;
        private int _coveredCells = 0;
        private int _totalTargetCells = 0;
        private Vector2 _lastBrushUv = new Vector2(-1f, -1f);
        private float _lastAudioTime = -10f;
        private float _fallbackReveal = 0f;
        private Color[] _initialMarkerColors;

        private static readonly int MainTexProp = Shader.PropertyToID("_MainTex");
        private static readonly int MaskTexProp = Shader.PropertyToID("_MaskTex");
        private static readonly int RevealAllProp = Shader.PropertyToID("_RevealAll");

        private void Start()
        {
            AutoBindReferences();
            InitializeBrushRevealMask();
            BuildTapeAndLoupeGlow();
            AttachWorldLabels();
            Setup3DInteractions();
            UpdateDustVisual();
            CaptureMarkerColors();
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnCaseChanged += _ => ResetForNewCase();
            }
            OnGuideStateChanged?.Invoke();
        }

        private void CaptureMarkerColors()
        {
            if (minutiaeMarkers == null) return;
            _initialMarkerColors = new Color[minutiaeMarkers.Length];
            for (int i = 0; i < minutiaeMarkers.Length; i++)
            {
                var r = minutiaeMarkers[i] != null ? minutiaeMarkers[i].GetComponent<Renderer>() : null;
                if (r != null) _initialMarkerColors[i] = r.material.color;
            }
        }

        private void ResetForNewCase()
        {
            StopAllCoroutines();
            if (_tapeStripObj != null)
            {
                _tapeStripObj.SetActive(false);
                _tapeStripObj.transform.localRotation = Quaternion.identity;
            }

            dustRevealProgress = 0f;
            _fallbackReveal = 0f;
            tapeLifted = false;
            afisSubmitted = false;
            _coveredCells = 0;
            _lastBrushUv = new Vector2(-1f, -1f);
            if (_coverageGrid != null) Array.Clear(_coverageGrid, 0, _coverageGrid.Length);
            ClearMask();
            UpdateDustVisual();

            Array.Clear(minutiaeAligned, 0, minutiaeAligned.Length);
            if (minutiaeMarkers != null && _initialMarkerColors != null)
            {
                for (int i = 0; i < minutiaeMarkers.Length; i++)
                {
                    var r = minutiaeMarkers[i] != null ? minutiaeMarkers[i].GetComponent<Renderer>() : null;
                    if (r != null) r.material.color = _initialMarkerColors[i];
                }
            }
            OnGuideStateChanged?.Invoke();
        }

        private void ClearMask()
        {
            if (_maskRT == null) return;
            var prev = RenderTexture.active;
            RenderTexture.active = _maskRT;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = prev;
        }

        private void AutoBindReferences()
        {
            if (magneticBrushTransform == null) magneticBrushTransform = FindChildContaining("MagneticPowderBrush");
            if (magnifyingLoupeTransform == null) magnifyingLoupeTransform = FindChildContaining("MagnifyingLoupe");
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

        private void BuildTapeAndLoupeGlow()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");

            // Translucent Acetate Lifting Tape Strip (hidden until tape lift)
            if (latentPrintRenderer != null && transform.Find("LiftingTapeStrip") == null)
            {
                _tapeStripObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _tapeStripObj.name = "LiftingTapeStrip";
                _tapeStripObj.transform.SetParent(transform, false);
                _tapeStripObj.transform.localPosition = latentPrintRenderer.transform.localPosition + new Vector3(0f, 0.08f, 0f);
                _tapeStripObj.transform.localScale = new Vector3(0.16f, 0.003f, 0.20f);
                Destroy(_tapeStripObj.GetComponent<Collider>());

                var tapeMat = new Material(lit);
                tapeMat.SetFloat("_Surface", 1f);
                tapeMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                tapeMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                tapeMat.SetInt("_ZWrite", 0);
                tapeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                tapeMat.renderQueue = 3050;
                tapeMat.color = new Color(0.75f, 0.92f, 1.0f, 0.42f);
                tapeMat.SetFloat("_Smoothness", 0.96f);
                _tapeStripObj.GetComponent<Renderer>().sharedMaterial = tapeMat;
                _tapeStripObj.SetActive(false);
            }

            // Glowing ring on MagnifyingLoupe
            if (magnifyingLoupeTransform != null && magnifyingLoupeTransform.Find("LoupeGlowRing") == null)
            {
                var ringGo = new GameObject("LoupeGlowRing");
                ringGo.transform.SetParent(magnifyingLoupeTransform, false);
                ringGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                var lr = ringGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.loop = true;
                lr.positionCount = 32;
                lr.startWidth = 0.004f;
                lr.endWidth = 0.004f;
                lr.sharedMaterial = new Material(unlit != null ? unlit : Shader.Find("Sprites/Default"))
                {
                    color = new Color(0.25f, 0.95f, 1f, 0.9f)
                };
                for (int i = 0; i < 32; i++)
                {
                    float a = (i / 32f) * Mathf.PI * 2f;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.038f, 0f, Mathf.Sin(a) * 0.038f));
                }
            }
        }

        private void AttachWorldLabels()
        {
            if (latentPrintRenderer != null)
                LabWorldLabel3D.Attach(latentPrintRenderer.transform, "Fingerprint Card", new Vector3(0f, 0.14f, 0f), LabStationType.FingerprintMatcher);
            LabWorldLabel3D.Attach(magneticBrushTransform, "Magnetic Brush", new Vector3(0f, 0.16f, 0f), LabStationType.FingerprintMatcher);
            LabWorldLabel3D.Attach(magnifyingLoupeTransform, "Magnifying Loupe", new Vector3(0f, 0.16f, 0f), LabStationType.FingerprintMatcher);
        }

        private void InitializeBrushRevealMask()
        {
            _maskRT = new RenderTexture(maskResolution, maskResolution, 0, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _maskRT.Create();
            ClearMask();

            _fingerprintTex = GenerateProceduralFingerprintTexture(256);
            _brushStampTex = GenerateSoftBrushTexture(64);

            _coverageGrid = new bool[CoverageGridSize, CoverageGridSize];
            _coveredCells = 0;
            _totalTargetCells = 0;
            for (int y = 2; y < CoverageGridSize - 2; y++)
            {
                for (int x = 2; x < CoverageGridSize - 2; x++)
                {
                    _totalTargetCells++;
                }
            }

            if (latentPrintRenderer != null)
            {
                Shader revealShader = Shader.Find("ForensicLab/FingerprintReveal");
                if (revealShader != null)
                {
                    _revealMat = new Material(revealShader);
                    _revealMat.SetTexture(MainTexProp, _fingerprintTex);
                    _revealMat.SetTexture(MaskTexProp, _maskRT);
                    _revealMat.SetFloat(RevealAllProp, 0f);
                    latentPrintRenderer.material = _revealMat;
                }
                else
                {
                    latentPrintRenderer.material.mainTexture = _fingerprintTex;
                }
            }
        }

        private void Setup3DInteractions()
        {
            if (magneticBrushTransform != null)
            {
                _brushDraggable = magneticBrushTransform.GetComponent<LabDraggable3D>()
                    ?? magneticBrushTransform.gameObject.AddComponent<LabDraggable3D>();
                _brushDraggable.dragMode = LabDragMode.PlaneXZ;
                _brushDraggable.dragLiftY = 0.03f;
                _brushDraggable.returnToRestOnRelease = true;
                _brushDraggable.clampLocalBounds = true;
                _brushDraggable.localMin = new Vector3(-0.35f, 0f, -0.22f);
                _brushDraggable.localMax = new Vector3(0.35f, 0.20f, 0.22f);
                _brushDraggable.CaptureRestPose();
                _brushDraggable.EnsureCollider(0.05f);

                _brushDraggable.OnDragStarted += () => _lastBrushUv = new Vector2(-1f, -1f);
                _brushDraggable.OnDragMoved += HandleBrushDragged;
            }

            if (magnifyingLoupeTransform != null)
            {
                _loupeDraggable = magnifyingLoupeTransform.GetComponent<LabDraggable3D>()
                    ?? magnifyingLoupeTransform.gameObject.AddComponent<LabDraggable3D>();
                _loupeDraggable.dragMode = LabDragMode.PlaneXZ;
                _loupeDraggable.dragLiftY = 0.04f;
                _loupeDraggable.returnToRestOnRelease = true;
                _loupeDraggable.clampLocalBounds = true;
                _loupeDraggable.localMin = new Vector3(-0.35f, 0f, -0.22f);
                _loupeDraggable.localMax = new Vector3(0.35f, 0.20f, 0.22f);
                _loupeDraggable.CaptureRestPose();
                _loupeDraggable.EnsureCollider(0.05f);

                _loupeDraggable.OnDragMoved += HandleLoupeDragged;
            }

            if (latentPrintRenderer != null)
            {
                var cardClick = latentPrintRenderer.GetComponent<LabDraggable3D>()
                    ?? latentPrintRenderer.gameObject.AddComponent<LabDraggable3D>();
                cardClick.dragMode = LabDragMode.ClickOnly;
                cardClick.EnsureCollider(0.05f);
                cardClick.OnClicked += () =>
                {
                    if (dustRevealProgress >= 0.95f && !tapeLifted)
                        LiftWithTape();
                };
            }

            if (minutiaeMarkers != null)
            {
                for (int i = 0; i < minutiaeMarkers.Length; i++)
                {
                    if (minutiaeMarkers[i] == null) continue;
                    int idx = i;
                    var click = minutiaeMarkers[i].GetComponent<LabDraggable3D>()
                        ?? minutiaeMarkers[i].gameObject.AddComponent<LabDraggable3D>();
                    click.dragMode = LabDragMode.ClickOnly;
                    click.EnsureCollider(0.035f);
                    click.OnClicked += () => ToggleMinutiaePoint(idx);
                }
            }
        }

        private void HandleBrushDragged(Vector3 worldPos)
        {
            if (latentPrintRenderer == null || _maskRT == null) return;

            Vector3 localOnCard = latentPrintRenderer.transform.InverseTransformPoint(worldPos);
            float u = localOnCard.x + 0.5f;
            float v = localOnCard.z + 0.5f;

            if (u < -0.05f || u > 1.05f || v < -0.05f || v > 1.05f) return;

            u = Mathf.Clamp01(u);
            v = Mathf.Clamp01(v);
            Vector2 currentUv = new Vector2(u, v);

            if (_lastBrushUv.x >= 0f && Vector2.Distance(currentUv, _lastBrushUv) < 0.008f)
                return;

            PaintBrushStampOnMask(u, 1f - v);
            _lastBrushUv = currentUv;
            UpdateCoverageProgress(u, v);

            if (Time.time - _lastAudioTime > 0.35f)
            {
                _lastAudioTime = Time.time;
                ForensicAudioManager.Instance?.PlayLuminolSpray();
            }
        }

        private void PaintBrushStampOnMask(float u, float vPixelTop)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = _maskRT;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, maskResolution, maskResolution, 0);

            float px = u * maskResolution;
            float py = vPixelTop * maskResolution;
            float size = brushRadiusPixels * 2f;
            Graphics.DrawTexture(
                new Rect(px - brushRadiusPixels, py - brushRadiusPixels, size, size),
                _brushStampTex);

            GL.PopMatrix();
            RenderTexture.active = prev;
        }

        private void UpdateCoverageProgress(float u, float v)
        {
            int cx = Mathf.Clamp(Mathf.FloorToInt(u * CoverageGridSize), 0, CoverageGridSize - 1);
            int cy = Mathf.Clamp(Mathf.FloorToInt(v * CoverageGridSize), 0, CoverageGridSize - 1);

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int gx = cx + dx;
                    int gy = cy + dy;
                    if (gx >= 2 && gx < CoverageGridSize - 2 && gy >= 2 && gy < CoverageGridSize - 2)
                    {
                        if (!_coverageGrid[gx, gy])
                        {
                            _coverageGrid[gx, gy] = true;
                            _coveredCells++;
                        }
                    }
                }
            }

            float prevProgress = dustRevealProgress;
            dustRevealProgress = Mathf.Clamp01((float)_coveredCells / Mathf.Max(1, _totalTargetCells));

            if (dustRevealProgress >= 0.95f && prevProgress < 0.95f)
            {
                dustRevealProgress = 1f;
                ForensicAudioManager.Instance?.PlayEvidenceTagged();
                OnStationFeedback?.Invoke("Latent fingerprint fully developed! Click the card or 'Lift with Tape'.");
                OnGuideStateChanged?.Invoke();
            }
            else if (dustRevealProgress > prevProgress && dustRevealProgress < 0.95f)
            {
                OnStationFeedback?.Invoke($"Brushing magnetic powder... {Mathf.RoundToInt(dustRevealProgress * 100)}% revealed.");
            }
        }

        private void HandleLoupeDragged(Vector3 worldPos)
        {
            if (!tapeLifted || minutiaeMarkers == null) return;
            for (int i = 0; i < minutiaeMarkers.Length; i++)
            {
                if (minutiaeMarkers[i] == null || minutiaeAligned[i]) continue;
                float distXZ = Vector2.Distance(
                    new Vector2(worldPos.x, worldPos.z),
                    new Vector2(minutiaeMarkers[i].position.x, minutiaeMarkers[i].position.z));
                if (distXZ < 0.045f)
                {
                    ToggleMinutiaePoint(i);
                    break;
                }
            }
        }

        public void DustWithMagneticPowder()
        {
            dustRevealProgress = Mathf.Clamp01(dustRevealProgress + 0.35f);
            _fallbackReveal = dustRevealProgress;
            UpdateDustVisual();
            ForensicAudioManager.Instance?.PlayLuminolSpray();

            if (dustRevealProgress >= 0.99f)
            {
                dustRevealProgress = 1f;
                OnStationFeedback?.Invoke("Latent fingerprint fully developed with magnetic powder! Now Lift with Tape.");
                OnGuideStateChanged?.Invoke();
            }
            else
            {
                OnStationFeedback?.Invoke($"Dusting card... {Mathf.RoundToInt(dustRevealProgress * 100)}% revealed.");
            }
        }

        public void LiftWithTape()
        {
            if (dustRevealProgress < 0.95f)
            {
                OnStationFeedback?.Invoke("Rub the Magnetic Powder Brush across the print card to reveal the ridges first!");
                return;
            }
            tapeLifted = true;
            StartCoroutine(AnimateTapeLift());
            ForensicAudioManager.Instance?.PlayMicropipetteClick();
            OnStationFeedback?.Invoke("Print lifted onto acetate tape! Drag the Magnifying Loupe over (or click) all 3 AFIS Minutiae points.");
            OnGuideStateChanged?.Invoke();
        }

        private IEnumerator AnimateTapeLift()
        {
            if (_tapeStripObj == null || latentPrintRenderer == null) yield break;
            _tapeStripObj.SetActive(true);
            Vector3 cardPos = latentPrintRenderer.transform.localPosition;
            Vector3 startPos = cardPos + new Vector3(0f, 0.09f, 0f);
            Vector3 pressPos = cardPos + new Vector3(0f, 0.012f, 0f);
            Vector3 liftPos = cardPos + new Vector3(0f, 0.14f, 0.04f);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 3.5f;
                _tapeStripObj.transform.localPosition = Vector3.Lerp(startPos, pressPos, t);
                yield return null;
            }
            yield return new WaitForSeconds(0.15f);
            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 2.2f;
                _tapeStripObj.transform.localPosition = Vector3.Lerp(pressPos, liftPos, t);
                _tapeStripObj.transform.localRotation = Quaternion.Euler(-t * 14f, 0f, 0f);
                yield return null;
            }
            _tapeStripObj.SetActive(false);
        }

        public void ToggleMinutiaePoint(int index)
        {
            if (!tapeLifted)
            {
                OnStationFeedback?.Invoke("Dust and lift the latent print with tape first!");
                return;
            }
            if (index < 0 || index >= 3) return;
            if (minutiaeAligned[index]) return;

            minutiaeAligned[index] = true;
            if (minutiaeMarkers != null && index < minutiaeMarkers.Length && minutiaeMarkers[index] != null)
            {
                var r = minutiaeMarkers[index].GetComponent<Renderer>();
                if (r != null) r.material.color = new Color(0.1f, 0.95f, 0.45f);
            }

            ForensicAudioManager.Instance?.PlayEvidenceTagged();
            OnStationFeedback?.Invoke($"Minutia #{index + 1} ({_minutiaeNames[index]}) aligned with AFIS database.");
            OnGuideStateChanged?.Invoke();
        }

        public bool SubmitAfisMatch(string suspectId)
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsReadyForLab("ev_fingerprint_beaker", out string notReady))
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                OnStationFeedback?.Invoke(notReady);
                return false;
            }

            if (!tapeLifted || !minutiaeAligned[0] || !minutiaeAligned[1] || !minutiaeAligned[2])
            {
                OnStationFeedback?.Invoke("Align all 3 Minutiae (Bifurcation, Ridge Ending, Loop) before running AFIS match!");
                return false;
            }

            var gm = GameStateManager.Instance;
            string target = gm?.activeCase?.afisMatchingSuspectId ?? "suspect_marcus";
            if (suspectId == target)
            {
                afisSubmitted = true;
                string suspectName = gm != null ? gm.GetSuspectName(suspectId) : "Suspect";
                gm?.CompleteEvidenceAnalysis("ev_fingerprint_beaker", suspectId);
                OnStationFeedback?.Invoke($"AFIS 100% MATCH! 3/3 Minutiae match {suspectName}'s prints on file.");
                OnGuideStateChanged?.Invoke();
                return true;
            }

            gm?.RecordWrongGuessPenalty();
            OnStationFeedback?.Invoke("AFIS mismatch! Re-check the 3 minutiae alignments against suspect records.");
            return false;
        }

        private void UpdateDustVisual()
        {
            if (_revealMat != null)
            {
                _revealMat.SetFloat(RevealAllProp, _fallbackReveal);
            }
            else if (latentPrintRenderer != null)
            {
                Color c = latentPrintRenderer.material.color;
                c.a = Mathf.Lerp(0.05f, 0.95f, dustRevealProgress);
                latentPrintRenderer.material.color = c;
            }
        }

        private static Texture2D GenerateProceduralFingerprintTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(0.5f, 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float v = (float)y / (size - 1);
                    Vector2 d = new Vector2((u - center.x) * 1.25f, (v - center.y) * 0.92f);
                    float r = d.magnitude;
                    float angle = Mathf.Atan2(d.y, d.x);

                    float padMask = 1f - Mathf.SmoothStep(0.32f, 0.44f, r);
                    float wave = Mathf.Sin((r * 78f) + Mathf.Sin(angle * 2f) * 1.4f + angle * 0.5f);
                    float ridge = Mathf.SmoothStep(0.15f, 0.55f, wave) * padMask;

                    pixels[y * size + x] = new Color(ridge, ridge, ridge, ridge);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateSoftBrushTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = ((float)x / (size - 1)) * 2f - 1f;
                    float v = ((float)y / (size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(u * u + v * v);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.6f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private void OnDestroy()
        {
            if (_maskRT != null)
            {
                _maskRT.Release();
                Destroy(_maskRT);
            }
            if (_fingerprintTex != null) Destroy(_fingerprintTex);
            if (_brushStampTex != null) Destroy(_brushStampTex);
            if (_revealMat != null) Destroy(_revealMat);
        }

        public LabStationGuideSnapshot GetGuideSnapshot()
        {
            int step = 0;
            Transform target = magneticBrushTransform;
            string hint = "RUB OVER CARD";
            string happening = "Fine iron-oxide powder clings to invisible skin oils, revealing the unique ridge pattern of the suspect's finger.";

            if (dustRevealProgress < 0.95f)
            {
                step = 0;
                target = magneticBrushTransform;
                hint = "RUB PRINT CARD";
                happening = "Fine iron-oxide powder clings to invisible skin oils! Rub the Magnetic Brush across the card (or click Dust on the right).";
            }
            else if (!tapeLifted)
            {
                step = 1;
                target = latentPrintRenderer != null ? latentPrintRenderer.transform : null;
                hint = "CLICK TO LIFT TAPE";
                happening = "Ridges revealed! Click the Fingerprint Card (or Lift with Tape) to transfer the print onto clear acetate tape.";
            }
            else if (!minutiaeAligned[0] || !minutiaeAligned[1] || !minutiaeAligned[2])
            {
                step = 1;
                int nextIdx = !minutiaeAligned[0] ? 0 : (!minutiaeAligned[1] ? 1 : 2);
                target = (minutiaeMarkers != null && nextIdx < minutiaeMarkers.Length) ? minutiaeMarkers[nextIdx] : magnifyingLoupeTransform;
                hint = "INSPECT MINUTIA";
                happening = $"Drag the Magnifying Loupe over (or click) all 3 Minutiae points ({_minutiaeNames[nextIdx]} next)!";
            }
            else if (!afisSubmitted)
            {
                step = 2;
                target = null;
                hint = "RUN AFIS MATCH";
                happening = "All 3 Minutiae aligned! Now select the matching suspect in the AFIS Database panel on the right.";
            }
            else
            {
                step = 3;
                target = null;
                hint = "COMPLETE";
                happening = "AFIS 100% match confirmed! No two people share the same fingerprint ridge minutiae.";
            }

            return new LabStationGuideSnapshot
            {
                station = LabStationType.FingerprintMatcher,
                stationTitle = "Fingerprint AFIS Matcher",
                activeStepIndex = step,
                stepTitles = new[]
                {
                    "Dust Print with Magnetic Brush",
                    "Lift Tape & Align 3 Minutiae",
                    "Match Print in AFIS Database"
                },
                whatIsHappening = happening,
                whyDoesThisMatter = "Everyone has unique ridge endings and forks (minutiae). Dusting and lifting a latent print lets AFIS match it directly to the suspect's hand.",
                targetObject = target,
                targetActionHint = hint
            };
        }
    }
}
