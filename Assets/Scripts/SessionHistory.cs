using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;

// Φορτώνει τις προηγούμενες συνεδρίες του ασθενή από τη βάση δεδομένων ή, αν δεν υπάρχει σύνδεση, από τα τοπικά αρχεία, και από αυτές υπολογίζει την καλύτερη επίδοση ανά κατεύθυνση και τους προηγούμενους αστερισμούς.
public static class SessionHistory
{
    static List<SessionData> cloud;

    [Serializable] class SessionRow { public string session_id; public string stance_leg; public bool completed; public string started_at; }
    [Serializable] class RecordRow { public string session_id; public int direction; public float reach_value; public bool success; }
    [Serializable] class SessionRows { public SessionRow[] items; }
    [Serializable] class RecordRows { public RecordRow[] items; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => Refresh();
        Refresh();
    }

    static void Refresh()
    {
        var uploader = UnityEngine.Object.FindFirstObjectByType<CloudUploader>();
        if (uploader == null || string.IsNullOrEmpty(uploader.supabaseUrl) || string.IsNullOrEmpty(uploader.anonKey)) return;
        cloud = null;
        uploader.StartCoroutine(Fetch(uploader.supabaseUrl, uploader.anonKey));
    }

    static IEnumerator Fetch(string url, string key)
    {
        string baseUrl = url.Trim().TrimEnd('/');
        if (baseUrl.EndsWith("/rest/v1")) baseUrl = baseUrl.Substring(0, baseUrl.Length - 8);
        string patient = PlayerPrefs.GetString("patientCode", "TEST");

        string sessionsUrl = baseUrl + "/rest/v1/sessions?select=session_id,stance_leg,completed,started_at"
                           + "&completed=eq.true&patient_code=eq." + UnityWebRequest.EscapeURL(patient)
                           + "&order=started_at.desc&limit=40";

        SessionRow[] sessions;
        using (var req = Get(sessionsUrl, key))
        {
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) yield break;
            sessions = JsonUtility.FromJson<SessionRows>("{\"items\":" + req.downloadHandler.text + "}").items;
        }

        var list = new List<SessionData>();
        if (sessions == null || sessions.Length == 0) { cloud = list; yield break; }

        var ids = new List<string>();
        var byId = new Dictionary<string, SessionData>();
        foreach (var s in sessions)
        {
            var d = new SessionData
            {
                sessionId = s.session_id,
                patientId = patient,
                stanceLeg = s.stance_leg,
                completed = s.completed,
                startedAt = s.started_at,
                records = new List<ReachRecord>()
            };
            list.Add(d);
            byId[s.session_id] = d;
            ids.Add(s.session_id);
        }

        string recordsUrl = baseUrl + "/rest/v1/reach_records?select=session_id,direction,reach_value,success"
                          + "&session_id=in.(" + string.Join(",", ids) + ")";

        using (var req = Get(recordsUrl, key))
        {
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) yield break;
            var rows = JsonUtility.FromJson<RecordRows>("{\"items\":" + req.downloadHandler.text + "}").items;
            foreach (var row in rows)
            {
                if (!byId.TryGetValue(row.session_id, out var d)) continue;
                d.records.Add(new ReachRecord
                {
                    direction = row.direction,
                    reachValue = row.reach_value,
                    success = row.success,
                    holdSeconds = Mathf.Asin(Mathf.Clamp01(row.reach_value / 100f)) * Mathf.Rad2Deg
                });
            }
        }

        cloud = list;
        Debug.Log("History from database: " + list.Count + " sessions for " + patient);
    }

    static UnityWebRequest Get(string url, string key)
    {
        var req = UnityWebRequest.Get(url);
        req.SetRequestHeader("apikey", key.Trim());
        req.SetRequestHeader("Authorization", "Bearer " + key.Trim());
        return req;
    }

    static bool Matches(SessionData s, string patient, string leg, HashSet<int> wanted)
    {
        if (s == null || !s.completed) return false;
        if (s.patientId != patient || s.stanceLeg != leg) return false;

        var done = new HashSet<int>();
        foreach (ReachRecord r in s.records)
            if (r.success) done.Add(r.direction);
        return done.SetEquals(wanted);
    }

    static List<SessionData> PastSessions(int[] directions)
    {
        var list = new List<SessionData>();
        string patient = PlayerPrefs.GetString("patientCode", "TEST");
        string leg = PlayerPrefs.GetString("stanceLeg", "L");
        var wanted = new HashSet<int>(directions);

        if (cloud != null)
        {
            foreach (var s in cloud)
                if (Matches(s, patient, leg, wanted)) list.Add(s);
            return list;
        }

        string folder = Path.Combine(Application.persistentDataPath, "sessions");
        if (!Directory.Exists(folder)) return list;

        string[] files = Directory.GetFiles(folder, "session_*.json");
        Array.Sort(files);
        Array.Reverse(files);

        for (int f = 1; f < files.Length; f++)
        {
            SessionData s;
            try { s = JsonUtility.FromJson<SessionData>(File.ReadAllText(files[f])); }
            catch { continue; }
            if (Matches(s, patient, leg, wanted)) list.Add(s);
        }
        return list;
    }

    public static float[] BestDegrees(int[] directions)
    {
        float[] best = new float[8];
        foreach (SessionData s in PastSessions(directions))
            foreach (ReachRecord r in s.records)
                if (r.success && r.direction >= 0 && r.direction < 8)
                    best[r.direction] = Mathf.Max(best[r.direction], r.holdSeconds);
        return best;
    }

    public static List<float[]> LoadPast(int max, int[] directions)
    {
        var result = new List<float[]>();
        foreach (SessionData s in PastSessions(directions))
        {
            if (result.Count >= max) break;
            float[] shape = new float[8];
            foreach (ReachRecord r in s.records)
            {
                if (!r.success || r.direction < 0 || r.direction >= 8) continue;
                float f01 = Mathf.Clamp01(r.holdSeconds / ExerciseSettings.TargetFor(r.direction));
                shape[r.direction] = Mathf.Max(shape[r.direction], f01);
            }
            result.Add(shape);
        }
        return result;
    }
}