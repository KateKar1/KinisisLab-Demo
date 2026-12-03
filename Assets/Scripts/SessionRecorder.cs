using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;

[Serializable]
public class ReachRecord
{
    public int direction;
    public float reachValue;
    public float holdSeconds;
    public bool success;
    public string time;
}

[Serializable]
public class SessionData
{
    public string sessionId;
    public string patientId;
    public string stanceLeg;
    public string exercise;
    public string level;
    public string startedAt;
    public string finishedAt;
    public bool completed;
    public List<ReachRecord> records = new List<ReachRecord>();
}

// Καταγράφει τη συνεδρία (ασθενής, πόδι στήριξης, είδος άσκησης, επίπεδο) και κάθε έγκυρη κίνηση, την αποθηκεύει τοπικά σε αρχεία JSON και CSV, και στο τέλος τη στέλνει στη βάση 
public class SessionRecorder : MonoBehaviour
{
    public string patientId = "TEST";
    public CloudUploader uploader;

    static readonly string[] levelKeys = { "easy", "medium", "hard" };

    private SessionData session;
    private string folder;
    private string filePath;
    private string csvPath;

    public int AttemptCount => session != null ? session.records.Count : 0;
    public int FailCount => session != null ? session.records.FindAll(r => !r.success).Count : 0;

    void Awake()
    {
        folder = Path.Combine(Application.persistentDataPath, "sessions");
        Directory.CreateDirectory(folder);
        patientId = PlayerPrefs.GetString("patientCode", patientId);
        StartSession();
        Debug.Log("Sessions folder: " + folder);
    }

    void StartSession()
    {
        session = new SessionData
        {
            sessionId = DateTime.Now.ToString("yyyyMMdd_HHmmss"),
            patientId = patientId,
            startedAt = DateTime.Now.ToString("o")
        };
        ReadChoices();
        filePath = Path.Combine(folder, $"session_{session.sessionId}.json");
        csvPath = Path.Combine(folder, $"session_{session.sessionId}.csv");
        Save();
    }

    void ReadChoices()
    {
        session.stanceLeg = PlayerPrefs.GetString("stanceLeg", "L");
        session.exercise = ExerciseSettings.ThreeOnly ? "short" : "full";
        session.level = levelKeys[ExerciseSettings.Level];
    }

    public void SetStanceLeg(string leg)
    {
        ReadChoices();
        session.stanceLeg = leg;
        Save();
    }

    public void Record(int direction, float score, float degrees, bool success)
    {
        if (session.records.Count == 0) ReadChoices();

        session.records.Add(new ReachRecord
        {
            direction = direction,
            reachValue = score,
            holdSeconds = degrees,
            success = success,
            time = DateTime.Now.ToString("o")
        });
        Save();
    }

    public void CompleteSession()
    {
        session.completed = true;
        session.finishedAt = DateTime.Now.ToString("o");
        Save();
        if (uploader != null) uploader.Upload(session);
    }

    void Save()
    {
        File.WriteAllText(filePath, JsonUtility.ToJson(session, true));
        WriteCsv();
        Debug.Log($"Session saved ({session.records.Count} records) → {folder}");
    }

    void WriteCsv()
    {
        var culture = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("patient;stance;exercise;level;session;direction;score;degrees;valid;time");

        foreach (var r in session.records)
        {
            sb.AppendLine(string.Join(";", new string[]
            {
                session.patientId,
                session.stanceLeg,
                session.exercise,
                session.level,
                session.sessionId,
                r.direction.ToString(),
                r.reachValue.ToString("F1", culture),
                r.holdSeconds.ToString("F1", culture),
                r.success ? "1" : "0",
                r.time
            }));
        }

        File.WriteAllText(csvPath, sb.ToString(), Encoding.UTF8);
    }

    [ContextMenu("Delete All Sessions")]
    public void DeleteAllSessions()
    {
        if (!Directory.Exists(folder)) return;
        foreach (var f in Directory.GetFiles(folder))
            File.Delete(f);
        Debug.Log("All session files deleted.");
    }

    [ContextMenu("Open Sessions Folder")]
    public void OpenFolder()
    {
        Application.OpenURL("file:///" + folder.Replace("\\", "/"));
    }
}