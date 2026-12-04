namespace PortOps.Crane
{
    /// <summary>Substitutable input source (Direct Thumbstick vs Virtual Lever).</summary>
    public interface ICraneCommandSource
    {
        CraneCommand ReadCommand();
    }

    /// <summary>One motion axis. Implementations must honour Stop() and limits (LSP).</summary>
    public interface ICraneMotionAxis
    {
        CraneAxisKind Kind { get; }
        float Position { get; }
        float Velocity { get; }
        float Acceleration { get; }
        void ApplyInput(float normalized, float fixedDeltaTime);
        void Stop();
    }
}

namespace PortOps.Assessment
{
    public interface IAssessmentEventSink
    {
        void Record(SimulationEvent simulationEvent);
    }
}
