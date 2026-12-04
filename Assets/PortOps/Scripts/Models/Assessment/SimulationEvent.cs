using System;

namespace PortOps.Assessment
{
    /// <summary>Semantic domain event. Elapsed time is stamped by SessionRecorder, not the sender.</summary>
    [Serializable]
    public sealed class SimulationEvent
    {
        public string type;
        public EventSeverity severity;
        public float elapsedSeconds;
        public string jobId;
        public string message;
        public float value;
        public string reason;

        public SimulationEvent(string type, EventSeverity severity, string message, float value = 0f, string jobId = null, string reason = null)
        {
            this.type = type;
            this.severity = severity;
            this.message = message;
            this.value = value;
            this.jobId = jobId;
            this.reason = reason;
        }
    }

    /// <summary>Raise a semantic event; SessionRecorder (if present) records it.</summary>
    public static class SimEvents
    {
        public static string CurrentJobId { get; set; }

        public static void Raise(string type, EventSeverity severity, string message, float value = 0f, string reason = null)
        {
            Observers.Get<SimulationEvent>(ObserverNameConstants.OnSimulationEvent)?
                .Notify(new SimulationEvent(type, severity, message, value, CurrentJobId, reason));
        }
    }
}
