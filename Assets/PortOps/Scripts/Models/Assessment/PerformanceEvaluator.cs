using System;
using System.Collections.Generic;
using PortOps.Data;
using PortOps.Managers;
using UnityEngine;

namespace PortOps.Assessment
{
    [Serializable]
    public sealed class Evaluation
    {
        public int safety, accuracy, loadControl, efficiency, overall;
        public SessionResult result;
        public string resultReason;
        public float peakSwayDeg, rmsSwayDeg, meanPlacementErrorM, finalPlacementErrorM;
        public int collisions, interlockAttempts, abruptMotions, estops, hints, criticalEvents, highSwayEvents;
        public List<string> coaching = new List<string>();
    }

    /// <summary>
    /// Pure function over completed SessionData + ScoringProfile. Deterministic rounding. PROTOTYPE rubric only.
    /// finalScore = 0.40*safety + 0.25*accuracy + 0.20*loadControl + 0.15*efficiency.
    /// </summary>
    public static class PerformanceEvaluator
    {
        public static Evaluation Evaluate(SessionData d, ScoringProfile p)
        {
            if (!p) p = ScriptableObject.CreateInstance<ScoringProfile>();
            var e = new Evaluation();

            float safety = 100f;
            var placements = new List<float>();
            foreach (var ev in d.events)
            {
                switch (ev.type)
                {
                    case SimEventTypes.InterlockDenied: e.interlockAttempts++; safety -= p.interlockAttemptPenalty; break;
                    case SimEventTypes.Collision: e.collisions++; safety -= p.collisionPenalty; break;
                    case SimEventTypes.EmergencyStop: e.estops++; break;
                    case SimEventTypes.HintUsed: e.hints++; break;
                    case SimEventTypes.HighSway: e.highSwayEvents++; break;
                    case SimEventTypes.Placement: if (ev.severity != EventSeverity.Minor) placements.Add(ev.value); break;
                }
                if (ev.type == SimEventTypes.InterlockDenied || ev.type == SimEventTypes.Collision) continue; // already penalised
                if (ev.severity == EventSeverity.Minor && ev.type != SimEventTypes.HighSway) safety -= p.minorSafetyPenalty;
                else if (ev.severity == EventSeverity.Major && ev.type != SimEventTypes.SessionAbandoned) safety -= p.majorSafetyPenalty;
                else if (ev.severity == EventSeverity.Critical) { safety -= p.criticalSafetyPenalty; e.criticalEvents++; }
            }
            foreach (var ev in d.events)
                if (ev.type == SimEventTypes.InterlockDenied && ev.severity == EventSeverity.Major) safety -= p.majorSafetyPenalty - p.interlockAttemptPenalty;

            // accuracy
            float acc = 0f;
            if (placements.Count > 0)
            {
                float sum = 0f; foreach (var m in placements) sum += m;
                e.meanPlacementErrorM = sum / placements.Count;
                e.finalPlacementErrorM = placements[placements.Count - 1];
                acc = 100f * (1f - Mathf.InverseLerp(p.perfectPlacementMeters, p.worstPlacementMeters, e.meanPlacementErrorM));
            }

            // load control from loaded telemetry only
            float sq = 0f; int n = 0; float prevSpeed = 0f;
            foreach (var s in d.samples)
            {
                if (Mathf.Abs(s.trolleySpeed - prevSpeed) > 1.0f) e.abruptMotions++;
                prevSpeed = s.trolleySpeed;
                if (!s.loaded) continue;
                e.peakSwayDeg = Mathf.Max(e.peakSwayDeg, s.swayDeg);
                sq += s.swayDeg * s.swayDeg; n++;
            }
            e.rmsSwayDeg = n > 0 ? Mathf.Sqrt(sq / n) : 0f;
            float load = n > 0 ? 100f * (1f - Mathf.InverseLerp(p.idealPeakSwayDegrees, p.worstPeakSwayDegrees, e.peakSwayDeg)) - e.highSwayEvents * p.highSwayEventPenalty - e.abruptMotions * 2f : 0f;

            // efficiency: never rewards unsafe speed (gated below)
            float eff = d.jobsRequired > 0 && d.durationSeconds > 0f
                ? 100f * Mathf.Clamp01(d.referenceDurationSeconds / d.durationSeconds) * ((float)d.jobsCompleted / d.jobsRequired)
                : 0f;

            e.safety = R(safety); e.accuracy = R(acc); e.loadControl = R(load); e.efficiency = R(eff);
            e.overall = R(p.safetyWeight * e.safety + p.accuracyWeight * e.accuracy + p.loadControlWeight * e.loadControl + p.efficiencyWeight * e.efficiency);

            Gate(d, p, e);
            Coach(e);
            return e;
        }

        private static void Gate(SessionData d, ScoringProfile p, Evaluation e)
        {
            if (d.abandoned) { e.result = SessionResult.Abandoned; e.resultReason = "Session exited before completion — no valid result"; return; }
            if (e.criticalEvents > 0) { e.result = SessionResult.NotPassed; e.resultReason = $"Critical safety event ({e.criticalEvents}) — fails regardless of score"; return; }
            if (p.requireAllJobs && d.jobsCompleted < d.jobsRequired) { e.result = SessionResult.NotPassed; e.resultReason = $"Required jobs incomplete ({d.jobsCompleted}/{d.jobsRequired})"; return; }
            if (e.safety < p.minSafetyScore) { e.result = SessionResult.NotPassed; e.resultReason = $"Safety {e.safety} below gate {p.minSafetyScore}"; return; }
            if (e.overall >= p.passScore) { e.result = SessionResult.PassedPrototypeRubric; e.resultReason = "All gates met (prototype rubric)"; return; }
            e.result = e.overall >= p.needsPracticeFloor ? SessionResult.NeedsPractice : SessionResult.NotPassed;
            e.resultReason = $"Overall {e.overall} below pass threshold {p.passScore}";
        }

        /// <summary>Rule-based coaching from tagged events. No generated text.</summary>
        private static void Coach(Evaluation e)
        {
            if (e.highSwayEvents > 0 || e.peakSwayDeg > 3f) e.coaching.Add("Decelerate earlier on final approach to reduce load swing.");
            if (e.interlockAttempts > 0) e.coaching.Add("Confirm spreader status before lock/unlock — read the cabin display first.");
            if (e.meanPlacementErrorM > 0.15f) e.coaching.Add("Reduce trolley speed before entering the target slot.");
            if (e.abruptMotions > 2) e.coaching.Add("Ramp joystick input gradually; avoid full-stick starts and stops.");
            if (e.estops > 0) e.coaching.Add("Review why the emergency stop was needed and the reset procedure.");
            if (e.coaching.Count == 0) e.coaching.Add("Consistent operation — try the next exercise.");
            if (e.coaching.Count > 3) e.coaching.RemoveRange(3, e.coaching.Count - 3);
        }

        private static int R(float v) => Mathf.Clamp((int)Math.Round(v, MidpointRounding.AwayFromZero), 0, 100);
    }
}
