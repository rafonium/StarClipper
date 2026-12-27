using System;
using UnityEngine;

namespace StarClipper
{
    /// <summary>
    /// Dual hinged split cargo bay door animator implementing KSP's IScalarModule interface so stock
    /// ModuleCargoBay shields payloads seamlessly when closed and exposes them when open.
    /// Also interlocks integrated door-mounted space radiators (ModuleActiveRadiator) so radiators
    /// only radiate heat when the payload bay doors are open in space.
    /// </summary>
    public class ModuleStarClipperPayloadDoors : PartModule, IScalarModule
    {
        [KSPField]
        public string doorLeftTransformName = "DoorPivotL";

        [KSPField]
        public string doorRightTransformName = "DoorPivotR";

        [KSPField]
        public float openAngleDeg = 125f;

        [KSPField]
        public float openDurationSeconds = 4.5f;

        [KSPField]
        public string scalarModuleID = "payloadDoors";

        [KSPField(isPersistant = true)]
        public bool doorsOpen = false;

        [KSPField(isPersistant = true)]
        public float openFraction = 0f;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Door Open Limit",
            guiFormat = "F0", guiUnits = "%", groupName = "StarClipperBay", groupDisplayName = "Payload Bay")]
        [UI_FloatRange(minValue = 25f, maxValue = 100f, stepIncrement = 5f, scene = UI_Scene.All)]
        public float openLimitPct = 100f;

        private Transform _doorL;
        private Transform _doorR;
        private Quaternion _baseRotL = Quaternion.identity;
        private Quaternion _baseRotR = Quaternion.identity;
        private bool _wasMoving;
        private ModuleActiveRadiator _radiator;

        private readonly EventData<float, float> _onMoving = new EventData<float, float>("StarClipperDoorsMoving");
        private readonly EventData<float> _onStop = new EventData<float>("StarClipperDoorsStop");

        public string ScalarModuleID => scalarModuleID;
        public float GetScalar => openFraction;
        public bool CanMove => true;
        public EventData<float, float> OnMoving => _onMoving;
        public EventData<float> OnStop => _onStop;

        public void SetScalar(float t)
        {
            openFraction = Mathf.Clamp01(t);
            doorsOpen = openFraction > 0.5f;
            ApplyDoorRotations();
            UpdateLabels();
            _onStop.Fire(openFraction);
        }

        public void SetUIRead(bool state) { }
        public void SetUIWrite(bool state)
        {
            BaseEvent ev = Events["ToggleDoorsEvent"];
            if (ev != null) ev.active = state;
        }

        public bool IsMoving()
        {
            float target = doorsOpen ? (openLimitPct * 0.01f) : 0f;
            return !Mathf.Approximately(openFraction, target);
        }

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            _doorL = part.FindModelTransform(doorLeftTransformName);
            _doorR = part.FindModelTransform(doorRightTransformName);
            if (_doorL != null) _baseRotL = _doorL.localRotation;
            if (_doorR != null) _baseRotR = _doorR.localRotation;

            _radiator = part.FindModuleImplementing<ModuleActiveRadiator>();

            openFraction = doorsOpen ? (openLimitPct * 0.01f) : 0f;
            ApplyDoorRotations();
            UpdateLabels();
        }

        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Open Payload Bay Doors",
            groupName = "StarClipperBay", groupDisplayName = "Payload Bay")]
        public void ToggleDoorsEvent()
        {
            float prev = openFraction;
            doorsOpen = !doorsOpen;
            float target = doorsOpen ? (openLimitPct * 0.01f) : 0f;
            _onMoving.Fire(prev, target);
            _wasMoving = true;
            UpdateLabels();
        }

        [KSPAction("Toggle Payload Bay Doors")]
        public void ToggleDoorsAction(KSPActionParam param)
        {
            ToggleDoorsEvent();
        }

        [KSPAction("Open Payload Bay Doors")]
        public void OpenDoorsAction(KSPActionParam param)
        {
            if (!doorsOpen) ToggleDoorsEvent();
        }

        [KSPAction("Close Payload Bay Doors")]
        public void CloseDoorsAction(KSPActionParam param)
        {
            if (doorsOpen) ToggleDoorsEvent();
        }

        public void Update()
        {
            float target = doorsOpen ? (openLimitPct * 0.01f) : 0f;
            float speed = 1f / Mathf.Max(0.5f, openDurationSeconds);

            if (!Mathf.Approximately(openFraction, target))
            {
                openFraction = Mathf.MoveTowards(openFraction, target, speed * Time.deltaTime);
                ApplyDoorRotations();
                _wasMoving = true;
            }
            else if (_wasMoving)
            {
                _wasMoving = false;
                _onStop.Fire(openFraction);
            }

            // Interlock door-mounted radiators when doors close in flight.
            if (HighLogic.LoadedSceneIsFlight && _radiator != null)
            {
                if (openFraction < 0.70f && _radiator.IsCooling)
                {
                    _radiator.Shutdown();
                }
            }
        }

        private void ApplyDoorRotations()
        {
            float angle = openAngleDeg * Mathf.SmoothStep(0f, 1f, openFraction);
            // Left door hinge is on -X side (rotates around +Y outward); right door on +X side (opposite sign).
            if (_doorL != null)
            {
                _doorL.localRotation = _baseRotL * Quaternion.AngleAxis(-angle, Vector3.up);
            }
            if (_doorR != null)
            {
                _doorR.localRotation = _baseRotR * Quaternion.AngleAxis(angle, Vector3.up);
            }
        }

        private void UpdateLabels()
        {
            BaseEvent ev = Events["ToggleDoorsEvent"];
            if (ev != null)
            {
                ev.guiName = doorsOpen ? "Close Payload Bay Doors" : "Open Payload Bay Doors";
            }
        }
    }
}
