using System;
using UnityEngine;

namespace StarClipper
{
    /// <summary>
    /// Retractable Full-Span Split Ventral Body Flap & Elevons for Lockheed LS 200-10.
    /// - ModeAuto (default): Automatically retracts during V-tank/powered ascent, deploys to
    ///   Reentry (Thermal Limit) at Mach > 1.6 / high altitude, and transitions to Landing (Full)
    ///   below Mach 1.6 for Space-Shuttle-style unpowered glide & flare.
    /// - Uses calibrated stabilizing trailing-edge aerodynamics matching scripts/verify_aero.py
    ///   (+6.5 deg built-in leeward reflex camber from sc_bodyFlap.mu, aft wake downwash, and
    ///   Mach compressibility relief) plus toggleable aerodynamic pitch/roll rate damping so
    ///   34-45 deg high-AoA reentry stays rock-steady with zero oscillation or pitch-up flip.
    /// - Implements ITorqueProvider (with exact KSP positive-magnitude pos/neg convention) and
    ///   ILiftProvider so Stock SAS, MechJeb2, and VAB/SPH CoL reflect live authority.
    /// </summary>
    public class ModuleStarClipperBodyFlap : PartModule, ITorqueProvider, ILiftProvider
    {
        public const int ModeAuto = 0;
        public const int ModeAscentRetracted = 1;
        public const int ModeReentry = 2;
        public const int ModeLanding = 3;

        private const float AreaToLiftCoeff = 1f / 3.52f;
        private static readonly int EmissiveColorPropId = Shader.PropertyToID("_EmissiveColor");

        [KSPField]
        public string trimFlapTransformName = "TrimFlapPivot";

        [KSPField]
        public string elevonLeftTransformName = "ElevonPivotL";

        [KSPField]
        public string elevonRightTransformName = "ElevonPivotR";

        // Effective aft trailing-edge control area (16.0 trim + 16.0 split elevons = 32.0 m^2,
        // calibrated against real 0.64x LS 200-10 lower flap area 38.3 m^2 in scripts/verify_aero.py).
        [KSPField]
        public float trimFlapArea = 16.0f;

        [KSPField]
        public float elevonPairArea = 16.0f;

        // Matches the physical +6.5 deg leeward reflex incidence baked into sc_bodyFlap.mu ("Incidence").
        [KSPField]
        public float reflexIncidenceDeg = 6.5f;

        [KSPField]
        public float retractAngleDeg = -42f;

        // Strictly inside BVH-verified clearance against gimballed engines [-57, +20 deg] & hinge cove [-15, +12 deg].
        [KSPField]
        public float trimMinDeg = -15f;

        [KSPField]
        public float trimMaxDeg = 8f;

        [KSPField]
        public float reentryMaxWindwardDeg = 5f;

        [KSPField]
        public float elevonDownDeg = -15f;

        [KSPField]
        public float elevonUpDeg = 12f;

        [KSPField]
        public float trimRateDegPerSec = 16f;

        [KSPField]
        public float elevonRateDegPerSec = 55f;

        [KSPField]
        public float pitchRateDampingGain = 0.65f;

        [KSPField]
        public float rollRateDampingGain = 0.45f;

        [KSPField]
        public Vector3 copLocalOffset = new Vector3(0f, -0.80f, 0f);

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Body Flap Mode",
            groupName = "StarClipperFlap", groupDisplayName = "Star Clipper Body Flap")]
        [UI_ChooseOption(scene = UI_Scene.All, options = new[] { "Auto (Smart Flight)", "Ascent (Retracted)", "Reentry (Thermal Limit)", "Landing (Full)" })]
        public int flapMode = ModeAuto;

        [KSPField(guiActive = true, guiActiveEditor = false, guiName = "Active State",
            groupName = "StarClipperFlap", groupDisplayName = "Star Clipper Body Flap")]
        public string activeStateText = "Auto";

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Pitch Trim Bias",
            guiFormat = "F0", guiUnits = "\u00B0", groupName = "StarClipperFlap", groupDisplayName = "Star Clipper Body Flap")]
        [UI_FloatRange(minValue = -15f, maxValue = 8f, stepIncrement = 1f, scene = UI_Scene.All)]
        public float trimBiasDeg = 4f;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Pitch Authority",
            guiFormat = "F0", guiUnits = "%", groupName = "StarClipperFlap", groupDisplayName = "Star Clipper Body Flap")]
        [UI_FloatRange(minValue = 0f, maxValue = 100f, stepIncrement = 5f, scene = UI_Scene.All)]
        public float pitchAuthorityPct = 100f;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Roll Authority",
            guiFormat = "F0", guiUnits = "%", groupName = "StarClipperFlap", groupDisplayName = "Star Clipper Body Flap")]
        [UI_FloatRange(minValue = 0f, maxValue = 100f, stepIncrement = 5f, scene = UI_Scene.All)]
        public float rollAuthorityPct = 85f;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Aero Rate Damper",
            groupName = "StarClipperFlap", groupDisplayName = "Star Clipper Body Flap")]
        [UI_Toggle(enabledText = "Active", disabledText = "Off", scene = UI_Scene.All)]
        public bool aeroDampingEnabled = true;

        [KSPField(isPersistant = true)]
        public float currentTrimDeg = 4f;

        private Transform _trimPivot;
        private Transform _elevonL;
        private Transform _elevonR;
        private Quaternion _trimBaseRot = Quaternion.identity;
        private Quaternion _elevLBaseRot = Quaternion.identity;
        private Quaternion _elevRBaseRot = Quaternion.identity;

        private float _currentElevL;
        private float _currentElevR;
        private int _effectiveMode = ModeReentry;
        private Vector3 _potentialPosTorque;
        private Vector3 _potentialNegTorque;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        public bool IsLifting => ResolveEffectiveMode() != ModeAscentRetracted;
        public bool DisableBodyLift => false;

        public void OnCenterOfLiftQuery(CenterOfLiftQuery qry)
        {
            if (!IsLifting) return;
            // Report realistic subsonic trailing-edge aerodynamic center in VAB/SPH CoL overlay
            float area = (trimFlapArea + elevonPairArea) * 0.35f;
            qry.lift = area * AreaToLiftCoeff;
            qry.pos = part.transform.TransformPoint(copLocalOffset);
            qry.dir = -part.transform.forward; // Dorsal lift normal
        }

        public void GetPotentialTorque(out Vector3 pos, out Vector3 neg)
        {
            // KSP ITorqueProvider convention (verified in Assembly-CSharp ModuleReactionWheel):
            // BOTH pos and neg are positive torque magnitudes in ReferenceTransform (x=Pitch, y=Roll, z=Yaw).
            pos = _potentialPosTorque;
            neg = _potentialNegTorque;
        }

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            _trimPivot = part.FindModelTransform(trimFlapTransformName);
            _elevonL = part.FindModelTransform(elevonLeftTransformName);
            _elevonR = part.FindModelTransform(elevonRightTransformName);

            if (_trimPivot != null) _trimBaseRot = _trimPivot.localRotation;
            if (_elevonL != null) _elevLBaseRot = _elevonL.localRotation;
            if (_elevonR != null) _elevRBaseRot = _elevonR.localRotation;

            _renderers = part.GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();

            _effectiveMode = ResolveEffectiveMode();
            currentTrimDeg = ComputeTargetTrimAngle(_effectiveMode);
            ApplyTransforms();
        }

        [KSPAction("Body Flap: Cycle Mode")]
        public void ToggleFlapModeAction(KSPActionParam param)
        {
            flapMode = (flapMode + 1) % 4;
        }

        [KSPAction("Body Flap: Auto Mode")]
        public void SetAutoAction(KSPActionParam param) => flapMode = ModeAuto;

        [KSPAction("Body Flap: Ascent Retract")]
        public void SetAscentAction(KSPActionParam param) => flapMode = ModeAscentRetracted;

        [KSPAction("Body Flap: Reentry Mode")]
        public void SetReentryAction(KSPActionParam param) => flapMode = ModeReentry;

        [KSPAction("Body Flap: Landing Mode")]
        public void SetLandingAction(KSPActionParam param) => flapMode = ModeLanding;

        public void Update()
        {
            if (HighLogic.LoadedSceneIsEditor)
            {
                _effectiveMode = ResolveEffectiveMode();
                currentTrimDeg = ComputeTargetTrimAngle(_effectiveMode);
                _currentElevL = 0f;
                _currentElevR = 0f;
                ApplyTransforms();
            }
            else if (HighLogic.LoadedSceneIsFlight)
            {
                UpdateThermalGlow();
            }
        }

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null) return;

            float dt = TimeWarp.fixedDeltaTime;
            _effectiveMode = ResolveEffectiveMode();

            float targetTrim = ComputeTargetTrimAngle(_effectiveMode);
            currentTrimDeg = Mathf.MoveTowards(currentTrimDeg, targetTrim, trimRateDegPerSec * dt);

            float targetL = 0f;
            float targetR = 0f;

            if (_effectiveMode != ModeAscentRetracted)
            {
                float pitchCmd = vessel.ctrlState.pitch * (pitchAuthorityPct * 0.01f);
                float rollCmd = vessel.ctrlState.roll * (rollAuthorityPct * 0.01f);

                // Shuttle-style aerodynamic rate damping (opposes uncommanded pitch/roll oscillation
                // during 34-45 deg high-AoA reentry and transonic/subsonic flare).
                if (aeroDampingEnabled && part.rb != null && vessel.ReferenceTransform != null && vessel.dynamicPressurekPa > 0.05)
                {
                    Vector3 localOmega = vessel.ReferenceTransform.InverseTransformVector(part.rb.angularVelocity);
                    // KSP Unity LH ReferenceTransform: localOmega.x < 0 is nose-UP; adding +localOmega.x damps pitch rate.
                    // localOmega.y < 0 is roll-RIGHT; adding +localOmega.y damps roll rate.
                    float qBlend = Mathf.Clamp01((float)(vessel.dynamicPressurekPa / 1.5));
                    float pitchDamp = Mathf.Clamp(localOmega.x * pitchRateDampingGain * qBlend, -0.60f, 0.60f);
                    float rollDamp = Mathf.Clamp(localOmega.y * rollRateDampingGain * qBlend, -0.50f, 0.50f);

                    pitchCmd = Mathf.Clamp(pitchCmd + pitchDamp * (pitchAuthorityPct * 0.01f), -1f, 1f);
                    rollCmd = Mathf.Clamp(rollCmd + rollDamp * (rollAuthorityPct * 0.01f), -1f, 1f);
                }

                // Unity LH around +X: positive angle tilts trailing edge (-Y) UP toward -Z (leeward -> nose-UP pitch).
                // Negative angle tilts trailing edge DOWN toward +Z (windward belly -> nose-DOWN pitch).
                float minWindward = (_effectiveMode == ModeReentry) ? -Mathf.Abs(reentryMaxWindwardDeg) : elevonDownDeg;
                float baseElev = pitchCmd >= 0f
                    ? pitchCmd * elevonUpDeg
                    : pitchCmd * Mathf.Abs(minWindward);
                float rollDelta = rollCmd * 12f;

                targetL = Mathf.Clamp(baseElev - rollDelta, minWindward, elevonUpDeg);
                targetR = Mathf.Clamp(baseElev + rollDelta, minWindward, elevonUpDeg);
            }

            _currentElevL = Mathf.MoveTowards(_currentElevL, targetL, elevonRateDegPerSec * dt);
            _currentElevR = Mathf.MoveTowards(_currentElevR, targetR, elevonRateDegPerSec * dt);
            ApplyTransforms();

            ApplyAerodynamicForces();
        }

        private int ResolveEffectiveMode()
        {
            if (flapMode != ModeAuto)
            {
                activeStateText = flapMode == ModeAscentRetracted ? "Manual: Ascent"
                    : (flapMode == ModeReentry ? "Manual: Reentry" : "Manual: Landing");
                return flapMode;
            }

            if (HighLogic.LoadedSceneIsEditor || vessel == null)
            {
                activeStateText = "Auto: Ready";
                return ModeLanding;
            }

            // Detect attached V-droptank or active upper-atmosphere Stage 2 ascent burn so flap automatically stows clear of exhaust!
            bool hasVTank = HasAttachedVTank();
            bool stage2Ascent = vessel.ctrlState.mainThrottle > 0.15f &&
                                vessel.altitude > 20000.0 &&
                                vessel.altitude < 175000.0 &&
                                vessel.verticalSpeed > 5.0;

            if (hasVTank || stage2Ascent)
            {
                activeStateText = "Auto -> Ascent Retract";
                return ModeAscentRetracted;
            }

            if (vessel.mach > 1.6 || vessel.altitude > 22000.0)
            {
                activeStateText = "Auto -> Reentry (Thermal)";
                return ModeReentry;
            }

            activeStateText = "Auto -> Landing (Full)";
            return ModeLanding;
        }

        private bool HasAttachedVTank()
        {
            if (vessel == null) return false;
            var parts = vessel.parts;
            for (int i = 0; i < parts.Count; i++)
            {
                Part p = parts[i];
                if (p == null) continue;
                string pname = p.partInfo != null ? p.partInfo.name : p.name;
                if ((!string.IsNullOrEmpty(pname) && (pname.StartsWith("sc.vTank") || pname.StartsWith("sc_vTank")))
                    || p.FindModuleImplementing<ModuleStarClipperStaging>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        private float ComputeTargetTrimAngle(int mode)
        {
            if (mode == ModeAscentRetracted)
            {
                return retractAngleDeg;
            }
            float minWindward = (mode == ModeReentry) ? -Mathf.Abs(reentryMaxWindwardDeg) : trimMinDeg;
            return Mathf.Clamp(trimBiasDeg, minWindward, trimMaxDeg);
        }

        private void ApplyTransforms()
        {
            // Keep combined visual angle strictly inside BVH-verified [-57, +20 deg] clearance envelope.
            float visTrim = Mathf.Clamp(currentTrimDeg, retractAngleDeg, trimMaxDeg);
            float visElevL = Mathf.Clamp(_currentElevL, elevonDownDeg, elevonUpDeg);
            float visElevR = Mathf.Clamp(_currentElevR, elevonDownDeg, elevonUpDeg);

            if (_trimPivot != null)
            {
                _trimPivot.localRotation = _trimBaseRot * Quaternion.AngleAxis(visTrim, Vector3.right);
            }
            if (_elevonL != null)
            {
                _elevonL.localRotation = _elevLBaseRot * Quaternion.AngleAxis(visElevL, Vector3.right);
            }
            if (_elevonR != null)
            {
                _elevonR.localRotation = _elevRBaseRot * Quaternion.AngleAxis(visElevR, Vector3.right);
            }
        }

        private void ApplyAerodynamicForces()
        {
            _potentialPosTorque = Vector3.zero;
            _potentialNegTorque = Vector3.zero;

            if (_effectiveMode == ModeAscentRetracted || part.rb == null) return;
            double qKPa = vessel.dynamicPressurekPa;
            if (qKPa < 1e-4) return;

            Vector3 airVel = part.rb.velocity + Krakensbane.GetFrameVelocityV3f();
            float speed = airVel.magnitude;
            if (speed < 1f) return;

            Vector3 flowDir = airVel / speed;
            float q = (float)qKPa; // kN/m^2

            // Dorsal lift direction = -part.transform.forward (-Z in Unity)
            Vector3 dorsalUp = -part.transform.forward;
            Vector3 worldCop = part.transform.TransformPoint(copLocalOffset);

            // Compute lift/trim force on left and right halves independently for genuine pitch + roll moment!
            float halfArea = (trimFlapArea + elevonPairArea) * 0.5f;
            float rawAngleL = currentTrimDeg + _currentElevL;
            float rawAngleR = currentTrimDeg + _currentElevR;
            float effRadL = (rawAngleL + reflexIncidenceDeg) * Mathf.Deg2Rad;
            float effRadR = (rawAngleR + reflexIncidenceDeg) * Mathf.Deg2Rad;

            // Exact Mach compressibility curve mirrored 1:1 from scripts/verify_aero.py
            float mach = (float)vessel.mach;
            float machFactor = (mach < 1.2f) ? 1.0f : Mathf.Clamp(1.35f / Mathf.Sqrt(mach), 0.55f, 1.0f);

            // AoA relative to body belly plane (+ when nose pitches up into airflow)
            float bodyAoA = Mathf.Asin(Mathf.Clamp(Vector3.Dot(-flowDir, dorsalUp), -1f, 1f));

            Vector3 rightAxis = part.transform.right;
            Vector3 posL = worldCop - rightAxis * 2.15f;
            Vector3 posR = worldCop + rightAxis * 2.15f;

            // Stabilizing trailing-edge flap law (matches scripts/verify_aero.py):
            //   cl = (sin(0.25 * bodyAoA) * 0.85 - sin(effRad) * 2.15) * machFactor
            // Derivative d(cl)/d(bodyAoA) > 0 everywhere -> ALWAYS adds pitch stability (dM/dAoA < 0)!
            // Positive flap angle (trailing edge UP) makes cl negative -> pushes tail DOWN -> nose-UP pitch!
            float wakeTerm = Mathf.Sin(bodyAoA * 0.25f) * 0.85f;
            float clL = (wakeTerm - Mathf.Sin(effRadL) * 2.15f) * machFactor;
            float clR = (wakeTerm - Mathf.Sin(effRadR) * 2.15f) * machFactor;

            Vector3 liftDir = Vector3.ProjectOnPlane(dorsalUp, flowDir).normalized;
            if (liftDir.sqrMagnitude < 0.01f) liftDir = dorsalUp;

            Vector3 forceL = liftDir * (q * halfArea * clL);
            Vector3 forceR = liftDir * (q * halfArea * clR);

            // Profile + deflection drag on deflected flap
            float cdL = (0.015f + 0.45f * Mathf.Abs(Mathf.Sin(rawAngleL * Mathf.Deg2Rad))) * machFactor;
            float cdR = (0.015f + 0.45f * Mathf.Abs(Mathf.Sin(rawAngleR * Mathf.Deg2Rad))) * machFactor;
            Vector3 dragL = -flowDir * (q * halfArea * cdL);
            Vector3 dragR = -flowDir * (q * halfArea * cdR);

            part.rb.AddForceAtPosition(forceL + dragL, posL, ForceMode.Force);
            part.rb.AddForceAtPosition(forceR + dragR, posR, ForceMode.Force);

            // Report live positive-magnitude aerodynamic authority to Stock SAS / MechJeb2
            Vector3 com = vessel.CoM;
            float pitchArm = Mathf.Abs(Vector3.Dot(worldCop - com, part.transform.up));
            float totalArea = trimFlapArea + elevonPairArea;
            float maxPitchForce = q * totalArea * Mathf.Sin(elevonUpDeg * Mathf.Deg2Rad) * 2.15f * machFactor;
            float maxPitchTorque = maxPitchForce * Mathf.Max(2f, pitchArm);
            float maxRollTorque = q * halfArea * Mathf.Sin(12f * Mathf.Deg2Rad) * 2.15f * machFactor * 4.30f;

            Vector3 avail = new Vector3(
                maxPitchTorque * (pitchAuthorityPct * 0.01f),
                maxRollTorque * (rollAuthorityPct * 0.01f),
                0f);
            _potentialPosTorque = avail;
            _potentialNegTorque = avail;
        }

        private void UpdateThermalGlow()
        {
            if (_renderers == null || _mpb == null) return;
            float temp = (float)part.skinTemperature;
            float t = Mathf.InverseLerp(800f, 2600f, temp);
            Color glow = t > 0.01f ? new Color(t * 1.1f, t * t * 0.45f, t * t * t * 0.12f, 1f) : Color.black;

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissiveColorPropId, glow);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
