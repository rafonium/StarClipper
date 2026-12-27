using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarClipper
{
    /// <summary>
    /// Authentic Lockheed LS 200-10 passive/guided 60-degree "Over-the-Shoulder" V-Droptank staging module.
    ///
    /// Supports both single-part complete V-Tank (selfDecouple = true on sc_vTank) and legacy separate
    /// pivot-plus-tank stacks:
    /// 1. Cuts propellant crossfeed and temporarily disables orbiter-vs-tank collider snagging.
    /// 2. Smoothly rotates the V-tank around the aft dorsal ball-joint pivot (PivotArm) by +60 deg
    ///    upward over the orbiter's dorsal spine.
    /// 3. At 60 deg, severs the dorsal attachment joint, applies calibrated dorsal-up + aft separation
    ///    impulse and gentle over-the-shoulder pitch-up angular rate so the V-tank clears the nose and wings.
    /// </summary>
    public class ModuleStarClipperStaging : PartModule
    {
        private const int StateAttached = 0;
        private const int StateSwinging = 1;
        private const int StateJettisoned = 2;

        [KSPField]
        public string pivotTransformName = "PivotArm";

        [KSPField]
        public bool selfDecouple = true;

        [KSPField]
        public string decoupleNodeId = "orbiter";

        [KSPField]
        public float targetSwingAngle = 60f;

        [KSPField]
        public float swingSpeedDegPerSec = 28f;

        [KSPField]
        public float releaseVelocityDorsal = 2.8f;

        [KSPField]
        public float releaseVelocityAft = 1.4f;

        [KSPField]
        public float releasePitchRateDeg = 12f;

        [KSPField]
        public float colliderGraceSeconds = 2.5f;

        [KSPField(isPersistant = true, guiActive = false, guiActiveEditor = true, guiName = "Preview 60\u00B0 Swing",
            guiFormat = "F0", guiUnits = "\u00B0", groupName = "StarClipperStaging", groupDisplayName = "Star Clipper Staging")]
        [UI_FloatRange(minValue = 0f, maxValue = 60f, stepIncrement = 1f, scene = UI_Scene.Editor)]
        public float editorPreviewAngle = 0f;

        [KSPField(isPersistant = true)]
        public int stagingState = StateAttached;

        [KSPField(isPersistant = true)]
        public float currentSwingAngle = 0f;

        [KSPField(guiActive = true, guiActiveEditor = false, guiName = "V-Tank Status",
            groupName = "StarClipperStaging", groupDisplayName = "Star Clipper Staging")]
        public string statusDisplay = "Latched";

        private Transform _pivotTransform;
        private Quaternion _pivotBaseRot = Quaternion.identity;
        private readonly List<Part> _attachedTankParts = new List<Part>(8);
        private readonly List<Vector3> _initialChildRelPos = new List<Vector3>(8);
        private readonly List<Quaternion> _initialChildRelRot = new List<Quaternion>(8);
        private bool _collisionsIgnored;

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            _pivotTransform = part.FindModelTransform(pivotTransformName);
            if (_pivotTransform != null)
            {
                _pivotBaseRot = _pivotTransform.localRotation;
            }

            if (HighLogic.LoadedSceneIsEditor)
            {
                ApplyPivotVisual(editorPreviewAngle);
                UpdateUI();
                return;
            }

            if (stagingState == StateJettisoned)
            {
                ApplyPivotVisual(selfDecouple ? currentSwingAngle : 0f);
                statusDisplay = "Jettisoned";
            }
            else if (stagingState == StateSwinging)
            {
                ApplyPivotVisual(currentSwingAngle);
                statusDisplay = "Swinging...";
            }
            else
            {
                currentSwingAngle = 0f;
                ApplyPivotVisual(0f);
                statusDisplay = CanStageNow() ? "Latched (Armed)" : "Detached";
            }

            UpdateUI();
        }

        public override void OnActive()
        {
            if (stagingState == StateAttached && HighLogic.LoadedSceneIsFlight)
            {
                BeginOverTheShoulderStaging();
            }
        }

        [KSPEvent(guiActive = true, guiActiveEditor = false, guiName = "Stage V-Tank (60\u00B0 Swing)",
            groupName = "StarClipperStaging", groupDisplayName = "Star Clipper Staging")]
        public void TriggerStagingEvent()
        {
            if (stagingState == StateAttached)
            {
                BeginOverTheShoulderStaging();
            }
        }

        [KSPAction("Stage V-Tank (60\u00B0 Over-the-Shoulder)")]
        public void TriggerStagingAction(KSPActionParam param)
        {
            if (stagingState == StateAttached)
            {
                BeginOverTheShoulderStaging();
            }
        }

        [KSPEvent(guiActive = true, guiActiveEditor = false, guiName = "Emergency Instant Jettison",
            groupName = "StarClipperStaging", groupDisplayName = "Star Clipper Staging")]
        public void EmergencyJettisonEvent()
        {
            if (stagingState != StateJettisoned)
            {
                ExecuteFinalDecouple();
            }
        }

        public void Update()
        {
            if (HighLogic.LoadedSceneIsEditor)
            {
                ApplyPivotVisual(editorPreviewAngle);
            }
        }

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || stagingState != StateSwinging)
            {
                return;
            }

            float dt = TimeWarp.fixedDeltaTime;
            currentSwingAngle = Mathf.MoveTowards(currentSwingAngle, targetSwingAngle, swingSpeedDegPerSec * dt);
            ApplyPivotVisual(currentSwingAngle);
            if (!selfDecouple)
            {
                SyncSwingingSubtreeTransforms();
            }
            statusDisplay = string.Format("Swinging {0:F0}\u00B0 / {1:F0}\u00B0", currentSwingAngle, targetSwingAngle);

            if (currentSwingAngle >= targetSwingAngle - 0.1f)
            {
                ExecuteFinalDecouple();
            }
        }

        private Part FindTankRoot()
        {
            if (selfDecouple)
            {
                return part.parent != null ? part : null;
            }

            AttachNode node = part.FindAttachNode(decoupleNodeId);
            if (node != null && node.attachedPart != null && node.attachedPart != part.parent)
            {
                return node.attachedPart;
            }

            for (int i = 0; i < part.children.Count; i++)
            {
                if (part.children[i] != null) return part.children[i];
            }
            return null;
        }

        private bool CanStageNow()
        {
            return FindTankRoot() != null;
        }

        private void CollectSubtree(Part root, List<Part> result)
        {
            if (root == null) return;
            result.Add(root);
            for (int i = 0; i < root.children.Count; i++)
            {
                CollectSubtree(root.children[i], result);
            }
        }

        private void BeginOverTheShoulderStaging()
        {
            Part tankRoot = FindTankRoot();
            if (tankRoot == null)
            {
                stagingState = StateJettisoned;
                statusDisplay = "Detached";
                UpdateUI();
                return;
            }

            part.fuelCrossFeed = false;

            _attachedTankParts.Clear();
            _initialChildRelPos.Clear();
            _initialChildRelRot.Clear();
            CollectSubtree(tankRoot, _attachedTankParts);

            if (!selfDecouple)
            {
                Transform pivotFrame = _pivotTransform != null ? _pivotTransform : part.transform;
                for (int i = 0; i < _attachedTankParts.Count; i++)
                {
                    Part tp = _attachedTankParts[i];
                    _initialChildRelPos.Add(pivotFrame.InverseTransformPoint(tp.transform.position));
                    _initialChildRelRot.Add(Quaternion.Inverse(pivotFrame.rotation) * tp.transform.rotation);
                }
            }

            SetSubtreeCollisionIgnore(_attachedTankParts, true);
            _collisionsIgnored = true;

            stagingState = StateSwinging;
            currentSwingAngle = 0f;
            statusDisplay = "Releasing Fwd Latch...";
            UpdateUI();

            ScreenMessages.PostScreenMessage("Star Clipper: Forward latch released \u2014 rotating V-Tank 60\u00B0 over-the-shoulder", 3.5f, ScreenMessageStyle.UPPER_CENTER);
        }

        private void SyncSwingingSubtreeTransforms()
        {
            if (_attachedTankParts.Count == 0) return;

            Transform pivotFrame = _pivotTransform != null ? _pivotTransform : part.transform;
            for (int i = 0; i < _attachedTankParts.Count; i++)
            {
                Part tp = _attachedTankParts[i];
                if (tp == null) continue;
                Vector3 worldPos = pivotFrame.TransformPoint(_initialChildRelPos[i]);
                Quaternion worldRot = pivotFrame.rotation * _initialChildRelRot[i];
                tp.transform.position = worldPos;
                tp.transform.rotation = worldRot;
                if (tp.rb != null)
                {
                    tp.rb.position = worldPos;
                    tp.rb.rotation = worldRot;
                }
            }
        }

        private void ExecuteFinalDecouple()
        {
            Part tankRoot = FindTankRoot();
            Vessel orbiterVessel = vessel;
            stagingState = StateJettisoned;
            statusDisplay = "Jettisoned";

            if (tankRoot != null)
            {
                if (_attachedTankParts.Count == 0)
                {
                    CollectSubtree(tankRoot, _attachedTankParts);
                }

                if (!_collisionsIgnored)
                {
                    SetSubtreeCollisionIgnore(_attachedTankParts, true);
                    _collisionsIgnored = true;
                }

                // Compute separation vector in world space from parent orbiter frame:
                // Orbiter dorsal = -forward (-Z in Unity), aft = -up (-Y in Unity).
                // Unity LH: -right angular velocity continues the over-the-shoulder (+Y -> -Z) pitch!
                Transform refT = (selfDecouple && part.parent != null) ? part.parent.transform : part.transform;
                Vector3 sepWorld = (-refT.forward * releaseVelocityDorsal)
                                 + (-refT.up * releaseVelocityAft);
                Vector3 pitchAxis = -refT.right;
                float pitchRad = releasePitchRateDeg * Mathf.Deg2Rad;

                // Detach the V-tank cleanly into its own vessel!
                tankRoot.decouple(0f);

                for (int i = 0; i < _attachedTankParts.Count; i++)
                {
                    Part tp = _attachedTankParts[i];
                    if (tp != null && tp.rb != null)
                    {
                        tp.rb.AddForce(sepWorld, ForceMode.VelocityChange);
                        tp.rb.angularVelocity += pitchAxis * pitchRad;
                    }
                }

                StartCoroutine(RestoreCollisionsAfterDelay(orbiterVessel, new List<Part>(_attachedTankParts), colliderGraceSeconds));
            }

            if (!selfDecouple)
            {
                currentSwingAngle = 0f;
                ApplyPivotVisual(0f);
            }
            UpdateUI();

            ScreenMessages.PostScreenMessage("Star Clipper: Aft pivot released \u2014 V-Tank clear!", 3.0f, ScreenMessageStyle.UPPER_CENTER);
        }

        private void ApplyPivotVisual(float angleDeg)
        {
            if (_pivotTransform == null) return;
            // Unity LH: rotating around +X by -angleDeg swings +Y (noseward) toward -Z (dorsal/over-the-shoulder)!
            _pivotTransform.localRotation = _pivotBaseRot * Quaternion.AngleAxis(-angleDeg, Vector3.right);
        }

        private void SetSubtreeCollisionIgnore(List<Part> tankParts, bool ignore)
        {
            if (vessel == null || tankParts == null || tankParts.Count == 0) return;

            HashSet<Part> tankSet = new HashSet<Part>(tankParts);
            List<Collider> orbColliders = new List<Collider>(64);
            List<Collider> tankColliders = new List<Collider>(32);

            for (int i = 0; i < vessel.parts.Count; i++)
            {
                Part p = vessel.parts[i];
                if (p == null) continue;
                Collider[] cols = p.GetComponentsInChildren<Collider>(true);
                if (tankSet.Contains(p))
                {
                    tankColliders.AddRange(cols);
                }
                else
                {
                    orbColliders.AddRange(cols);
                }
            }

            for (int i = 0; i < orbColliders.Count; i++)
            {
                Collider oc = orbColliders[i];
                if (oc == null) continue;
                for (int j = 0; j < tankColliders.Count; j++)
                {
                    Collider tc = tankColliders[j];
                    if (tc != null)
                    {
                        Physics.IgnoreCollision(oc, tc, ignore);
                    }
                }
            }
        }

        private IEnumerator RestoreCollisionsAfterDelay(Vessel orbiterVessel, List<Part> tankParts, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (orbiterVessel == null || tankParts == null) yield break;

            List<Collider> orbColliders = new List<Collider>(64);
            List<Collider> tankColliders = new List<Collider>(32);

            for (int i = 0; i < orbiterVessel.parts.Count; i++)
            {
                Part p = orbiterVessel.parts[i];
                if (p != null)
                {
                    orbColliders.AddRange(p.GetComponentsInChildren<Collider>(true));
                }
            }

            for (int i = 0; i < tankParts.Count; i++)
            {
                Part tp = tankParts[i];
                if (tp != null)
                {
                    tankColliders.AddRange(tp.GetComponentsInChildren<Collider>(true));
                }
            }

            for (int i = 0; i < orbColliders.Count; i++)
            {
                Collider oc = orbColliders[i];
                if (oc == null) continue;
                for (int j = 0; j < tankColliders.Count; j++)
                {
                    Collider tc = tankColliders[j];
                    if (tc != null)
                    {
                        Physics.IgnoreCollision(oc, tc, false);
                    }
                }
            }
        }

        private void UpdateUI()
        {
            bool canStage = stagingState == StateAttached && HighLogic.LoadedSceneIsFlight && CanStageNow();
            BaseEvent stageEv = Events["TriggerStagingEvent"];
            if (stageEv != null) stageEv.active = canStage;

            BaseEvent emergEv = Events["EmergencyJettisonEvent"];
            if (emergEv != null) emergEv.active = stagingState != StateJettisoned && HighLogic.LoadedSceneIsFlight && CanStageNow();
        }
    }
}
