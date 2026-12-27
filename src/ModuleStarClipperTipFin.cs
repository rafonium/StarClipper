using UnityEngine;

namespace StarClipper
{
    /// <summary>
    /// Controls Star Clipper's dedicated Left (sc_tipFinL) and Right (sc_tipFinR) tangent-blended
    /// 60-degree canted lifting fins:
    /// - Real aerodynamic rudder yaw force + inward pitch-trim coupling along the exact canted ClarkY normal.
    /// - Shuttle-style active yaw-rate damping & high-AoA bank-turn roll-to-yaw coordination so
    ///   34-45 deg reentry S-turns are crisp, coordinated, and completely spin-proof.
    /// - Real split lower trailing-edge speed-brake drag on Brakes / PAW toggle.
    /// - Implements ITorqueProvider so Stock SAS / MechJeb2 account for live fin yaw authority.
    /// </summary>
    public class ModuleStarClipperTipFin : PartModule, ITorqueProvider
    {
        [KSPField]
        public string rudderTransformName = "RudderPivot";

        [KSPField]
        public string speedBrakeTransformName = "SpeedBrakePivot";

        [KSPField]
        public float maxRudderDeg = 25f;

        [KSPField]
        public float maxSpeedBrakeDeg = 45f;

        [KSPField]
        public float actuatorSpeedDeg = 55f;

        // Effective coupled trailing-edge rudder & speed-brake aerodynamic areas (m^2 per fin).
        [KSPField]
        public float rudderArea = 4.5f;

        [KSPField]
        public float speedBrakeArea = 2.2f;

        [KSPField]
        public float yawRateDampingGain = 0.75f;

        [KSPField]
        public float bankCoordGain = 0.50f;

        [KSPField]
        public bool isLeftWing = false;

        [KSPField]
        public bool autoMirrorCounterpart = false;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Rudder Trim Bias",
            guiFormat = "F0", guiUnits = "\u00B0", groupName = "StarClipperFin", groupDisplayName = "Canted Tip Fin")]
        [UI_FloatRange(minValue = 0f, maxValue = 25f, stepIncrement = 1f, scene = UI_Scene.All, affectSymCounterparts = UI_Scene.All)]
        public float inwardRudderBiasDeg = 0f;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Speed Brake",
            groupName = "StarClipperFin", groupDisplayName = "Canted Tip Fin")]
        [UI_Toggle(enabledText = "Deployed", disabledText = "Stowed", scene = UI_Scene.All, affectSymCounterparts = UI_Scene.All)]
        public bool speedBrakeDeployed = false;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Yaw Damper & Bank Coord",
            groupName = "StarClipperFin", groupDisplayName = "Canted Tip Fin")]
        [UI_Toggle(enabledText = "Active", disabledText = "Off", scene = UI_Scene.All, affectSymCounterparts = UI_Scene.All)]
        public bool yawDamperEnabled = true;

        private Transform _rudderPivot;
        private Transform _brakePivot;
        private Quaternion _rudderBaseRot = Quaternion.identity;
        private Quaternion _brakeBaseRot = Quaternion.identity;
        private float _curRudderDeg;
        private float _curBrakeDeg;
        private bool _isPort;

        private Vector3 _potentialTorque;

        public void GetPotentialTorque(out Vector3 pos, out Vector3 neg)
        {
            pos = _potentialTorque;
            neg = _potentialTorque;
        }

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            _isPort = isLeftWing;

            if (!_isPort && autoMirrorCounterpart && part.parent != null)
            {
                Vector3 localInParent = part.parent.transform.InverseTransformPoint(part.transform.position);
                if (localInParent.x < -0.15f)
                {
                    _isPort = true;
                }
            }

            _rudderPivot = part.FindModelTransform(rudderTransformName);
            _brakePivot = part.FindModelTransform(speedBrakeTransformName);
            if (_rudderPivot != null) _rudderBaseRot = _rudderPivot.localRotation;
            if (_brakePivot != null) _brakeBaseRot = _brakePivot.localRotation;
        }

        [KSPAction("Toggle Fin Speed Brakes", KSPActionGroup.Brakes)]
        public void ToggleSpeedBrakeAction(KSPActionParam param)
        {
            speedBrakeDeployed = !speedBrakeDeployed;
        }

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null) return;

            float dt = TimeWarp.fixedDeltaTime;
            float sideSign = _isPort ? -1f : 1f;

            float yawInput = vessel.ctrlState.yaw;

            // Active yaw-rate damping + Shuttle-style high-AoA roll-to-yaw bank coordination
            if (yawDamperEnabled && part.rb != null && vessel.ReferenceTransform != null && vessel.dynamicPressurekPa > 0.05)
            {
                Transform refT = vessel.ReferenceTransform;
                Vector3 localOmega = refT.InverseTransformVector(part.rb.angularVelocity);
                float qBlend = Mathf.Clamp01((float)(vessel.dynamicPressurekPa / 1.5));

                // KSP Unity LH ReferenceTransform: localOmega.z < 0 is yaw-RIGHT; adding +localOmega.z damps yaw rate!
                float yawDamp = Mathf.Clamp(localOmega.z * yawRateDampingGain * qBlend, -0.65f, 0.65f);
                yawInput += yawDamp;

                // High-AoA bank coordination: at AoA > 18 deg during reentry, rolling around body axis
                // couples into sideslip unless coordinated rudder yaw is mixed in (real Space Shuttle FCS!).
                Vector3 airVel = part.rb.velocity + Krakensbane.GetFrameVelocityV3f();
                float speed = airVel.magnitude;
                if (speed > 20f)
                {
                    Vector3 flowDir = airVel / speed;
                    float sinAoA = Vector3.Dot(-flowDir, -refT.forward); // + when nose pitched up
                    if (sinAoA > 0.30f && vessel.mach > 1.5)
                    {
                        float coordBlend = Mathf.InverseLerp(0.30f, 0.65f, sinAoA) * bankCoordGain * qBlend;
                        yawInput += vessel.ctrlState.roll * coordBlend;
                    }
                }
                yawInput = Mathf.Clamp(yawInput, -1f, 1f);
            }

            float targetRudder = Mathf.Clamp(yawInput * maxRudderDeg - sideSign * inwardRudderBiasDeg, -maxRudderDeg, maxRudderDeg);

            bool braking = speedBrakeDeployed || vessel.ActionGroups[KSPActionGroup.Brakes];
            float targetBrake = braking ? (-sideSign * maxSpeedBrakeDeg) : 0f;

            _curRudderDeg = Mathf.MoveTowards(_curRudderDeg, targetRudder, actuatorSpeedDeg * dt);
            _curBrakeDeg = Mathf.MoveTowards(_curBrakeDeg, targetBrake, actuatorSpeedDeg * dt);

            if (_rudderPivot != null)
            {
                _rudderPivot.localRotation = _rudderBaseRot * Quaternion.AngleAxis(_curRudderDeg, Vector3.forward);
            }
            if (_brakePivot != null)
            {
                _brakePivot.localRotation = _brakeBaseRot * Quaternion.AngleAxis(_curBrakeDeg, Vector3.forward);
            }

            ApplyAerodynamicForces();
        }

        private void ApplyAerodynamicForces()
        {
            _potentialTorque = Vector3.zero;
            if (part.rb == null) return;

            double qKPa = vessel.dynamicPressurekPa;
            if (qKPa < 1e-4) return;

            Vector3 airVel = part.rb.velocity + Krakensbane.GetFrameVelocityV3f();
            float speed = airVel.magnitude;
            if (speed < 1f) return;

            Vector3 flowDir = airVel / speed;
            float q = (float)qKPa; // kN/m^2
            float mach = (float)vessel.mach;
            float machFactor = (mach < 1.2f) ? 1.0f : Mathf.Clamp(1.25f / Mathf.Sqrt(mach), 0.45f, 1.0f);

            // 1. Active Rudder Aerodynamic Force:
            // Verified against geometry.py: positive _curRudderDeg deflects trailing edge toward +_rudderPivot.right,
            // generating restoring normal force along -_rudderPivot.right (yaw RIGHT for +yaw, nose-UP for inward bias!).
            if (_rudderPivot != null)
            {
                Vector3 rudPos = _rudderPivot.position;
                Vector3 normalDir = Vector3.ProjectOnPlane(-_rudderPivot.right, flowDir).normalized;
                if (normalDir.sqrMagnitude < 0.01f) normalDir = -_rudderPivot.right;

                float sinRud = Mathf.Sin(_curRudderDeg * Mathf.Deg2Rad);
                float fRud = q * rudderArea * sinRud * 1.15f * machFactor;
                float dRud = q * rudderArea * (0.01f + 0.35f * Mathf.Abs(sinRud)) * machFactor;

                part.rb.AddForceAtPosition(normalDir * fRud - flowDir * dRud, rudPos, ForceMode.Force);

                // Report live positive-magnitude yaw authority to Stock SAS / MechJeb2
                float yawArm = Mathf.Max(2f, Vector3.Distance(rudPos, vessel.CoM));
                float maxYawForce = q * rudderArea * Mathf.Sin(maxRudderDeg * Mathf.Deg2Rad) * 1.15f * 0.866f * machFactor;
                _potentialTorque = new Vector3(0f, 0f, maxYawForce * yawArm);
            }

            // 2. Active Split Speed-Brake Drag + Gentle Inward Pitch-Trim Coupling:
            if (_brakePivot != null && Mathf.Abs(_curBrakeDeg) > 0.2f)
            {
                Vector3 brkPos = _brakePivot.position;
                float sinBrk = Mathf.Sin(_curBrakeDeg * Mathf.Deg2Rad);
                float dBrk = q * speedBrakeArea * 1.25f * Mathf.Abs(sinBrk) * machFactor;

                // Symmetrical inward deployment cancels lateral force and yields subtle nose-up pitch trim
                Vector3 brkNormal = Vector3.ProjectOnPlane(-_brakePivot.right, flowDir).normalized;
                if (brkNormal.sqrMagnitude < 0.01f) brkNormal = -_brakePivot.right;
                float fBrkNormal = q * speedBrakeArea * sinBrk * 0.45f * machFactor;

                part.rb.AddForceAtPosition(brkNormal * fBrkNormal - flowDir * dBrk, brkPos, ForceMode.Force);
            }
        }
    }
}
