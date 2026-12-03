using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

// Στέλνει την ολοκληρωμένη συνεδρία στη βάση δεδομένων (Supabase) μέσω του REST API: πρώτα τη συνεδρία και στη συνέχεια όλες τις προσπάθειές της σε ένα αίτημα.
public class CloudUploader : MonoBehaviour
{
    public string supabaseUrl = "";
    public string anonKey = "";

    [Serializable]
    class SessionRow
    {
        public string session_id;
        public string patient_code;
        public string stance_leg;
        public string exercise;
        public string level;
        public string started_at;
        public string finished_at;
        public bool completed;
    }

    [Serializable] class RecordRow { public string session_id; public int direction; public float reach_value; public float hold_seconds; public bool success; public string recorded_at; }
    [Serializable] class RecordList { public List<RecordRow> items; }

    public void Upload(SessionData s)
    {
        if (string.IsNullOrEmpty(supabaseUrl) || string.IsNullOrEmpty(anonKey))
        {
            Debug.LogWarning("Cloud not configured, skipping upload.");
            return;
        }
        StartCoroutine(UploadSession(s));
    }

    IEnumerator UploadSession(SessionData s)
    {
        yield return Post("sessions",
            JsonUtility.ToJson(new SessionRow
            {
                session_id = s.sessionId,
                patient_code = s.patientId,
                stance_leg = s.stanceLeg,
                exercise = s.exercise,
                level = s.level,
                started_at = s.startedAt,
                finished_at = s.finishedAt,
                completed = s.completed
            }),
            "resolution=merge-duplicates,return=minimal");

        if (s.records.Count == 0) yield break;

        var rows = new List<RecordRow>();
        foreach (var r in s.records)
            rows.Add(new RecordRow
            {
                session_id = s.sessionId,
                direction = r.direction,
                reach_value = r.reachValue,
                hold_seconds = r.holdSeconds,
                success = r.success,
                recorded_at = r.time
            });

        string json = JsonUtility.ToJson(new RecordList { items = rows });
        json = json.Substring(json.IndexOf('['), json.LastIndexOf(']') - json.IndexOf('[') + 1);
        yield return Post("reach_records", json, "return=minimal");
    }

    IEnumerator Post(string table, string body, string prefer)
    {
        var req = new UnityWebRequest($"{supabaseUrl}/rest/v1/{table}", "POST");
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("apikey", anonKey);
        req.SetRequestHeader("Authorization", "Bearer " + anonKey);
        req.SetRequestHeader("Prefer", prefer);

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
            Debug.Log($"Uploaded to {table}");
        else
            Debug.LogWarning($"Upload to {table} failed: {req.responseCode} {req.downloadHandler.text}");
    }
}