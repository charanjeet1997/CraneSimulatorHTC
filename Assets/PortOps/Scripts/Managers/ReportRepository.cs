using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using PortOps.Assessment;
using ServiceLocatorFramework;
using UnityEngine;

namespace PortOps.Managers
{
    /// <summary>Local JSON persistence (persistentDataPath/Reports). CSV export for desktop. Does not own scoring.</summary>
    public sealed class ReportRepository : MonoBehaviour
    {
        private string Dir => Path.Combine(Application.persistentDataPath, "Reports");

        private void Awake() => ServiceLocator.Current.Register(this);

        private void OnDestroy()
        {
            if (ServiceLocator.Current != null && ServiceLocator.Current.Has<ReportRepository>())
                ServiceLocator.Current.Unregister<ReportRepository>();
        }

        public void Save(SessionReport r)
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Path.Combine(Dir, r.sessionId + ".json"), JsonUtility.ToJson(r, true));
        }

        public List<SessionReport> LoadAll()
        {
            var list = new List<SessionReport>();
            if (!Directory.Exists(Dir)) return list;
            foreach (var f in Directory.GetFiles(Dir, "*.json"))
            {
                try { var r = JsonUtility.FromJson<SessionReport>(File.ReadAllText(f)); if (r != null) list.Add(r); }
                catch (System.Exception ex) { Debug.LogWarning($"[PortOps] Skipped report {f}: {ex.Message}"); }
            }
            list.Sort((a, b) => string.CompareOrdinal(b.startUtc, a.startUtc));
            return list;
        }

        public List<SessionReport> Comparable(SessionReport r)
        {
            var all = LoadAll();
            all.RemoveAll(o => o.sessionId == r.sessionId || !r.ComparableWith(o));
            return all;
        }

        public bool Delete(string sessionId)
        {
            var p = Path.Combine(Dir, sessionId + ".json");
            if (!File.Exists(p)) return false;
            File.Delete(p);
            return true;
        }

        public string ExportCsv(IEnumerable<SessionReport> reports, string path)
        {
            var c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("sessionId,startUtc,mode,assistance,crane,scenario,scenarioVersion,rubric,operator,jobs,durationS,overall,safety,accuracy,loadControl,efficiency,result,peakSwayDeg,meanPlacementM,collisions,interlockAttempts\n");
            foreach (var r in reports)
            {
                var e = r.evaluation;
                sb.AppendLine(string.Join(",", r.sessionId, r.startUtc, r.mode, r.assistanceLevel, r.craneProfileId, r.scenarioId, r.scenarioVersion, r.scoringProfileVersion,
                    r.operatorId, $"{r.jobsCompleted}/{r.jobsRequired}", r.durationSeconds.ToString("F1", c), e.overall, e.safety, e.accuracy, e.loadControl, e.efficiency,
                    e.result, e.peakSwayDeg.ToString("F2", c), e.meanPlacementErrorM.ToString("F3", c), e.collisions, e.interlockAttempts));
            }
            File.WriteAllText(path, sb.ToString());
            return path;
        }
    }
}
