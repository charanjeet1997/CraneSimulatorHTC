using System;
using System.Collections.Generic;
using PortOps.Managers;

namespace PortOps.Assessment
{
    /// <summary>Display-agnostic report DTO for VR panel, desktop and exporters.</summary>
    [Serializable]
    public sealed class SessionReport
    {
        public int schemaVersion = 1;
        public string sessionId, startUtc, mode, assistanceLevel, operatorId, craneProfileId, scenarioId;
        public int scenarioVersion, scoringProfileVersion, jobsCompleted, jobsRequired;
        public float durationSeconds, averageCycleSeconds, idleSeconds;
        public Evaluation evaluation;
        public List<SimulationEvent> events;
        public List<TelemetrySample> samples;

        /// <summary>Only sessions with identical rules can be compared. Never mix Explore with Assessment.</summary>
        public bool ComparableWith(SessionReport o) =>
            o != null && o.craneProfileId == craneProfileId && o.scenarioId == scenarioId && o.scenarioVersion == scenarioVersion &&
            o.mode == mode && o.assistanceLevel == assistanceLevel && o.scoringProfileVersion == scoringProfileVersion;
    }

    public static class ReportBuilder
    {
        public static SessionReport Build(SessionData d, Evaluation e) => new SessionReport
        {
            sessionId = d.sessionId, startUtc = d.startUtc, mode = d.mode, assistanceLevel = d.assistanceLevel,
            operatorId = d.operatorId, craneProfileId = d.craneProfileId, scenarioId = d.scenarioId,
            scenarioVersion = d.scenarioVersion, scoringProfileVersion = d.scoringProfileVersion,
            jobsCompleted = d.jobsCompleted, jobsRequired = d.jobsRequired, durationSeconds = d.durationSeconds,
            averageCycleSeconds = d.jobsCompleted > 0 ? d.durationSeconds / d.jobsCompleted : 0f,
            idleSeconds = d.idleSeconds, evaluation = e, events = d.events, samples = d.samples
        };

        public static string ResultLabel(SessionResult r) => r switch
        {
            SessionResult.PassedPrototypeRubric => "PASSED (prototype rubric)",
            SessionResult.NeedsPractice => "NEEDS PRACTICE",
            SessionResult.NotPassed => "NOT PASSED",
            SessionResult.Abandoned => "ABANDONED",
            _ => "—"
        };

        public static string Time(float s) => $"{(int)s / 60:00}:{(int)s % 60:00}";
    }
}
