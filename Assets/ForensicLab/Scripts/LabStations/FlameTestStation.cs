using System;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Station B: Toxicology Flame & Acid Test (Chemistry).
    /// Features a multi-layered glowing 3D Bunsen flame (inner blue cone + outer oxidizing cone)
    /// that shifts to Emerald Green (Cu2+) with rising spark particles, animated HCl drops with
    /// CO2 effervescent bubbles, and a smoothly transitioning 3D pH Litmus strip.
    /// </summary>
    public class FlameTestStation : MonoBehaviour, ILabStationGuided
    {
        [Header("3D References")]
        public ParticleSystem bunsenFlameParticles;
        public Light flamePointLight;
        public Transform wireLoopTransform;
        public Renderer litmusStripRenderer;
        public ParticleSystem acidFizzParticles;
        public Transform bunsenBurnerTransform;
        public Transform watchGlassTransform;
        public Transform hclDropperTransform;
        public ParticleSystem hclDropParticles;

        [Header("State")]
        public bool burnerOn = false;
        public bool loopHasSample = false;
        public bool flameTested = false;
        public bool litmusTested = false;
        public bool acidTested = false;
        public bool ionSubmitted = false;

        public event Action<string> OnStationFeedback;
        public event Action OnGuideStateChanged;

        private readonly Color _defaultFlameColor = new Color(0.15f, 0.58f, 1.0f);
        private Vector3 _loopRestPos = new Vector3(-0.18f, 0.08f, 0f);
        private Vector3 _loopFlamePos = new Vector3(0f, 0.22f, 0f);

        private LabDraggable3D _loopDraggable;
        private LabDraggable3D _hclDraggable;
        private LabDraggable3D _burnerClickable;
        private LabDraggable3D _litmusClickable;

        private float _flameHoldTime = 0f;
        private float _pourHoldTime = 0f;
        private bool _isLoopInFlame = false;
        private bool _isPouringAcid = false;
        private Quaternion _hclRestRot;

        // Multi-layered 3D flame cones + sparks + smooth litmus color
        private Transform _innerFlameCone;
        private Transform _outerFlameCone;
        private Material _innerFlameMat;
        private Material _outerFlameMat;
        private ParticleSystem _flameSparks;
        private Color _currentOuterFlameColor;
        private Color _targetOuterFlameColor;
        private Color _targetLitmusColor = Color.white;
        private Color _currentLitmusColor = Color.white;
        private Color _initialLitmusColor = Color.white;

        private void Start()
        {
            AutoBindReferences();
            if (wireLoopTransform != null) _loopRestPos = wireLoopTransform.localPosition;
            if (hclDropperTransform != null) _hclRestRot = hclDropperTransform.localRotation;

            BuildMultiLayeredFlame();
            foreach (var ps in new[] { bunsenFlameParticles, acidFizzParticles, hclDropParticles, _flameSparks })
                CrimeScene.CrimeSceneToolController.MakeParticlesSoft(ps);
            BuildPowderMound();
            AttachWorldLabels();

            _currentOuterFlameColor = _defaultFlameColor;
            _targetOuterFlameColor = _defaultFlameColor;
            ApplyFlameColor(_defaultFlameColor);
            SetFlameActive(false);

            if (acidFizzParticles != null) acidFizzParticles.Stop();
            if (hclDropParticles != null) hclDropParticles.Stop();
            if (litmusStripRenderer != null) _currentLitmusColor = litmusStripRenderer.material.color;
            _targetLitmusColor = _currentLitmusColor;
            _initialLitmusColor = _currentLitmusColor;

            Setup3DInteractions();
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnCaseChanged += _ => ResetForNewCase();
            }
            OnGuideStateChanged?.Invoke();
        }

        private void AutoBindReferences()
        {
            if (bunsenBurnerTransform == null) bunsenBurnerTransform = FindChildContaining("BunsenBurner");
            if (watchGlassTransform == null) watchGlassTransform = FindChildContaining("WatchGlass");
            if (hclDropperTransform == null) hclDropperTransform = FindChildContaining("HClDropperBottle");

            if (hclDropperTransform != null && hclDropParticles == null)
            {
                var dropGo = new GameObject("HClDropParticles");
                dropGo.transform.SetParent(hclDropperTransform, false);
                dropGo.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                hclDropParticles = dropGo.AddComponent<ParticleSystem>();
                var main = hclDropParticles.main;
                main.startColor = new Color(0.75f, 0.94f, 1f, 0.90f);
                main.startSize = 0.014f;
                main.startSpeed = 0.38f;
                main.startLifetime = 0.42f;
                main.gravityModifier = 0.9f;
                main.loop = true;
                main.playOnAwake = false;
                var shape = hclDropParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 5f;
                shape.radius = 0.004f;
                var psr = dropGo.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"))
                {
                    color = new Color(0.75f, 0.94f, 1f, 0.90f)
                };
            }
        }

        private void BuildMultiLayeredFlame()
        {
            Vector3 flameBase = bunsenFlameParticles != null
                ? bunsenFlameParticles.transform.localPosition
                : new Vector3(0f, 0.21f, 0f);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");

            // Inner reducing blue cone (hot core)
            var innerGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            innerGo.name = "InnerBlueFlameCone";
            innerGo.transform.SetParent(transform, false);
            innerGo.transform.localPosition = flameBase + new Vector3(0f, 0.025f, 0f);
            innerGo.transform.localScale = new Vector3(0.022f, 0.036f, 0.022f);
            Destroy(innerGo.GetComponent<Collider>());
            _innerFlameMat = CreateTransparentGlowMat(unlit, new Color(0.25f, 0.78f, 1.0f, 0.92f));
            innerGo.GetComponent<Renderer>().sharedMaterial = _innerFlameMat;
            _innerFlameCone = innerGo.transform;

            // Outer oxidizing cone (shifts to Emerald Green / Na Yellow / K Lilac / Ca Red)
            var outerGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            outerGo.name = "OuterOxidizingFlameCone";
            outerGo.transform.SetParent(transform, false);
            outerGo.transform.localPosition = flameBase + new Vector3(0f, 0.045f, 0f);
            outerGo.transform.localScale = new Vector3(0.042f, 0.068f, 0.042f);
            Destroy(outerGo.GetComponent<Collider>());
            _outerFlameMat = CreateTransparentGlowMat(unlit, new Color(0.15f, 0.58f, 1.0f, 0.48f));
            outerGo.GetComponent<Renderer>().sharedMaterial = _outerFlameMat;
            _outerFlameCone = outerGo.transform;

            // Rising spark particles when wire loop excites metal ions
            var sparkGo = new GameObject("FlameIonSparks");
            sparkGo.transform.SetParent(transform, false);
            sparkGo.transform.localPosition = flameBase + new Vector3(0f, 0.03f, 0f);
            _flameSparks = sparkGo.AddComponent<ParticleSystem>();
            var sm = _flameSparks.main;
            sm.startColor = new Color(0.15f, 1f, 0.48f, 1f);
            sm.startSize = 0.008f;
            sm.startSpeed = 0.45f;
            sm.startLifetime = 0.55f;
            sm.gravityModifier = -0.15f;
            sm.loop = true;
            sm.playOnAwake = false;
            var em = _flameSparks.emission;
            em.rateOverTime = 24f;
            var ss = _flameSparks.shape;
            ss.shapeType = ParticleSystemShapeType.Cone;
            ss.angle = 18f;
            ss.radius = 0.012f;
            var spsr = sparkGo.GetComponent<ParticleSystemRenderer>();
            spsr.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"))
            {
                color = new Color(0.2f, 1f, 0.5f, 1f)
            };
            _flameSparks.Stop();
        }

        private void BuildPowderMound()
        {
            if (watchGlassTransform == null || transform.Find("MysteryPowderMound") != null) return;
            var mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mound.name = "MysteryPowderMound";
            mound.transform.SetParent(transform, false);
            mound.transform.localPosition = watchGlassTransform.localPosition + new Vector3(0f, 0.015f, 0f);
            mound.transform.localScale = new Vector3(0.065f, 0.022f, 0.065f);
            Destroy(mound.GetComponent<Collider>());
            mound.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(0.86f, 0.92f, 0.90f)
            };
        }

        private static Material CreateTransparentGlowMat(Shader shader, Color col)
        {
            var m = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3100;
            m.color = col;
            return m;
        }

        private void AttachWorldLabels()
        {
            LabWorldLabel3D.Attach(bunsenBurnerTransform, "Bunsen Burner", new Vector3(0f, 0.28f, 0f), LabStationType.FlameTest);
            LabWorldLabel3D.Attach(watchGlassTransform, "Mystery Powder", new Vector3(0f, 0.14f, 0f), LabStationType.FlameTest);
            LabWorldLabel3D.Attach(wireLoopTransform, "Wire Loop", new Vector3(0f, 0.16f, 0f), LabStationType.FlameTest);
            LabWorldLabel3D.Attach(hclDropperTransform, "HCl Acid Bottle", new Vector3(0f, 0.20f, 0f), LabStationType.FlameTest);
            if (litmusStripRenderer != null)
                LabWorldLabel3D.Attach(litmusStripRenderer.transform, "pH Litmus Strip", new Vector3(0f, 0.12f, 0f), LabStationType.FlameTest);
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

        private void Setup3DInteractions()
        {
            if (bunsenBurnerTransform != null)
            {
                _burnerClickable = bunsenBurnerTransform.GetComponent<LabDraggable3D>()
                    ?? bunsenBurnerTransform.gameObject.AddComponent<LabDraggable3D>();
                _burnerClickable.dragMode = LabDragMode.ClickOnly;
                _burnerClickable.EnsureCollider(0.06f);
                _burnerClickable.OnClicked += ToggleBurner;
            }

            if (wireLoopTransform != null)
            {
                _loopDraggable = wireLoopTransform.GetComponent<LabDraggable3D>()
                    ?? wireLoopTransform.gameObject.AddComponent<LabDraggable3D>();
                _loopDraggable.dragMode = LabDragMode.PlaneXZ;
                _loopDraggable.dragLiftY = 0.10f;
                _loopDraggable.returnToRestOnRelease = true;
                _loopDraggable.clampLocalBounds = true;
                _loopDraggable.localMin = new Vector3(-0.35f, 0.02f, -0.25f);
                _loopDraggable.localMax = new Vector3(0.35f, 0.32f, 0.25f);
                _loopDraggable.CaptureRestPose();
                _loopDraggable.EnsureCollider(0.05f);

                _loopDraggable.OnDragMoved += HandleLoopDragged;
                _loopDraggable.OnDragEnded += _ => EndLoopDrag();
            }

            if (hclDropperTransform != null)
            {
                _hclDraggable = hclDropperTransform.GetComponent<LabDraggable3D>()
                    ?? hclDropperTransform.gameObject.AddComponent<LabDraggable3D>();
                _hclDraggable.dragMode = LabDragMode.PlaneXZ;
                _hclDraggable.dragLiftY = 0.14f;
                _hclDraggable.returnToRestOnRelease = true;
                _hclDraggable.clampLocalBounds = true;
                _hclDraggable.localMin = new Vector3(-0.38f, 0.0f, -0.25f);
                _hclDraggable.localMax = new Vector3(0.38f, 0.30f, 0.25f);
                _hclDraggable.CaptureRestPose();
                _hclDraggable.EnsureCollider(0.05f);

                _hclDraggable.OnDragMoved += HandleHclDragged;
                _hclDraggable.OnDragEnded += _ => EndHclDrag();
            }

            if (litmusStripRenderer != null)
            {
                _litmusClickable = litmusStripRenderer.GetComponent<LabDraggable3D>()
                    ?? litmusStripRenderer.gameObject.AddComponent<LabDraggable3D>();
                _litmusClickable.dragMode = LabDragMode.ClickOnly;
                _litmusClickable.EnsureCollider(0.04f);
                _litmusClickable.OnClicked += TestLitmusPH;
            }
        }

        private void Update()
        {
            // Flicker multi-layered 3D flame cones smoothly
            if (burnerOn && _innerFlameCone != null && _outerFlameCone != null)
            {
                float f1 = 1f + 0.08f * Mathf.Sin(Time.time * 24f);
                float f2 = 1f + 0.12f * Mathf.Cos(Time.time * 18f);
                _innerFlameCone.localScale = new Vector3(0.022f * f1, 0.036f * f2, 0.022f * f1);
                _outerFlameCone.localScale = new Vector3(0.042f * f2, 0.068f * f1, 0.042f * f2);
            }

            _currentOuterFlameColor = Color.Lerp(_currentOuterFlameColor, _targetOuterFlameColor, Time.deltaTime * 8f);
            if (_outerFlameMat != null)
            {
                Color oc = _currentOuterFlameColor;
                oc.a = 0.55f;
                _outerFlameMat.color = oc;
            }
            if (flamePointLight != null) flamePointLight.color = _currentOuterFlameColor;

            // Smooth 3D pH Litmus strip color transition
            if (litmusStripRenderer != null)
            {
                _currentLitmusColor = Color.Lerp(_currentLitmusColor, _targetLitmusColor, Time.deltaTime * 5f);
                litmusStripRenderer.material.color = _currentLitmusColor;
            }
        }

        private void SetFlameActive(bool active)
        {
            if (_innerFlameCone != null) _innerFlameCone.gameObject.SetActive(active);
            if (_outerFlameCone != null) _outerFlameCone.gameObject.SetActive(active);
            if (bunsenFlameParticles != null)
            {
                if (active) bunsenFlameParticles.Play();
                else bunsenFlameParticles.Stop();
            }
            if (flamePointLight != null) flamePointLight.enabled = active;
            if (!active && _flameSparks != null) _flameSparks.Stop();
        }

        private void HandleLoopDragged(Vector3 worldPos)
        {
            if (watchGlassTransform != null)
            {
                float distWatch = Vector2.Distance(
                    new Vector2(worldPos.x, worldPos.z),
                    new Vector2(watchGlassTransform.position.x, watchGlassTransform.position.z));
                if (distWatch < 0.12f && !loopHasSample)
                {
                    DipWireLoopInPowder(keepCurrentPosition: true);
                }
            }

            if (bunsenFlameParticles != null)
            {
                Vector3 flamePos = bunsenFlameParticles.transform.position;
                float distFlameXZ = Vector2.Distance(
                    new Vector2(worldPos.x, worldPos.z),
                    new Vector2(flamePos.x, flamePos.z));

                if (distFlameXZ < 0.12f)
                {
                    Vector3 p = wireLoopTransform.position;
                    p.y = Mathf.Lerp(p.y, flamePos.y, Time.deltaTime * 16f);
                    wireLoopTransform.position = p;

                    if (!burnerOn)
                    {
                        if (!_isLoopInFlame) OnStationFeedback?.Invoke("Tap the Bunsen Burner to ignite the flame first!");
                        _isLoopInFlame = true;
                        return;
                    }

                    if (!loopHasSample)
                    {
                        if (!_isLoopInFlame) OnStationFeedback?.Invoke("Drag the wire loop into the WatchGlass powder first!");
                        _isLoopInFlame = true;
                        return;
                    }

                    _isLoopInFlame = true;
                    _flameHoldTime += Time.deltaTime;
                    ChemicalIonType mysteryIon = GameStateManager.Instance?.activeCase?.toxicologyParams.mysteryIon ?? ChemicalIonType.Copper_Cu;
                    Color ionColor = GetIonFlameColor(mysteryIon);
                    ApplyFlameColor(ionColor);
                    if (_flameSparks != null && !_flameSparks.isPlaying)
                    {
                        var sm = _flameSparks.main;
                        sm.startColor = ionColor;
                        _flameSparks.Play();
                    }

                    if (!flameTested && _flameHoldTime >= 0.25f)
                    {
                        flameTested = true;
                        ForensicAudioManager.Instance?.PlayEvidenceTagged();
                        OnStationFeedback?.Invoke($"Atomic Emission Observed! Flame shifted to {GetIonColorDescription(mysteryIon)}.");
                        OnGuideStateChanged?.Invoke();
                    }
                    return;
                }
            }

            if (_isLoopInFlame)
            {
                _isLoopInFlame = false;
                if (_flameSparks != null) _flameSparks.Stop();
                if (burnerOn && !flameTested) ApplyFlameColor(_defaultFlameColor);
            }
        }

        private void EndLoopDrag()
        {
            _isLoopInFlame = false;
            _flameHoldTime = 0f;
            if (_flameSparks != null) _flameSparks.Stop();
            if (burnerOn && !flameTested) ApplyFlameColor(_defaultFlameColor);
        }

        private void HandleHclDragged(Vector3 worldPos)
        {
            if (watchGlassTransform == null || hclDropperTransform == null) return;

            float distWatch = Vector2.Distance(
                new Vector2(worldPos.x, worldPos.z),
                new Vector2(watchGlassTransform.position.x, watchGlassTransform.position.z));

            if (distWatch < 0.14f)
            {
                Quaternion tiltTarget = _hclRestRot * Quaternion.Euler(0f, 0f, 125f);
                hclDropperTransform.localRotation = Quaternion.Slerp(hclDropperTransform.localRotation, tiltTarget, Time.deltaTime * 12f);

                if (!_isPouringAcid)
                {
                    _isPouringAcid = true;
                    if (hclDropParticles != null) hclDropParticles.Play();
                }

                _pourHoldTime += Time.deltaTime;
                if (!acidTested && _pourHoldTime >= 0.35f)
                {
                    DropHydrochloricAcid();
                }
            }
            else
            {
                hclDropperTransform.localRotation = Quaternion.Slerp(hclDropperTransform.localRotation, _hclRestRot, Time.deltaTime * 10f);
                if (_isPouringAcid)
                {
                    _isPouringAcid = false;
                    if (hclDropParticles != null) hclDropParticles.Stop();
                }
            }
        }

        private void EndHclDrag()
        {
            _isPouringAcid = false;
            _pourHoldTime = 0f;
            if (hclDropParticles != null) hclDropParticles.Stop();
        }

        private void ResetForNewCase()
        {
            burnerOn = false;
            loopHasSample = false;
            flameTested = false;
            litmusTested = false;
            acidTested = false;
            ionSubmitted = false;
            _isLoopInFlame = false;
            _flameHoldTime = 0f;

            SetFlameActive(false);
            ForensicAudioManager.Instance?.SetBunsenBurnerLoop(false);
            ApplyFlameColor(_defaultFlameColor);
            _currentOuterFlameColor = _defaultFlameColor;
            _currentLitmusColor = _initialLitmusColor;
            _targetLitmusColor = _initialLitmusColor;
            if (litmusStripRenderer != null) litmusStripRenderer.material.color = _initialLitmusColor;

            if (wireLoopTransform != null) wireLoopTransform.localPosition = _loopRestPos;
            EndHclDrag();
            if (hclDropperTransform != null) hclDropperTransform.localRotation = _hclRestRot;
            if (acidFizzParticles != null) acidFizzParticles.Stop();
            OnGuideStateChanged?.Invoke();
        }

        public void ToggleBurner()
        {
            burnerOn = !burnerOn;
            SetFlameActive(burnerOn);
            ForensicAudioManager.Instance?.SetBunsenBurnerLoop(burnerOn);

            if (!burnerOn) ApplyFlameColor(_defaultFlameColor);
            OnStationFeedback?.Invoke(burnerOn ? "Bunsen Burner ignited (blue inner & outer oxidizing flame)." : "Bunsen Burner turned off.");
            OnGuideStateChanged?.Invoke();
        }

        public void DipWireLoopInPowder() => DipWireLoopInPowder(false);

        private void DipWireLoopInPowder(bool keepCurrentPosition)
        {
            loopHasSample = true;
            ForensicAudioManager.Instance?.PlayMicropipetteClick();
            if (!keepCurrentPosition && wireLoopTransform != null)
                wireLoopTransform.localPosition = _loopRestPos;
            OnStationFeedback?.Invoke("Wire loop coated with mystery powder. Hold it inside the Bunsen flame!");
            OnGuideStateChanged?.Invoke();
        }

        public void HoldLoopOverFlame()
        {
            if (!burnerOn)
            {
                OnStationFeedback?.Invoke("Ignite the Bunsen Burner first!");
                return;
            }
            if (!loopHasSample)
            {
                OnStationFeedback?.Invoke("Dip the wire loop into the mystery powder first!");
                return;
            }

            flameTested = true;
            if (wireLoopTransform != null) wireLoopTransform.localPosition = _loopFlamePos;

            ChemicalIonType mysteryIon = GameStateManager.Instance?.activeCase?.toxicologyParams.mysteryIon ?? ChemicalIonType.Copper_Cu;
            Color ionColor = GetIonFlameColor(mysteryIon);
            ApplyFlameColor(ionColor);
            if (_flameSparks != null)
            {
                var sm = _flameSparks.main;
                sm.startColor = ionColor;
                _flameSparks.Play();
            }

            ForensicAudioManager.Instance?.PlayEvidenceTagged();
            OnStationFeedback?.Invoke($"Atomic Emission Observed! Flame shifted to {GetIonColorDescription(mysteryIon)}.");
            OnGuideStateChanged?.Invoke();
        }

        public void TestLitmusPH()
        {
            litmusTested = true;
            float ph = GameStateManager.Instance?.activeCase?.toxicologyParams.samplePh ?? 5.4f;
            if (ph > 7.5f)
                _targetLitmusColor = new Color(0.28f, 0.35f, 0.92f);
            else if (ph < 6.5f)
                _targetLitmusColor = new Color(0.95f, 0.45f, 0.15f);
            else
                _targetLitmusColor = new Color(0.25f, 0.80f, 0.42f);

            ForensicAudioManager.Instance?.PlayMicropipetteClick();
            string phType = ph > 7.5f ? "Alkaline / Basic Alkaloid" : (ph < 6.5f ? "Mildly Acidic" : "Neutral");
            string stripColor = ph > 7.5f ? "Royal Blue-Violet" : (ph < 6.5f ? "Amber-Orange" : "Emerald Green");
            OnStationFeedback?.Invoke($"pH Litmus Strip shifting to {stripColor} (pH {ph:F1} — {phType}).");
            OnGuideStateChanged?.Invoke();
        }

        public void DropHydrochloricAcid()
        {
            acidTested = true;
            bool fizzes = GameStateManager.Instance?.activeCase?.toxicologyParams.fizzesWithAcid ?? true;
            if (hclDropParticles != null)
            {
                hclDropParticles.Play();
            }
            if (fizzes && acidFizzParticles != null)
            {
                acidFizzParticles.Play();
            }
            ForensicAudioManager.Instance?.PlayLuminolSpray();
            OnStationFeedback?.Invoke(fizzes
                ? "Vigorous CO2 effervescence (fizzing)! Confirms Carbonate (CO3^2-) salt."
                : "No gas evolution observed (consistent with non-carbonate alkaloid).");
            OnGuideStateChanged?.Invoke();
        }

        public bool SubmitIonIdentification(ChemicalIonType guessedIon)
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsReadyForLab("ev_copper_powder", out string notReady))
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                OnStationFeedback?.Invoke(notReady);
                return false;
            }

            if (!flameTested)
            {
                OnStationFeedback?.Invoke("Perform the Flame Test before submitting your chemical identification!");
                return false;
            }

            var gm = GameStateManager.Instance;
            ChemicalIonType actual = gm?.activeCase?.toxicologyParams.mysteryIon ?? ChemicalIonType.Copper_Cu;
            if (guessedIon == actual)
            {
                ionSubmitted = true;
                string suspect = gm?.activeCase?.toxicologyParams.matchingSuspectId ?? "suspect_marcus";
                string suspectName = gm != null ? gm.GetSuspectName(suspect) : "Suspect";
                gm?.CompleteEvidenceAnalysis("ev_copper_powder", suspect);
                OnStationFeedback?.Invoke($"TOXICOLOGY CONFIRMED! {actual} ({GetIonColorDescription(actual)}) matches {suspectName}'s residue.");
                OnGuideStateChanged?.Invoke();
                return true;
            }

            gm?.RecordWrongGuessPenalty();
            string hint = gm != null && gm.IsFormulaCoachEnabled
                ? " Recall: Na+ = Yellow-Orange, Cu2+ = Emerald Green, K+ = Lilac, Ca2+ = Brick Red."
                : " Review your flame emission observation.";
            OnStationFeedback?.Invoke($"Incorrect ion!{hint}");
            return false;
        }

        public static Color GetIonFlameColor(ChemicalIonType ion)
        {
            return ion switch
            {
                ChemicalIonType.Sodium_Na => new Color(1.0f, 0.65f, 0.05f),
                ChemicalIonType.Copper_Cu => new Color(0.08f, 0.95f, 0.42f),
                ChemicalIonType.Potassium_K => new Color(0.75f, 0.40f, 0.98f),
                ChemicalIonType.Calcium_Ca => new Color(0.95f, 0.22f, 0.12f),
                _ => Color.cyan
            };
        }

        public static string GetIonColorDescription(ChemicalIonType ion)
        {
            return ion switch
            {
                ChemicalIonType.Sodium_Na => "Bright Yellow-Orange",
                ChemicalIonType.Copper_Cu => "Emerald Green",
                ChemicalIonType.Potassium_K => "Lilac / Violet",
                ChemicalIonType.Calcium_Ca => "Brick Red",
                _ => "Unknown"
            };
        }

        private void ApplyFlameColor(Color color)
        {
            _targetOuterFlameColor = color;
            if (bunsenFlameParticles != null)
            {
                var main = bunsenFlameParticles.main;
                main.startColor = color;
            }
            if (flamePointLight != null)
            {
                flamePointLight.color = color;
            }
        }

        public LabStationGuideSnapshot GetGuideSnapshot()
        {
            int step = 0;
            Transform target = bunsenBurnerTransform;
            string hint = "TAP TO IGNITE";
            string happening = "Tap the Bunsen Burner to light a hot blue flame, then coat the Wire Loop in the mystery powder.";

            if (!burnerOn)
            {
                step = 0;
                target = bunsenBurnerTransform;
                hint = "TAP TO IGNITE";
                happening = "Start by tapping the Bunsen Burner to ignite the blue oxidizing flame.";
            }
            else if (!loopHasSample)
            {
                step = 0;
                target = wireLoopTransform;
                hint = "DRAG TO POWDER";
                happening = "Burner is lit! Drag the Wire Loop over the Mystery Powder Watch Glass to pick up a sample.";
            }
            else if (!flameTested)
            {
                step = 0;
                target = wireLoopTransform;
                hint = "HOLD IN FLAME";
                happening = "Now hold the coated Wire Loop inside the Bunsen flame to see what color light the atoms emit!";
            }
            else if (!acidTested)
            {
                step = 1;
                target = hclDropperTransform;
                hint = "DRAG OVER POWDER";
                happening = "Heat excites the metal electrons—when they relax, they emit a vivid colored flash! Next, drag the HCl Acid Bottle over the powder (and tap the Litmus Strip).";
            }
            else if (!ionSubmitted)
            {
                step = 2;
                target = null;
                hint = "SELECT CATION";
                happening = "HCl acid reacted with the powder, fizzing out CO2 gas bubbles! Now pick the matching metal ion from the flame color on the right.";
            }
            else
            {
                step = 3;
                target = null;
                hint = "COMPLETE";
                happening = "Toxicology complete! Every metal element has a unique flame-color signature.";
            }

            return new LabStationGuideSnapshot
            {
                station = LabStationType.FlameTest,
                stationTitle = "Flame & Acid Test",
                activeStepIndex = step,
                stepTitles = new[]
                {
                    "Ignite Burner & Flame-Test Powder",
                    "Drop HCl Acid & Check pH Litmus",
                    "Identify the Metal Cation"
                },
                whatIsHappening = happening,
                whyDoesThisMatter = "Metal salts burn with unmistakable colors (like fireworks!). Matching the powder's flame color and acid fizz links the residue directly to a suspect's lab.",
                targetObject = target,
                targetActionHint = hint
            };
        }
    }
}
