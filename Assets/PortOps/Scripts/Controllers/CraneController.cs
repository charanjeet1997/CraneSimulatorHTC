using PortOps.Assessment;
using PortOps.Cargo;
using PortOps.Crane;
using PortOps.Data;
using ServiceLocatorFramework;
using UnityEngine;

namespace PortOps.Controllers
{
    /// <summary>Enables operation, routes commands through interlocks to axes/spreader. Never draws UI or scores.</summary>
    public sealed class CraneController : MonoBehaviour
    {
        [SerializeField] private CraneDefinition definition;
        [SerializeField] private CraneAxis hoist, trolley, gantry;
        [SerializeField] private SpreaderController spreader;
        [SerializeField] private SuspendedLoadSway sway;
        [SerializeField] private CraneSafetyInterlocks interlocks;
        [SerializeField] private MonoBehaviour commandSource; // ICraneCommandSource

        private ICraneCommandSource source;
        private InterlockReason lastDenied;
        private bool highSwayLogged;
        private bool lockHeld, unlockHeld;
        private PlacementValidator validator;

        public bool Operating { get; set; }
        public CraneDefinition Definition => definition;
        public CraneAxis Hoist => hoist;
        public CraneAxis Trolley => trolley;
        public CraneAxis Gantry => gantry;
        public SpreaderController Spreader => spreader;
        public SuspendedLoadSway Sway => sway;
        public CraneSafetyInterlocks Interlocks => interlocks;
        public InterlockReason LastDenied => lastDenied;

        public void Configure(CraneDefinition d, CraneAxis h, CraneAxis t, CraneAxis g, SpreaderController s, SuspendedLoadSway sw, CraneSafetyInterlocks il, MonoBehaviour src)
        {
            definition = d; hoist = h; trolley = t; gantry = g; spreader = s; sway = sw; interlocks = il; commandSource = src;
        }

        private void Awake()
        {
            ServiceLocator.Current.Register(this);
            source = commandSource as ICraneCommandSource;
            hoist.Initialize(definition.hoist);
            trolley.Initialize(definition.trolley);
            gantry.Initialize(definition.gantry);
            spreader.Configure(definition);
            interlocks.Configure(definition, spreader);
        }

        private void OnDestroy()
        {
            if (ServiceLocator.Current != null && ServiceLocator.Current.Has<CraneController>())
                ServiceLocator.Current.Unregister<CraneController>();
        }

        public void SetCommandSource(ICraneCommandSource s) => source = s;

        public void EmergencyStop()
        {
            if (interlocks.EmergencyStopActive) return;
            interlocks.SetEmergencyStop(true);
            hoist.Stop(); trolley.Stop(); gantry.Stop();
            SimEvents.Raise(SimEventTypes.EmergencyStop, EventSeverity.Major, "Emergency stop pressed");
            Observers.Get<bool>(ObserverNameConstants.OnEmergencyStop)?.Notify(true);
        }

        /// <summary>Explicit reset flow: only when all inputs are neutral.</summary>
        public bool ResetEmergencyStop()
        {
            var c = source?.ReadCommand() ?? CraneCommand.None;
            if (!interlocks.EmergencyStopActive || c.Hoist != 0 || c.Trolley != 0 || c.Gantry != 0) return false;
            interlocks.SetEmergencyStop(false);
            SimEvents.Raise(SimEventTypes.EmergencyReset, EventSeverity.Info, "Emergency stop reset with controls neutral");
            Observers.Get<bool>(ObserverNameConstants.OnEmergencyStop)?.Notify(false);
            return true;
        }

        public void ResetEmergencyStopButton() => ResetEmergencyStop();

        public bool PowerOn => interlocks.PowerOn;

        /// <summary>START / STOP console button. Power-off halts drives; E-stop still works.</summary>
        public void TogglePower()
        {
            interlocks.PowerOn = !interlocks.PowerOn;
            if (!interlocks.PowerOn) { hoist.Stop(); trolley.Stop(); gantry.Stop(); }
            SimEvents.Raise(SimEventTypes.CranePower, EventSeverity.Info, interlocks.PowerOn ? "Crane powered on" : "Crane powered off");
            Observers.Get<bool>(ObserverNameConstants.OnCranePower)?.Notify(interlocks.PowerOn);
        }

        public void RequestLock() => Try(interlocks.CanLock(), spreader.BeginLock);
        public void RequestUnlock() => Try(interlocks.CanUnlock(), spreader.BeginUnlock);

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var cmd = Operating && source != null ? source.ReadCommand() : CraneCommand.None;

            if (cmd.EmergencyStop) EmergencyStop();
            if (cmd.RequestLock && !lockHeld) RequestLock();
            if (cmd.RequestUnlock && !unlockHeld) RequestUnlock();
            lockHeld = cmd.RequestLock; unlockHeld = cmd.RequestUnlock;

            CapHoist();
            Drive(trolley, cmd.Trolley, dt);
            Drive(gantry, cmd.Gantry, dt);
            Drive(hoist, -cmd.Hoist, dt, cmd.Hoist); // axis position = rope length; hoist up shortens rope

            spreader.Tick(dt);
            sway.Grounded = spreader.IsGrounded;
            sway.Simulate(hoist.Position, trolley.Acceleration, gantry.Acceleration, dt);
            WatchSway();
        }

        private void Drive(CraneAxis axis, float input, float dt, float interlockInput = float.NaN)
        {
            var d = interlocks.CanMove(axis.Kind, float.IsNaN(interlockInput) ? input : interlockInput);
            if (!d.Allowed) { Deny(d.Reason); input = 0f; }
            axis.ApplyInput(input, dt);
        }

        /// <summary>Rope cannot pay out past the surface under the spreader (or under the carried load).</summary>
        private void CapHoist()
        {
            if (!validator) ServiceLocator.Current.IsExist(out validator);
            float gap = float.PositiveInfinity;
            if (spreader.Carried && validator) gap = validator.SupportGap(spreader.Carried, out _);
            else if (spreader.Candidate) gap = spreader.VerticalGap;
            if (float.IsInfinity(gap)) hoist.ClearDynamicMax();
            else hoist.SetDynamicMax(hoist.Position + Mathf.Max(0f, gap));
        }

        private void Try(CommandDecision d, System.Action action)
        {
            if (d.Allowed) action();
            else Deny(d.Reason, true);
        }

        private void Deny(InterlockReason reason, bool explicitRequest = false)
        {
            if (reason == lastDenied && !explicitRequest) return; // log once per held attempt
            lastDenied = reason;
            if (reason != InterlockReason.EmergencyStopActive || explicitRequest)
                SimEvents.Raise(SimEventTypes.InterlockDenied, CraneSafetyInterlocks.SeverityOf(reason), InterlockText.For(reason), 0f, reason.ToString());
            Observers.Get<InterlockReason>(ObserverNameConstants.OnCommandDenied)?.Notify(reason);
        }

        private void LateUpdate()
        {
            if (lastDenied != InterlockReason.None && source != null)
            {
                var c = source.ReadCommand();
                if (c.Hoist == 0 && c.Trolley == 0 && c.Gantry == 0 && !c.RequestLock && !c.RequestUnlock) lastDenied = InterlockReason.None;
            }
        }

        private void WatchSway()
        {
            float deg = sway.SwayDegrees;
            if (!highSwayLogged && deg > definition.highSwayDegrees && spreader.State == SpreaderState.Loaded)
            {
                highSwayLogged = true;
                SimEvents.Raise(SimEventTypes.HighSway, EventSeverity.Minor, "Moved with excessive load swing", deg);
            }
            else if (highSwayLogged && deg < definition.highSwayDegrees * 0.5f) highSwayLogged = false;
        }
    }
}
