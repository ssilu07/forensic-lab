using System;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Station C: DNA Gel Electrophoresis (Biology).
    /// Features translucent agarose gel submerged in buffer liquid, (+) Red Anode and (-) Black Cathode
    /// wires with rising electrolysis bubbles, and glowing ethidium-bromide DNA bands under UV.
    /// </summary>
    public class GelElectrophoresisStation : MonoBehaviour, ILabStationGuided
    {
        [Header("3D Gel Tank References")]
        public Transform[] gelLanes; // 0: Crime Scene DNA, 1: Elena, 2: Marcus, 3: Liam
        public ParticleSystem cathodeBubbleParticles;
        public ParticleSystem anodeBubbleParticles;
        public Renderer gelBlockRenderer;
        public Light uvTransilluminatorLight;
        public Transform micropipetteTransform;
        public Transform dcPowerSupplyTransform;
        public Transform dcToggleSwitchTransform;

        [Header("Simulation Settings")]
        public float gelLengthUnits = 0.22f;
        public float migrationDuration = 5.0f;

        [Header("Runtime State")]
        public bool samplesLoaded = false;
        public bool powerOn100V = false;
        public bool migrationComplete = false;
        public bool uvTransilluminatorOn = false;
        public bool dnaSubmitted = false;

        public event Action<string> OnStationFeedback;
        public event Action OnGuideStateChanged;

        private float _elapsed = 0f;
        private int[][] _laneFragments;
        private readonly bool[] _wellsLoaded = new bool[4];
        private Renderer[] _wellDyeRenderers = new Renderer[4];
        private Renderer _powerLedRenderer;
        private Renderer _uvGlowPlateRenderer;
        private LabDraggable3D _pipetteDraggable;
        private LabDraggable3D _switchClickable;
        private static readonly Color EmptyWellColor = new Color(0.15f, 0.22f, 0.30f, 0.7f);

        private void Start()
        {
            LoadDnaProfiles();
            AutoBindReferences();
            BuildBufferAndElectrodes();
            CreateWellVisuals();
            CreateOrBindPowerSwitch();
            AttachWorldLabels();
            Setup3DInteractions();

            CrimeScene.CrimeSceneToolController.MakeParticlesSoft(cathodeBubbleParticles);
            CrimeScene.CrimeSceneToolController.MakeParticlesSoft(anodeBubbleParticles);
            if (cathodeBubbleParticles != null) cathodeBubbleParticles.Stop();
            if (anodeBubbleParticles != null) anodeBubbleParticles.Stop();
            if (uvTransilluminatorLight != null) uvTransilluminatorLight.enabled = false;
            SetBandsVisible(false);
            UpdatePowerSwitchVisual();
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnCaseChanged += _ => ResetForNewCase();
            }
            OnGuideStateChanged?.Invoke();
        }

        private void AutoBindReferences()
        {
            if (micropipetteTransform == null) micropipetteTransform = FindChildContaining("MicropipetteSet");
            if (dcPowerSupplyTransform == null) dcPowerSupplyTransform = FindChildContaining("DCPowerSupply");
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

        private void BuildBufferAndElectrodes()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");

            // Make agarose gel translucent
            if (gelBlockRenderer != null)
            {
                var gelMat = CreateTransparentMat(lit, new Color(0.55f, 0.78f, 0.94f, 0.52f), 0.88f);
                gelBlockRenderer.sharedMaterial = gelMat;
            }

            // Submerged Buffer Liquid volume inside GelTank
            if (transform.Find("BufferLiquid") == null)
            {
                var buf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                buf.name = "BufferLiquid";
                buf.transform.SetParent(transform, false);
                buf.transform.localPosition = new Vector3(0f, 0.045f, 0f);
                buf.transform.localScale = new Vector3(0.38f, 0.075f, 0.34f);
                Destroy(buf.GetComponent<Collider>());
                buf.GetComponent<Renderer>().sharedMaterial = CreateTransparentMat(lit, new Color(0.18f, 0.56f, 0.88f, 0.24f), 0.96f);
            }

            // (-) Black Cathode wire at +Z end (where wells start)
            if (transform.Find("CathodeWire") == null)
            {
                var cath = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cath.name = "CathodeWire";
                cath.transform.SetParent(transform, false);
                cath.transform.localPosition = new Vector3(0f, 0.055f, 0.145f);
                cath.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                cath.transform.localScale = new Vector3(0.008f, 0.17f, 0.008f);
                Destroy(cath.GetComponent<Collider>());
                cath.GetComponent<Renderer>().sharedMaterial = new Material(lit) { color = new Color(0.10f, 0.11f, 0.14f) };
            }

            // (+) Red Anode wire at -Z end (DNA migrates toward here)
            if (transform.Find("AnodeWire") == null)
            {
                var anode = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                anode.name = "AnodeWire";
                anode.transform.SetParent(transform, false);
                anode.transform.localPosition = new Vector3(0f, 0.055f, -0.145f);
                anode.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                anode.transform.localScale = new Vector3(0.008f, 0.17f, 0.008f);
                Destroy(anode.GetComponent<Collider>());
                anode.GetComponent<Renderer>().sharedMaterial = new Material(lit) { color = new Color(0.88f, 0.15f, 0.15f) };
            }

            // UV Transilluminator glowing base plate under the gel
            if (transform.Find("UVGlowPlate") == null)
            {
                var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plate.name = "UVGlowPlate";
                plate.transform.SetParent(transform, false);
                plate.transform.localPosition = new Vector3(0f, 0.009f, 0f);
                plate.transform.localScale = new Vector3(0.35f, 0.005f, 0.31f);
                Destroy(plate.GetComponent<Collider>());
                _uvGlowPlateRenderer = plate.GetComponent<Renderer>();
                _uvGlowPlateRenderer.material = new Material(lit) { color = new Color(0.12f, 0.10f, 0.22f) };
            }

            if (uvTransilluminatorLight == null)
            {
                var uvGo = new GameObject("UVTransilluminatorLight");
                uvGo.transform.SetParent(transform, false);
                uvGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                uvTransilluminatorLight = uvGo.AddComponent<Light>();
                uvTransilluminatorLight.type = LightType.Point;
                uvTransilluminatorLight.color = new Color(0.55f, 0.20f, 1.0f);
                uvTransilluminatorLight.range = 1.6f;
                uvTransilluminatorLight.intensity = 3.2f;
                uvTransilluminatorLight.enabled = false;
            }
        }

        private static Material CreateTransparentMat(Shader lit, Color col, float smoothness)
        {
            var m = new Material(lit);
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.color = col;
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private void AttachWorldLabels()
        {
            var tank = FindChildContaining("GelTank");
            LabWorldLabel3D.Attach(tank != null ? tank : transform, "Agarose Gel Tank", new Vector3(0f, 0.22f, 0f), LabStationType.GelElectrophoresis);
            LabWorldLabel3D.Attach(micropipetteTransform, "Micropipette", new Vector3(0f, 0.20f, 0f), LabStationType.GelElectrophoresis);
            LabWorldLabel3D.Attach(dcPowerSupplyTransform, "100V DC Power", new Vector3(0f, 0.22f, 0f), LabStationType.GelElectrophoresis, new Color(1f, 0.65f, 0.18f));
        }

        private void CreateWellVisuals()
        {
            if (gelLanes == null) return;
            _wellDyeRenderers = new Renderer[gelLanes.Length];
            for (int i = 0; i < gelLanes.Length; i++)
            {
                if (gelLanes[i] == null) continue;
                var existing = gelLanes[i].Find("WellDyeIndicator");
                GameObject dyeGo;
                if (existing != null)
                {
                    dyeGo = existing.gameObject;
                }
                else
                {
                    dyeGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    dyeGo.name = "WellDyeIndicator";
                    dyeGo.transform.SetParent(gelLanes[i], false);
                    dyeGo.transform.localPosition = new Vector3(0f, 0.004f, 0f);
                    dyeGo.transform.localScale = new Vector3(0.044f, 0.010f, 0.022f);
                    var col = dyeGo.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                }
                var r = dyeGo.GetComponent<Renderer>();
                if (r != null)
                {
                    r.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    r.material.color = EmptyWellColor;
                    _wellDyeRenderers[i] = r;
                }
            }
        }

        private void CreateOrBindPowerSwitch()
        {
            if (dcPowerSupplyTransform == null) return;

            if (dcToggleSwitchTransform == null)
            {
                var mount = new GameObject("PowerToggleSwitchMount");
                mount.transform.SetParent(dcPowerSupplyTransform, false);
                mount.transform.localPosition = new Vector3(0f, 0.06f, -0.075f);

                var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plate.name = "SwitchPlate";
                plate.transform.SetParent(mount.transform, false);
                plate.transform.localScale = new Vector3(0.04f, 0.05f, 0.012f);
                plate.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    color = new Color(0.14f, 0.16f, 0.20f)
                };

                var leverPivot = new GameObject("PowerToggleLever");
                leverPivot.transform.SetParent(mount.transform, false);
                leverPivot.transform.localPosition = new Vector3(0f, 0f, -0.006f);

                var lever = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                lever.name = "LeverShaft";
                lever.transform.SetParent(leverPivot.transform, false);
                lever.transform.localPosition = new Vector3(0f, 0f, -0.016f);
                lever.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                lever.transform.localScale = new Vector3(0.010f, 0.018f, 0.010f);
                lever.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    color = new Color(0.85f, 0.22f, 0.18f)
                };

                var led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                led.name = "PowerLED";
                led.transform.SetParent(mount.transform, false);
                led.transform.localPosition = new Vector3(0f, 0.018f, -0.008f);
                led.transform.localScale = Vector3.one * 0.010f;
                _powerLedRenderer = led.GetComponent<Renderer>();
                _powerLedRenderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));

                dcToggleSwitchTransform = leverPivot.transform;
            }
        }

        private void Setup3DInteractions()
        {
            if (micropipetteTransform != null)
            {
                _pipetteDraggable = micropipetteTransform.GetComponent<LabDraggable3D>()
                    ?? micropipetteTransform.gameObject.AddComponent<LabDraggable3D>();
                _pipetteDraggable.dragMode = LabDragMode.PlaneXZ;
                _pipetteDraggable.dragLiftY = 0.11f;
                _pipetteDraggable.returnToRestOnRelease = true;
                _pipetteDraggable.clampLocalBounds = true;
                _pipetteDraggable.localMin = new Vector3(-0.38f, 0f, -0.25f);
                _pipetteDraggable.localMax = new Vector3(0.38f, 0.30f, 0.25f);
                _pipetteDraggable.CaptureRestPose();
                _pipetteDraggable.EnsureCollider(0.06f);

                _pipetteDraggable.OnDragMoved += HandlePipetteDragged;
                _pipetteDraggable.OnClicked += () =>
                {
                    if (!samplesLoaded) LoadSamplesWithMicropipette();
                };
            }

            if (dcToggleSwitchTransform != null)
            {
                _switchClickable = dcToggleSwitchTransform.GetComponent<LabDraggable3D>()
                    ?? dcToggleSwitchTransform.gameObject.AddComponent<LabDraggable3D>();
                _switchClickable.dragMode = LabDragMode.ClickOnly;
                _switchClickable.EnsureCollider(0.045f);
                _switchClickable.OnClicked += TogglePowerSupply100V;
            }
        }

        private void HandlePipetteDragged(Vector3 worldPos)
        {
            if (gelLanes == null || samplesLoaded) return;

            for (int i = 0; i < gelLanes.Length && i < _wellsLoaded.Length; i++)
            {
                if (gelLanes[i] == null || _wellsLoaded[i]) continue;
                float distXZ = Vector2.Distance(
                    new Vector2(worldPos.x, worldPos.z),
                    new Vector2(gelLanes[i].position.x, gelLanes[i].position.z));

                if (distXZ < 0.05f)
                {
                    DispenseIntoWell(i);
                    break;
                }
            }
        }

        private void DispenseIntoWell(int laneIndex)
        {
            _wellsLoaded[laneIndex] = true;
            if (laneIndex < _wellDyeRenderers.Length && _wellDyeRenderers[laneIndex] != null)
            {
                _wellDyeRenderers[laneIndex].material.color = new Color(0.18f, 0.55f, 0.98f, 1f);
            }
            ForensicAudioManager.Instance?.PlayMicropipetteClick();

            int loadedCount = 0;
            for (int i = 0; i < _wellsLoaded.Length; i++)
                if (_wellsLoaded[i]) loadedCount++;

            if (loadedCount >= _wellsLoaded.Length)
            {
                LoadSamplesWithMicropipette();
            }
            else
            {
                string label = GetLaneName(laneIndex);
                OnStationFeedback?.Invoke($"DNA dispensed into Well {laneIndex + 1} ({label}). {loadedCount}/4 wells loaded.");
            }
        }

        private static string GetLaneName(int laneIndex)
        {
            if (laneIndex == 0) return "Crime Scene";
            var suspects = GameStateManager.Instance?.activeCase?.suspects;
            return suspects != null && laneIndex <= suspects.Count
                ? suspects[laneIndex - 1].fullName
                : $"Suspect {laneIndex}";
        }

        private void ResetForNewCase()
        {
            LoadDnaProfiles();
            samplesLoaded = false;
            powerOn100V = false;
            migrationComplete = false;
            uvTransilluminatorOn = false;
            dnaSubmitted = false;
            _elapsed = 0f;

            for (int i = 0; i < _wellsLoaded.Length; i++)
            {
                _wellsLoaded[i] = false;
                if (i < _wellDyeRenderers.Length && _wellDyeRenderers[i] != null)
                    _wellDyeRenderers[i].material.color = EmptyWellColor;
            }

            if (cathodeBubbleParticles != null) cathodeBubbleParticles.Stop();
            if (anodeBubbleParticles != null) anodeBubbleParticles.Stop();
            UpdatePowerSwitchVisual();
            UpdateUVVisual();
            UpdateBandPositions(0f);
            OnGuideStateChanged?.Invoke();
        }

        public void LoadDnaProfiles()
        {
            var c = GameStateManager.Instance?.activeCase;
            if (c != null && c.suspects.Count >= 3)
            {
                int[] crimeDna = c.suspects[1].dnaFragmentSizesBp;
                foreach (var s in c.suspects)
                {
                    if (s.suspectId == c.dnaMatchingSuspectId)
                    {
                        crimeDna = s.dnaFragmentSizesBp;
                        break;
                    }
                }
                _laneFragments = new int[][]
                {
                    crimeDna,
                    c.suspects[0].dnaFragmentSizesBp,
                    c.suspects[1].dnaFragmentSizesBp,
                    c.suspects[2].dnaFragmentSizesBp
                };
            }
            else
            {
                _laneFragments = new int[][]
                {
                    new[] { 920, 610, 380, 190 },
                    new[] { 1000, 720, 440, 210 },
                    new[] { 920, 610, 380, 190 },
                    new[] { 850, 520, 310, 150 }
                };
            }
        }

        public void LoadSamplesWithMicropipette()
        {
            LoadDnaProfiles();
            samplesLoaded = true;
            migrationComplete = false;
            _elapsed = 0f;
            for (int i = 0; i < _wellsLoaded.Length; i++)
            {
                _wellsLoaded[i] = true;
                if (i < _wellDyeRenderers.Length && _wellDyeRenderers[i] != null)
                    _wellDyeRenderers[i].material.color = new Color(0.18f, 0.55f, 0.98f, 1f);
            }
            ForensicAudioManager.Instance?.PlayMicropipetteClick();
            UpdateBandPositions(0f);
            OnStationFeedback?.Invoke("All 4 DNA samples loaded into agarose wells! Flip the 100V DC Power switch.");
            OnGuideStateChanged?.Invoke();
        }

        public void TogglePowerSupply100V()
        {
            if (!samplesLoaded)
            {
                OnStationFeedback?.Invoke("Load DNA into the 4 agarose wells with the Micropipette first!");
                return;
            }

            powerOn100V = !powerOn100V;
            if (cathodeBubbleParticles != null)
            {
                if (powerOn100V) cathodeBubbleParticles.Play();
                else cathodeBubbleParticles.Stop();
            }
            if (anodeBubbleParticles != null)
            {
                if (powerOn100V) anodeBubbleParticles.Play();
                else anodeBubbleParticles.Stop();
            }

            UpdatePowerSwitchVisual();
            ForensicAudioManager.Instance?.PlayUVClick();
            OnStationFeedback?.Invoke(powerOn100V
                ? "100V DC applied! Bubbles rising at both electrodes as DNA migrates toward (+) Red Anode."
                : "DC Power Supply switched OFF.");
            OnGuideStateChanged?.Invoke();
        }

        private void UpdatePowerSwitchVisual()
        {
            if (dcToggleSwitchTransform != null)
            {
                dcToggleSwitchTransform.localRotation = Quaternion.Euler(powerOn100V ? -35f : 35f, 0f, 0f);
            }
            if (_powerLedRenderer != null)
            {
                Color ledColor = powerOn100V ? new Color(0.1f, 0.95f, 0.35f) : new Color(0.65f, 0.1f, 0.1f);
                _powerLedRenderer.material.color = ledColor;
                if (_powerLedRenderer.material.HasProperty("_EmissionColor"))
                {
                    _powerLedRenderer.material.EnableKeyword("_EMISSION");
                    _powerLedRenderer.material.SetColor("_EmissionColor", ledColor * (powerOn100V ? 2.4f : 0.4f));
                }
            }
        }

        public void ToggleUVTransilluminator()
        {
            uvTransilluminatorOn = !uvTransilluminatorOn;
            UpdateUVVisual();
            ForensicAudioManager.Instance?.PlayUVClick();
            ForensicAudioManager.Instance?.SetUVHumLoop(uvTransilluminatorOn);

            OnStationFeedback?.Invoke(uvTransilluminatorOn
                ? "UV Transilluminator ON: Ethidium-bromide DNA bands glowing bright orange!"
                : "UV Transilluminator OFF.");
            OnGuideStateChanged?.Invoke();
        }

        private void UpdateUVVisual()
        {
            if (uvTransilluminatorLight != null) uvTransilluminatorLight.enabled = uvTransilluminatorOn;
            if (_uvGlowPlateRenderer != null)
            {
                Color uvCol = uvTransilluminatorOn ? new Color(0.42f, 0.15f, 0.85f) : new Color(0.12f, 0.10f, 0.22f);
                _uvGlowPlateRenderer.material.color = uvCol;
                if (_uvGlowPlateRenderer.material.HasProperty("_EmissionColor"))
                {
                    _uvGlowPlateRenderer.material.EnableKeyword("_EMISSION");
                    _uvGlowPlateRenderer.material.SetColor("_EmissionColor", uvTransilluminatorOn ? uvCol * 1.6f : Color.black);
                }
            }
            SetBandsVisible(uvTransilluminatorOn);
        }

        private void Update()
        {
            if (!powerOn100V || migrationComplete) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / migrationDuration);
            UpdateBandPositions(t);

            if (t >= 1f)
            {
                migrationComplete = true;
                powerOn100V = false;
                UpdatePowerSwitchVisual();
                if (cathodeBubbleParticles != null) cathodeBubbleParticles.Stop();
                if (anodeBubbleParticles != null) anodeBubbleParticles.Stop();
                // Auto-enable UV or prompt user clearly
                ForensicAudioManager.Instance?.PlayEvidenceTagged();
                OnStationFeedback?.Invoke("DNA migration complete! Turn ON the UV Transilluminator to see the glowing bands.");
                OnGuideStateChanged?.Invoke();
            }
        }

        private void UpdateBandPositions(float progress)
        {
            if (gelLanes == null || _laneFragments == null) return;
            for (int lane = 0; lane < gelLanes.Length; lane++)
            {
                if (gelLanes[lane] == null) continue;
                for (int b = 0; b < 4; b++)
                {
                    Transform band = gelLanes[lane].Find($"DNABand_{b}");
                    if (band == null) continue;
                    int bp = _laneFragments[lane][b];
                    float speedFactor = Mathf.Clamp(1.15f - Mathf.Log10(Mathf.Max(50, bp)) * 0.28f, 0.12f, 0.95f);
                    float zOffset = speedFactor * progress * gelLengthUnits;
                    band.localPosition = new Vector3(0f, 0.008f, -zOffset);
                }
            }
        }

        private void SetBandsVisible(bool visible)
        {
            if (gelLanes == null) return;
            Color glow = visible ? new Color(1.0f, 0.48f, 0.08f, 1f) : new Color(0.2f, 0.2f, 0.25f, 0.15f);
            for (int lane = 0; lane < gelLanes.Length; lane++)
            {
                if (gelLanes[lane] == null) continue;
                for (int b = 0; b < 4; b++)
                {
                    Transform band = gelLanes[lane].Find($"DNABand_{b}");
                    if (band == null) continue;
                    var r = band.GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.material.color = glow;
                        if (r.material.HasProperty("_EmissionColor"))
                        {
                            r.material.EnableKeyword("_EMISSION");
                            r.material.SetColor("_EmissionColor", visible ? glow * 3.2f : Color.black);
                        }
                    }
                }
            }
        }

        public bool SubmitDnaMatch(string suspectId)
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsReadyForLab("ev_dna_swab", out string notReady))
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                OnStationFeedback?.Invoke(notReady);
                return false;
            }

            if (!migrationComplete)
            {
                OnStationFeedback?.Invoke("Run the 100V electrophoresis until migration completes first!");
                return false;
            }

            var gm = GameStateManager.Instance;
            string target = gm?.activeCase?.dnaMatchingSuspectId ?? "suspect_marcus";
            if (suspectId == target)
            {
                dnaSubmitted = true;
                string suspectName = gm != null ? gm.GetSuspectName(suspectId) : "Suspect";
                gm?.CompleteEvidenceAnalysis("ev_dna_swab", suspectId);
                OnStationFeedback?.Invoke($"DNA MATCH CONFIRMED! Crime scene band pattern matches {suspectName}.");
                OnGuideStateChanged?.Invoke();
                return true;
            }

            gm?.RecordWrongGuessPenalty();
            OnStationFeedback?.Invoke("DNA profile mismatch! Compare Lane 0 (Crime Scene) with Suspect Lanes.");
            return false;
        }

        public LabStationGuideSnapshot GetGuideSnapshot()
        {
            int step = 0;
            Transform target = micropipetteTransform;
            string hint = "TAP / DRAG TO WELLS";
            string happening = "DNA is invisible and mixed together. Use the Micropipette to load all 4 DNA samples into the agarose gel wells.";

            if (!samplesLoaded)
            {
                step = 0;
                target = micropipetteTransform;
                hint = "LOAD DNA WELLS";
                happening = "Use the Micropipette (or tap Step 1) to load Crime Scene and Suspect DNA into the gel wells.";
            }
            else if (samplesLoaded && !migrationComplete && !powerOn100V)
            {
                step = 1;
                target = dcPowerSupplyTransform;
                hint = "TAP 100V SWITCH";
                happening = "Samples loaded! Turn ON the 100V DC Power Supply to pull the negatively charged DNA through the gel.";
            }
            else if (powerOn100V && !migrationComplete)
            {
                step = 1;
                target = dcPowerSupplyTransform;
                hint = "MIGRATING...";
                happening = "100V electricity pulls negatively charged DNA toward the (+) Red Anode—smaller pieces slip through the gel faster!";
            }
            else if (migrationComplete && !uvTransilluminatorOn)
            {
                step = 2;
                target = null;
                hint = "TURN ON UV LIGHT";
                happening = "Migration complete! Turn ON the UV Transilluminator on the right to make the ethidium-bromide DNA bands glow.";
            }
            else if (migrationComplete && !dnaSubmitted)
            {
                step = 2;
                target = null;
                hint = "MATCH DNA BANDS";
                happening = "Look at the glowing orange DNA bars! Match Lane 1 (Crime Scene) to the suspect with the exact same barcode pattern.";
            }
            else
            {
                step = 3;
                target = null;
                hint = "COMPLETE";
                happening = "DNA match confirmed! Every person (except identical twins) has a unique DNA band pattern.";
            }

            return new LabStationGuideSnapshot
            {
                station = LabStationType.GelElectrophoresis,
                stationTitle = "DNA Gel Electrophoresis",
                activeStepIndex = step,
                stepTitles = new[]
                {
                    "Load DNA into Gel Wells",
                    "Switch ON 100V DC Power",
                    "View UV Glow & Match Suspect"
                },
                whatIsHappening = happening,
                whyDoesThisMatter = "Gel electrophoresis acts like a molecular sieve. It turns a tiny invisible DNA swab into a glowing barcode that uniquely identifies who was at the crime scene.",
                targetObject = target,
                targetActionHint = hint
            };
        }
    }
}
