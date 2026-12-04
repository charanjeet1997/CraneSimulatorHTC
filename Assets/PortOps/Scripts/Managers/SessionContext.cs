namespace PortOps.Managers
{
    /// <summary>Choices made in the lobby, carried into the cabin scene. Plain data, set before scene load.</summary>
    public sealed class SessionContext
    {
        public static SessionContext Current { get; set; } = new SessionContext();

        public SessionMode Mode = SessionMode.Learn;
        public CraneType Crane = CraneType.STS;
        public string ScenarioId = "STS-01";
        public string OperatorId; // optional, supervised installs only

        public AssistanceLevel Assistance => Mode switch
        {
            SessionMode.Explore => AssistanceLevel.Full,
            SessionMode.Learn => AssistanceLevel.Guided,
            _ => AssistanceLevel.None
        };
    }
}
