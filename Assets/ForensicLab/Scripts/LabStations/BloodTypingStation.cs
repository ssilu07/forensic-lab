using System;
using System.Collections;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Station D: Blood Typing & Serology (Immunology).
    /// Animates pipette drops falling into Anti-A, Anti-B, and Anti-Rh porcelain wells,
    /// visually transforming agglutinated wells from liquid red into 3D clumped granular particles
    /// while non-reactive wells remain smooth glossy liquid.
    /// </summary>
    public class BloodTypingStation : MonoBehaviour, ILabStationGuided
    {
        [Header("3D Slide Well References")]
        public Renderer antiAWellRenderer;
        public Renderer antiBWellRenderer;
        public Renderer antiRhWellRenderer;
        public GameObject antiAClumps;
        public GameObject antiBClumps;
        public GameObject antiRhClumps;
        public Transform bloodDropperTransform;

        [Header("State")]
        public BloodTypeEnum targetSampleBloodType = BloodTypeEnum.AB_Negative;
        public bool antiATested = false;
        public bool antiBTested = false;
        public bool antiRhTested = false;
        public bool bloodTypeSubmitted = false;

        public event Action<string> OnStationFeedback;
        public event Action OnGuideStateChanged;

        private readonly Color _smoothBloodColor = new Color(0.68f, 0.04f, 0.06f, 0.96f);
        private readonly Color _clumpedBloodColor = new Color(0.45f, 0.14f, 0.12f, 0.78f);
        private LabDraggable3D _dropperDraggable;
        private Quaternion _dropperRestRot;

        private void Start()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnCaseChanged += _ => ResetWells();
            }
            EnsureBloodDropper();
            AttachWorldLabels();
            ResetWells();
            Setup3DInteractions();
            OnGuideStateChanged?.Invoke();
        }

        private void EnsureBloodDropper()
        {
            if (bloodDropperTransform == null)
            {
                var existing = transform.Find("BloodSampleDropper");
                if (existing != null)
                {
                    bloodDropperTransform = existing;
                }
                else
                {
                    var dropperRoot = new GameObject("BloodSampleDropper");
                    dropperRoot.transform.SetParent(transform, false);
                    dropperRoot.transform.localPosition = new Vector3(-0.24f, 0.05f, 0.06f);

                    var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    body.name = "DropperTube";
                    body.transform.SetParent(dropperRoot.transform, false);
                    body.transform.localScale = new Vector3(0.022f, 0.055f, 0.022f);
                    body.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                    {
                        color = new Color(0.85f, 0.92f, 0.98f, 0.85f)
                    };

                    var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bulb.name = "DropperBloodBulb";
                    bulb.transform.SetParent(dropperRoot.transform, false);
                    bulb.transform.localPosition = new Vector3(0f, 0.055f, 0f);
                    bulb.transform.localScale = new Vector3(0.032f, 0.036f, 0.032f);
                    bulb.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                    {
                        color = new Color(0.68f, 0.04f, 0.06f)
                    };

                    bloodDropperTransform = dropperRoot.transform;
                }
            }
            _dropperRestRot = bloodDropperTransform.localRotation;
        }

        private void AttachWorldLabels()
        {
            LabWorldLabel3D.Attach(bloodDropperTransform, "Blood Dropper", new Vector3(0f, 0.16f, 0f), LabStationType.BloodTyping, new Color(0.95f, 0.25f, 0.28f));
            if (antiAWellRenderer != null)
                LabWorldLabel3D.Attach(antiAWellRenderer.transform, "Anti-A Well", new Vector3(0f, 0.09f, 0f), LabStationType.BloodTyping);
            if (antiBWellRenderer != null)
                LabWorldLabel3D.Attach(antiBWellRenderer.transform, "Anti-B Well", new Vector3(0f, 0.14f, 0f), LabStationType.BloodTyping);
            if (antiRhWellRenderer != null)
                LabWorldLabel3D.Attach(antiRhWellRenderer.transform, "Anti-Rh Well", new Vector3(0f, 0.09f, 0f), LabStationType.BloodTyping);
        }

        private void Setup3DInteractions()
        {
            if (bloodDropperTransform != null)
            {
                _dropperDraggable = bloodDropperTransform.GetComponent<LabDraggable3D>()
                    ?? bloodDropperTransform.gameObject.AddComponent<LabDraggable3D>();
                _dropperDraggable.dragMode = LabDragMode.PlaneXZ;
                _dropperDraggable.dragLiftY = 0.08f;
                _dropperDraggable.returnToRestOnRelease = true;
                _dropperDraggable.clampLocalBounds = true;
                _dropperDraggable.localMin = new Vector3(-0.35f, 0f, -0.22f);
                _dropperDraggable.localMax = new Vector3(0.35f, 0.25f, 0.22f);
                _dropperDraggable.CaptureRestPose();
                _dropperDraggable.EnsureCollider(0.05f);

                _dropperDraggable.OnDragMoved += HandleDropperDragged;
                _dropperDraggable.OnDragEnded += _ =>
                {
                    if (bloodDropperTransform != null)
                        bloodDropperTransform.localRotation = _dropperRestRot;
                };
            }

            BindWellClick(antiAWellRenderer, DropBloodOnAntiA);
            BindWellClick(antiBWellRenderer, DropBloodOnAntiB);
            BindWellClick(antiRhWellRenderer, DropBloodOnAntiRh);
        }

        private void BindWellClick(Renderer wellRenderer, Action onClick)
        {
            if (wellRenderer == null) return;
            var click = wellRenderer.GetComponent<LabDraggable3D>()
                ?? wellRenderer.gameObject.AddComponent<LabDraggable3D>();
            click.dragMode = LabDragMode.ClickOnly;
            click.EnsureCollider(0.05f);
            click.OnClicked += onClick;
        }

        private void HandleDropperDragged(Vector3 worldPos)
        {
            bool overAny = false;
            if (!antiATested && IsOverWell(worldPos, antiAWellRenderer))
            {
                DropBloodOnAntiA();
                overAny = true;
            }
            else if (!antiBTested && IsOverWell(worldPos, antiBWellRenderer))
            {
                DropBloodOnAntiB();
                overAny = true;
            }
            else if (!antiRhTested && IsOverWell(worldPos, antiRhWellRenderer))
            {
                DropBloodOnAntiRh();
                overAny = true;
            }

            if (bloodDropperTransform != null)
            {
                Quaternion targetRot = overAny ? _dropperRestRot * Quaternion.Euler(0f, 0f, -28f) : _dropperRestRot;
                bloodDropperTransform.localRotation = Quaternion.Slerp(bloodDropperTransform.localRotation, targetRot, Time.deltaTime * 14f);
            }
        }

        private static bool IsOverWell(Vector3 dropperWorldPos, Renderer wellRenderer)
        {
            if (wellRenderer == null) return false;
            float distXZ = Vector2.Distance(
                new Vector2(dropperWorldPos.x, dropperWorldPos.z),
                new Vector2(wellRenderer.transform.position.x, wellRenderer.transform.position.z));
            return distXZ < 0.065f;
        }

        public void ResetWells()
        {
            if (GameStateManager.Instance?.activeCase != null)
            {
                targetSampleBloodType = GameStateManager.Instance.activeCase.sceneBloodType;
            }
            antiATested = false;
            antiBTested = false;
            antiRhTested = false;
            bloodTypeSubmitted = false;
            SetWellVisual(antiAWellRenderer, antiAClumps, false, false);
            SetWellVisual(antiBWellRenderer, antiBClumps, false, false);
            SetWellVisual(antiRhWellRenderer, antiRhClumps, false, false);
            OnGuideStateChanged?.Invoke();
        }

        public void DropBloodOnAntiA()
        {
            antiATested = true;
            bool agglutinates = HasAntigenA(targetSampleBloodType);
            StartCoroutine(AnimateDropAndReaction(antiAWellRenderer, antiAClumps, agglutinates));
            ForensicAudioManager.Instance?.PlayMicropipetteClick();
            OnStationFeedback?.Invoke(agglutinates
                ? "Anti-A Well: AGGLUTINATION (clumping) -> A antigen present!"
                : "Anti-A Well: Smooth glossy liquid -> No A antigen.");
            OnGuideStateChanged?.Invoke();
        }

        public void DropBloodOnAntiB()
        {
            antiBTested = true;
            bool agglutinates = HasAntigenB(targetSampleBloodType);
            StartCoroutine(AnimateDropAndReaction(antiBWellRenderer, antiBClumps, agglutinates));
            ForensicAudioManager.Instance?.PlayMicropipetteClick();
            OnStationFeedback?.Invoke(agglutinates
                ? "Anti-B Well: AGGLUTINATION (clumping) -> B antigen present!"
                : "Anti-B Well: Smooth glossy liquid -> No B antigen.");
            OnGuideStateChanged?.Invoke();
        }

        public void DropBloodOnAntiRh()
        {
            antiRhTested = true;
            bool agglutinates = HasAntigenRh(targetSampleBloodType);
            StartCoroutine(AnimateDropAndReaction(antiRhWellRenderer, antiRhClumps, agglutinates));
            ForensicAudioManager.Instance?.PlayMicropipetteClick();
            OnStationFeedback?.Invoke(agglutinates
                ? "Anti-Rh Well: AGGLUTINATION (clumping) -> Rh+ factor present!"
                : "Anti-Rh Well: Smooth glossy liquid -> Rh- (no D antigen).");
            OnGuideStateChanged?.Invoke();
        }

        private IEnumerator AnimateDropAndReaction(Renderer wellRenderer, GameObject clumps, bool agglutinates)
        {
            if (wellRenderer == null) yield break;

            // 1. Spawn falling blood droplet above the well
            var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            drop.name = "FallingBloodDrop";
            Destroy(drop.GetComponent<Collider>());
            drop.transform.localScale = Vector3.one * 0.018f;
            drop.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = _smoothBloodColor
            };

            Vector3 endPos = wellRenderer.transform.position + new Vector3(0f, 0.012f, 0f);
            Vector3 startPos = endPos + new Vector3(0f, 0.14f, 0f);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 4.5f;
                drop.transform.position = Vector3.Lerp(startPos, endPos, t * t);
                yield return null;
            }
            Destroy(drop);

            // 2. Fill well with liquid red first
            SetWellVisual(wellRenderer, clumps, true, false);
            if (!agglutinates) yield break;

            // 3. Smoothly coagulate into 3D clumped granular particles
            yield return new WaitForSeconds(0.18f);
            if (clumps != null)
            {
                clumps.SetActive(true);
                clumps.transform.localScale = Vector3.one * 0.1f;
                float c = 0f;
                while (c < 1f)
                {
                    c += Time.deltaTime * 3.0f;
                    float s = Mathf.SmoothStep(0.1f, 1.15f, c);
                    clumps.transform.localScale = Vector3.one * s;
                    wellRenderer.material.color = Color.Lerp(_smoothBloodColor, _clumpedBloodColor, c);
                    yield return null;
                }
            }
        }

        public bool SubmitBloodTypeDeduction(BloodTypeEnum guessedType)
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsReadyForLab("ev_luminol_blood", out string notReady))
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                OnStationFeedback?.Invoke(notReady);
                return false;
            }

            if (!antiATested || !antiBTested || !antiRhTested)
            {
                OnStationFeedback?.Invoke("Drop blood into all 3 slide wells (Anti-A, Anti-B, Anti-Rh) first!");
                return false;
            }

            var gm = GameStateManager.Instance;
            if (gm?.activeCase != null) targetSampleBloodType = gm.activeCase.sceneBloodType;

            if (guessedType == targetSampleBloodType)
            {
                bloodTypeSubmitted = true;
                string suspect = gm?.activeCase?.serologyMatchingSuspectId ?? "suspect_marcus";
                string suspectName = gm != null ? gm.GetSuspectName(suspect) : "Suspect";
                gm?.CompleteEvidenceAnalysis("ev_luminol_blood", suspect);
                OnStationFeedback?.Invoke($"SEROLOGY CONFIRMED! Crime scene blood is {FormatBloodType(targetSampleBloodType)} (matches {suspectName}).");
                OnGuideStateChanged?.Invoke();
                return true;
            }

            gm?.RecordWrongGuessPenalty();
            string hint = gm != null && gm.IsFormulaCoachEnabled
                ? " Check Anti-A, Anti-B, and Anti-Rh agglutination!"
                : "";
            OnStationFeedback?.Invoke($"Incorrect blood type!{hint}");
            return false;
        }

        private static string FormatBloodType(BloodTypeEnum t) => t switch
        {
            BloodTypeEnum.O_Negative => "O-",
            BloodTypeEnum.O_Positive => "O+",
            BloodTypeEnum.A_Negative => "A-",
            BloodTypeEnum.A_Positive => "A+",
            BloodTypeEnum.B_Negative => "B-",
            BloodTypeEnum.B_Positive => "B+",
            BloodTypeEnum.AB_Negative => "AB-",
            BloodTypeEnum.AB_Positive => "AB+",
            _ => t.ToString()
        };

        private void SetWellVisual(Renderer wellRenderer, GameObject clumps, bool hasBlood, bool agglutinated)
        {
            if (clumps != null) clumps.SetActive(hasBlood && agglutinated);
            if (wellRenderer != null)
            {
                wellRenderer.material.color = !hasBlood
                    ? new Color(0.85f, 0.92f, 0.96f, 0.45f)
                    : (agglutinated ? _clumpedBloodColor : _smoothBloodColor);
                wellRenderer.material.SetFloat("_Smoothness", hasBlood && !agglutinated ? 0.96f : 0.45f);
            }
        }

        public static bool HasAntigenA(BloodTypeEnum t) =>
            t == BloodTypeEnum.A_Negative || t == BloodTypeEnum.A_Positive ||
            t == BloodTypeEnum.AB_Negative || t == BloodTypeEnum.AB_Positive;

        public static bool HasAntigenB(BloodTypeEnum t) =>
            t == BloodTypeEnum.B_Negative || t == BloodTypeEnum.B_Positive ||
            t == BloodTypeEnum.AB_Negative || t == BloodTypeEnum.AB_Positive;

        public static bool HasAntigenRh(BloodTypeEnum t) =>
            t == BloodTypeEnum.O_Positive || t == BloodTypeEnum.A_Positive ||
            t == BloodTypeEnum.B_Positive || t == BloodTypeEnum.AB_Positive;

        public LabStationGuideSnapshot GetGuideSnapshot()
        {
            int step = 0;
            Transform target = antiAWellRenderer != null ? antiAWellRenderer.transform : bloodDropperTransform;
            string hint = "DROP BLOOD HERE";
            string happening = "Drag the Blood Dropper over each porcelain well (or click each well) to test for A, B, and Rh antigens.";

            if (!antiATested)
            {
                step = 0;
                target = antiAWellRenderer != null ? antiAWellRenderer.transform : bloodDropperTransform;
                hint = "CLICK / DROP ANTI-A";
                happening = "Start by adding a drop of crime-scene blood into the Anti-A well.";
            }
            else if (!antiBTested)
            {
                step = 0;
                target = antiBWellRenderer != null ? antiBWellRenderer.transform : bloodDropperTransform;
                hint = "CLICK / DROP ANTI-B";
                happening = "Antibodies lock onto matching antigens on blood cells, causing visible clumping (agglutination). Now test Anti-B!";
            }
            else if (!antiRhTested)
            {
                step = 1;
                target = antiRhWellRenderer != null ? antiRhWellRenderer.transform : bloodDropperTransform;
                hint = "CLICK / DROP ANTI-Rh";
                happening = "Next, test the Anti-Rh well to see if the blood is Positive (+) or Negative (-).";
            }
            else if (!bloodTypeSubmitted)
            {
                step = 2;
                target = null;
                hint = "SELECT BLOOD TYPE";
                happening = "Clumped = Antigen Present | Smooth = Absent! Use the 3 wells to select the matching Blood Type on the right.";
            }
            else
            {
                step = 3;
                target = null;
                hint = "COMPLETE";
                happening = $"Blood type {FormatBloodType(targetSampleBloodType)} confirmed! This narrows down who bled at the scene.";
            }

            return new LabStationGuideSnapshot
            {
                station = LabStationType.BloodTyping,
                stationTitle = "Blood Typing & Serology",
                activeStepIndex = step,
                stepTitles = new[]
                {
                    "Drop Blood on Anti-A & Anti-B",
                    "Drop Blood on Anti-Rh Well",
                    "Deduce Crime Scene Blood Type"
                },
                whatIsHappening = happening,
                whyDoesThisMatter = "If blood clumps in a well, that antigen is present. Identifying the exact ABO + Rh blood type helps rule out innocent suspects immediately.",
                targetObject = target,
                targetActionHint = hint
            };
        }
    }
}
