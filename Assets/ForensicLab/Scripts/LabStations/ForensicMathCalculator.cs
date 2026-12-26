using System;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Station E: Blood Spatter Impact Angle & Newton's Law of Cooling Time-of-Death Solver.
    /// Renders a glossy 3D elliptical blood drop on a white forensic tile next to L_PhotoScaleRuler.glb,
    /// interactive 3D caliper lines for Width (W) and Length (L), and a glowing 3D laser protractor arc.
    /// </summary>
    public class ForensicMathCalculator : MonoBehaviour, ILabStationGuided
    {
        [Header("3D Spatter Caliper References")]
        public Transform bloodDropMesh;
        public Transform angleTrajectoryRod;
        public Transform widthCaliperHandle;
        public Transform lengthCaliperHandle;
        public Transform thermometerTransform;

        // The calipers start wide open: no case is solved without measuring
        public const float StartWidthMm = 6.0f;
        public const float StartLengthMm = 32.0f;
        public const float ToleranceMm = 1.0f;

        [Header("Blood Spatter Measurements (mm)")]
        public float measuredWidthMm = StartWidthMm;
        public float measuredLengthMm = StartLengthMm;

        [Header("Newton's Cooling Inputs")]
        public float ambientTempC = 20.0f;
        public float bodyCoreTempC = 31.2f;
        public float coolingConstantK = 0.12f;
        public float discoveryHour24 = 23.5f; // 11:30 PM

        public event Action<string> OnStationFeedback;
        public event Action OnMeasurementsChanged;
        public event Action OnGuideStateChanged;

        public bool widthAdjusted = false;
        public bool lengthAdjusted = false;
        public bool mathSubmitted = false;

        private LabDraggable3D _widthDrag;
        private LabDraggable3D _lengthDrag;
        private LabDraggable3D _thermometerClick;

        private LineRenderer _widthCaliperLine;
        private LineRenderer _lengthCaliperLine;
        private LineRenderer _protractorArcLine;
        private LabWorldLabel3D _angleLabel3D;

        private void Start()
        {
            LoadCaseParams();
            measuredWidthMm = StartWidthMm;
            measuredLengthMm = StartLengthMm;
            AutoBindAndCreateHandles();
            BuildForensicTileAndLines();
            AttachWorldLabels();
            Setup3DInteractions();
            UpdateSpatterVisual();
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnCaseChanged += _ => ResetForNewCase();
            }
            OnMeasurementsChanged?.Invoke();
            OnGuideStateChanged?.Invoke();
        }

        private void AutoBindAndCreateHandles()
        {
            if (thermometerTransform == null)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    var c = transform.GetChild(i);
                    if (c.name.IndexOf("ForensicThermometer", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        thermometerTransform = c;
                        break;
                    }
                }
            }

            if (widthCaliperHandle == null)
            {
                var wHandle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wHandle.name = "WidthCaliperHandle";
                wHandle.transform.SetParent(transform, false);
                wHandle.transform.localScale = new Vector3(0.014f, 0.024f, 0.06f);
                wHandle.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    color = new Color(0.95f, 0.78f, 0.15f)
                };
                widthCaliperHandle = wHandle.transform;
            }

            if (lengthCaliperHandle == null)
            {
                var lHandle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lHandle.name = "LengthCaliperHandle";
                lHandle.transform.SetParent(transform, false);
                lHandle.transform.localScale = new Vector3(0.06f, 0.024f, 0.014f);
                lHandle.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    color = new Color(0.18f, 0.85f, 0.95f)
                };
                lengthCaliperHandle = lHandle.transform;
            }
        }

        private void BuildForensicTileAndLines()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");

            // White forensic tile underneath the blood drop
            if (transform.Find("WhiteForensicTile") == null)
            {
                var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = "WhiteForensicTile";
                tile.transform.SetParent(transform, false);
                tile.transform.localPosition = new Vector3(0f, 0.008f, 0f);
                tile.transform.localScale = new Vector3(0.24f, 0.014f, 0.24f);
                Destroy(tile.GetComponent<Collider>());
                var tileMat = new Material(lit) { color = new Color(0.92f, 0.94f, 0.96f) };
                tileMat.SetFloat("_Smoothness", 0.72f);
                tile.GetComponent<Renderer>().sharedMaterial = tileMat;
            }

            // Make bloodDropMesh glossy crimson
            if (bloodDropMesh != null)
            {
                var r = bloodDropMesh.GetComponent<Renderer>();
                if (r != null)
                {
                    var bloodMat = new Material(lit) { color = new Color(0.58f, 0.02f, 0.04f) };
                    bloodMat.SetFloat("_Smoothness", 0.94f);
                    r.sharedMaterial = bloodMat;
                }
            }

            // 3D Width Caliper Laser Line (Amber)
            _widthCaliperLine = CreateLine("WidthCaliperLine", unlit, new Color(1f, 0.80f, 0.15f, 0.95f), 0.004f, 2);
            // 3D Length Caliper Laser Line (Cyan)
            _lengthCaliperLine = CreateLine("LengthCaliperLine", unlit, new Color(0.18f, 0.88f, 0.98f, 0.95f), 0.004f, 2);
            // Glowing 3D Laser Protractor Arc
            _protractorArcLine = CreateLine("ProtractorArcLine", unlit, new Color(0.20f, 1.0f, 0.58f, 0.95f), 0.0045f, 24);
        }

        private LineRenderer CreateLine(string objName, Shader unlit, Color col, float width, int count)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = count;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.sharedMaterial = new Material(unlit != null ? unlit : Shader.Find("Sprites/Default")) { color = col };
            return lr;
        }

        private void AttachWorldLabels()
        {
            if (bloodDropMesh != null)
                _angleLabel3D = LabWorldLabel3D.Attach(bloodDropMesh, "Blood Drop (30.0°)", new Vector3(0f, 0.14f, 0f), LabStationType.ForensicMath, new Color(0.95f, 0.25f, 0.28f));
            LabWorldLabel3D.Attach(widthCaliperHandle, "Width Caliper (W)", new Vector3(0f, 0.11f, 0f), LabStationType.ForensicMath, new Color(1f, 0.80f, 0.15f));
            LabWorldLabel3D.Attach(lengthCaliperHandle, "Length Caliper (L)", new Vector3(0f, 0.11f, 0f), LabStationType.ForensicMath, new Color(0.18f, 0.88f, 0.98f));
            LabWorldLabel3D.Attach(thermometerTransform, "Core Thermometer", new Vector3(0f, 0.18f, 0f), LabStationType.ForensicMath);
        }

        private void Setup3DInteractions()
        {
            if (widthCaliperHandle != null)
            {
                _widthDrag = widthCaliperHandle.GetComponent<LabDraggable3D>()
                    ?? widthCaliperHandle.gameObject.AddComponent<LabDraggable3D>();
                _widthDrag.dragMode = LabDragMode.AxisX;
                _widthDrag.clampLocalBounds = true;
                _widthDrag.localMin = new Vector3(0.01f, 0.01f, -0.05f);
                _widthDrag.localMax = new Vector3(0.12f, 0.05f, 0.05f);
                _widthDrag.EnsureCollider(0.04f);
                _widthDrag.OnDragMoved += _ =>
                {
                    float mm = (widthCaliperHandle.localPosition.x * 2f) / 0.005f;
                    widthAdjusted = true;
                    SetSpatterWidth(mm);
                    OnStationFeedback?.Invoke($"Width Caliper: W = {measuredWidthMm:F1} mm | Impact Angle = {CalculateImpactAngleDegrees():F1} deg");
                    OnGuideStateChanged?.Invoke();
                };
            }

            if (lengthCaliperHandle != null)
            {
                _lengthDrag = lengthCaliperHandle.GetComponent<LabDraggable3D>()
                    ?? lengthCaliperHandle.gameObject.AddComponent<LabDraggable3D>();
                _lengthDrag.dragMode = LabDragMode.AxisZ;
                _lengthDrag.clampLocalBounds = true;
                _lengthDrag.localMin = new Vector3(-0.05f, 0.01f, 0.025f);
                _lengthDrag.localMax = new Vector3(0.05f, 0.05f, 0.14f);
                _lengthDrag.EnsureCollider(0.04f);
                _lengthDrag.OnDragMoved += _ =>
                {
                    float mm = (lengthCaliperHandle.localPosition.z * 2f) / 0.005f;
                    lengthAdjusted = true;
                    SetSpatterLength(mm);
                    OnStationFeedback?.Invoke($"Length Caliper: L = {measuredLengthMm:F1} mm | Impact Angle = {CalculateImpactAngleDegrees():F1} deg");
                    OnGuideStateChanged?.Invoke();
                };
            }

            if (thermometerTransform != null)
            {
                _thermometerClick = thermometerTransform.GetComponent<LabDraggable3D>()
                    ?? thermometerTransform.gameObject.AddComponent<LabDraggable3D>();
                _thermometerClick.dragMode = LabDragMode.ClickOnly;
                _thermometerClick.EnsureCollider(0.05f);
                _thermometerClick.OnClicked += () =>
                {
                    ForensicAudioManager.Instance?.PlayMicropipetteClick();
                    OnStationFeedback?.Invoke($"Thermometer: T_env={ambientTempC:F1}C, T_body={bodyCoreTempC:F1}C -> Elapsed t={CalculateElapsedHoursSinceIncident():F2}h (~{GetFormattedIncidentTime()})");
                };
            }
        }

        public void LoadCaseParams()
        {
            var p = GameStateManager.Instance?.activeCase?.mathParams;
            if (p == null) return;
            ambientTempC = p.ambientTempC;
            bodyCoreTempC = p.bodyCoreTempC;
            coolingConstantK = p.coolingConstantK;
            discoveryHour24 = p.discoveryHour24;
        }

        private void ResetForNewCase()
        {
            LoadCaseParams();
            measuredWidthMm = StartWidthMm;
            measuredLengthMm = StartLengthMm;
            widthAdjusted = false;
            lengthAdjusted = false;
            mathSubmitted = false;
            UpdateSpatterVisual();
            OnMeasurementsChanged?.Invoke();
            OnGuideStateChanged?.Invoke();
        }

        public void SetSpatterWidth(float widthMm)
        {
            measuredWidthMm = Mathf.Clamp(widthMm, 2.0f, measuredLengthMm);
            widthAdjusted = true;
            UpdateSpatterVisual();
            OnMeasurementsChanged?.Invoke();
            OnGuideStateChanged?.Invoke();
        }

        public void SetSpatterLength(float lengthMm)
        {
            measuredLengthMm = Mathf.Clamp(lengthMm, Mathf.Max(2.0f, measuredWidthMm), 40.0f);
            lengthAdjusted = true;
            UpdateSpatterVisual();
            OnMeasurementsChanged?.Invoke();
            OnGuideStateChanged?.Invoke();
        }

        public float CalculateImpactAngleDegrees()
        {
            float ratio = Mathf.Clamp(measuredWidthMm / Mathf.Max(0.01f, measuredLengthMm), 0f, 1f);
            return Mathf.Asin(ratio) * Mathf.Rad2Deg;
        }

        public float CalculateElapsedHoursSinceIncident() =>
            CalculateElapsedHours(bodyCoreTempC, ambientTempC, coolingConstantK);

        public static float CalculateElapsedHours(float bodyC, float ambientC, float k)
        {
            float numerator = Mathf.Max(0.05f, bodyC - ambientC);
            float denominator = Mathf.Max(0.1f, 37.0f - ambientC);
            float ratio = Mathf.Clamp(numerator / denominator, 0.01f, 0.999f);
            return -Mathf.Log(ratio) / Mathf.Max(0.001f, k);
        }

        public string GetFormattedIncidentTime() =>
            FormatHour24(discoveryHour24 - CalculateElapsedHoursSinceIncident());

        public static string FormatHour24(float hour24)
        {
            if (hour24 < 0f) hour24 += 24f;

            int hours = Mathf.FloorToInt(hour24);
            int mins = Mathf.RoundToInt((hour24 - hours) * 60f);
            if (mins >= 60) { hours++; mins -= 60; }
            string ampm = hours >= 12 ? "PM" : "AM";
            int h12 = hours % 12;
            if (h12 == 0) h12 = 12;
            return $"{h12}:{mins:00} {ampm}";
        }

        private void UpdateSpatterVisual()
        {
            float halfW = measuredWidthMm * 0.005f * 0.5f;
            float halfL = measuredLengthMm * 0.005f * 0.5f;
            float angleDeg = CalculateImpactAngleDegrees();

            if (bloodDropMesh != null)
            {
                bloodDropMesh.localScale = new Vector3(measuredWidthMm * 0.005f, 0.004f, measuredLengthMm * 0.005f);
            }
            if (angleTrajectoryRod != null)
            {
                angleTrajectoryRod.localRotation = Quaternion.Euler(-angleDeg, 0f, 0f);
            }
            if (widthCaliperHandle != null && (_widthDrag == null || !_widthDrag.IsDragging))
            {
                widthCaliperHandle.localPosition = new Vector3(halfW, 0.025f, 0f);
            }
            if (lengthCaliperHandle != null && (_lengthDrag == null || !_lengthDrag.IsDragging))
            {
                lengthCaliperHandle.localPosition = new Vector3(0f, 0.025f, halfL);
            }

            if (_widthCaliperLine != null)
            {
                _widthCaliperLine.SetPosition(0, new Vector3(-halfW, 0.022f, 0f));
                _widthCaliperLine.SetPosition(1, new Vector3(halfW, 0.022f, 0f));
            }
            if (_lengthCaliperLine != null)
            {
                _lengthCaliperLine.SetPosition(0, new Vector3(0f, 0.022f, -halfL));
                _lengthCaliperLine.SetPosition(1, new Vector3(0f, 0.022f, halfL));
            }
            if (_protractorArcLine != null)
            {
                int count = _protractorArcLine.positionCount;
                float r = 0.095f;
                for (int i = 0; i < count; i++)
                {
                    float a = (i / (float)(count - 1)) * angleDeg * Mathf.Deg2Rad;
                    _protractorArcLine.SetPosition(i, new Vector3(0f, 0.02f + Mathf.Sin(a) * r, Mathf.Cos(a) * r));
                }
            }
            if (_angleLabel3D != null)
            {
                _angleLabel3D.SetText($"Blood Drop: {angleDeg:F1}° ({measuredWidthMm:F1}x{measuredLengthMm:F1}mm)");
            }
        }

        public bool SubmitMathAnalysis()
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsReadyForLab("ev_spatter_cooling", out string notReady))
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                OnStationFeedback?.Invoke(notReady);
                return false;
            }

            var p = GameStateManager.Instance?.activeCase?.mathParams;
            float targetW = p != null ? p.spatterWidthMm : 11.5f;
            float targetL = p != null ? p.spatterLengthMm : 23.0f;

            float angle = CalculateImpactAngleDegrees();
            bool widthOk = Mathf.Abs(measuredWidthMm - targetW) <= ToleranceMm;
            bool lengthOk = Mathf.Abs(measuredLengthMm - targetL) <= ToleranceMm;

            if (!widthOk || !lengthOk)
            {
                GameStateManager.Instance?.RecordWrongGuessPenalty();
                string wrong = !widthOk && !lengthOk ? "Width (W) and Length (L) do" : (!widthOk ? "Width (W) does" : "Length (L) does");
                OnStationFeedback?.Invoke($"{wrong} not match the blood drop yet. Compare the calipers with the size in the evidence log, then verify again.");
                return false;
            }

            mathSubmitted = true;
            float elapsed = CalculateElapsedHoursSinceIncident();
            string timeStr = GetFormattedIncidentTime();
            string affectedSuspect = p != null ? p.affectedSuspectId : "suspect_elena";
            string suspectName = GameStateManager.Instance != null ? GameStateManager.Instance.GetSuspectName(affectedSuspect) : "Suspect";

            GameStateManager.Instance?.CompleteEvidenceAnalysis("ev_spatter_cooling", affectedSuspect);
            OnStationFeedback?.Invoke($"MATH VERIFIED! Impact Angle = {angle:F1} deg | Cooling t = {elapsed:F2}h -> Incident at ~{timeStr}. Breaks {suspectName}'s alibi!");
            OnGuideStateChanged?.Invoke();
            return true;
        }

        public LabStationGuideSnapshot GetGuideSnapshot()
        {
            int step = 0;
            Transform target = widthCaliperHandle;
            string hint = "DRAG WIDTH (W)";
            string happening = "A steeper impact makes a rounder drop; a shallow angle stretches it into a long oval! Drag the Width Caliper (W) to match the drop's width.";

            if (!widthAdjusted)
            {
                step = 0;
                target = widthCaliperHandle;
                hint = "DRAG WIDTH (W)";
                happening = "A steeper impact makes a rounder drop; a shallow angle stretches it into a long oval! Adjust Width (W) first.";
            }
            else if (!lengthAdjusted)
            {
                step = 1;
                target = lengthCaliperHandle;
                hint = "DRAG LENGTH (L)";
                happening = "Now adjust the Length Caliper (L) to measure the stretched tail of the blood drop (theta = arcsin(W/L)).";
            }
            else if (!mathSubmitted)
            {
                step = 2;
                target = thermometerTransform;
                hint = "VERIFY ON RIGHT";
                happening = $"Impact angle is {CalculateImpactAngleDegrees():F1}°! The cooling timeline pins the attack to ~{GetFormattedIncidentTime()}. Click Verify on the right!";
            }
            else
            {
                step = 3;
                target = null;
                hint = "COMPLETE";
                happening = $"Impact angle & cooling timeline verified (~{GetFormattedIncidentTime()})! Suspect's alibi is broken.";
            }

            return new LabStationGuideSnapshot
            {
                station = LabStationType.ForensicMath,
                stationTitle = "Spatter & Cooling Time",
                activeStepIndex = step,
                stepTitles = new[]
                {
                    "Measure Blood Drop Width (W)",
                    "Measure Blood Drop Length (L)",
                    "Verify Angle & Cooling Timeline"
                },
                whatIsHappening = happening,
                whyDoesThisMatter = "Blood drop shape reveals the exact angle of the attack, while body cooling math proves the exact hour the crime happened—shattering false alibis!",
                targetObject = target,
                targetActionHint = hint
            };
        }
    }
}
