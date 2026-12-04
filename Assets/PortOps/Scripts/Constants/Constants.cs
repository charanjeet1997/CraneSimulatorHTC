namespace PortOps
{
    public static class ObserverNameConstants
    {
        public const string OnSpreaderStateChanged = "OnSpreaderStateChanged"; // SpreaderState
        public const string OnTwistlocksChanged = "OnTwistlocksChanged";       // int (locked corners 0..4)
        public const string OnCommandDenied = "OnCommandDenied";               // InterlockReason
        public const string OnEmergencyStop = "OnEmergencyStop";               // bool (active)
        public const string OnJobStateChanged = "OnJobStateChanged";           // JobController
        public const string OnScenarioCompleted = "OnScenarioCompleted";       // ScenarioRunner
        public const string OnSimulationEvent = "OnSimulationEvent";           // SimulationEvent
        public const string OnReportReady = "OnReportReady";                   // SessionReport
        public const string OnMissionStep = "OnMissionStep";                   // MissionStepState
        public const string OnMissionCompleted = "OnMissionCompleted";         // MissionRunner
        public const string OnCranePower = "OnCranePower";                     // bool (on)
    }

    /// <summary>Stable event type ids written to the session JSON. Never rename (breaks old reports).</summary>
    public static class SimEventTypes
    {
        public const string SessionStarted = "session.started";
        public const string SessionEnded = "session.ended";
        public const string SessionAbandoned = "session.abandoned";
        public const string JobStarted = "job.started";
        public const string JobCompleted = "job.completed";
        public const string LockEngaged = "spreader.locked";
        public const string UnlockEngaged = "spreader.unlocked";
        public const string InterlockDenied = "interlock.denied";
        public const string HighSway = "load.highSway";
        public const string Collision = "load.collision";
        public const string Placement = "load.placement";
        public const string EmergencyStop = "crane.estop";
        public const string EmergencyReset = "crane.estopReset";
        public const string ChecklistAck = "checklist.ack";
        public const string HintUsed = "training.hint";
        public const string CranePower = "crane.power";
    }
}
