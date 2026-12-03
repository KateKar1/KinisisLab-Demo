using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static KinisisUI;

// Εμφανίζει το dashboard ενός ασθενή: σκορ ανά κατεύθυνση σε διάγραμμα ραντάρ, σύνθετο σκορ για κάθε πόδι, ασυμμετρία στην πρόσθια κατεύθυνση, συνέπεια της εβδομάδας και πρόοδο στον χρόνο, ξεχωριστά για την πλήρη και τη σύντομη άσκηση.
public class PatientDashboardUI : MonoBehaviour
{
    public string unknownLegAs = "L";
    public float asymmetryLimit = 4f;

    [Serializable] class SessRow { public string session_id; public string stance_leg; public string exercise; public string level; public string started_at; public bool completed; }
    [Serializable] class RecRow { public string session_id; public int direction; public float reach_value; public bool success; }
    [Serializable] class SessList { public SessRow[] items; }
    [Serializable] class RecList { public RecRow[] items; }

    class Session
    {
        public string id;
        public string leg;
        public bool shortExercise;
        public string level;
        public DateTime date;
        public bool completed;
        public float?[] dirs = new float?[8];
        public float? composite;
    }

    static readonly string[] axisNames = { "A", "AM", "M", "PM", "P", "PL", "L", "AL" };
    static readonly int[] fullDirs = { 0, 1, 2, 3, 4, 5, 6, 7 };
    static readonly int[] shortDirs = { 0, 3, 5 };
    static readonly Color Grid = WithAlpha(Hex("#94A3B8"), 0.15f);

    PatientListUI list;
    string code;
    Transform frame;
    RectTransform body;
    List<Session> all = new List<Session>();
    bool showShort;
    Image[] tabBoxes = new Image[2];
    TextMeshProUGUI[] tabTexts = new TextMeshProUGUI[2];

    int[] Dirs => showShort ? shortDirs : fullDirs;

    void Start()
    {
        if (!TherapistSession.LoggedIn || string.IsNullOrEmpty(TherapistSession.SelectedPatient)) return;

        list = GetComponent<PatientListUI>();
        code = TherapistSession.SelectedPatient;
        StartCoroutine(Load());
    }

    string BaseUrl
    {
        get
        {
            string u = list != null ? list.supabaseUrl.Trim().TrimEnd('/') : "";
            if (u.EndsWith("/rest/v1")) u = u.Substring(0, u.Length - 8);
            return u.TrimEnd('/');
        }
    }

    IEnumerator Load()
    {
        var canvas = NewCanvas("PatientDashboardCanvas", 200);
        Background(canvas.transform);
        frame = Frame(canvas.transform);
        BuildHeader();

        var loading = Label(frame, 0, 500, 1920, 40, "Φόρτωση…", 24, Body, false, TextAlignmentOptions.Center);

        string c = UnityWebRequest.EscapeURL(code);
        string sessJson = null, recJson = null;

        using (var req = Get(BaseUrl + "/rest/v1/sessions?select=session_id,stance_leg,exercise,level,started_at,completed&patient_code=eq." + c + "&order=started_at.asc"))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) sessJson = req.downloadHandler.text;
            else Debug.LogWarning("Dashboard sessions: " + req.error + " " + req.downloadHandler.text);
        }

        using (var req = Get(BaseUrl + "/rest/v1/reach_records?select=session_id,direction,reach_value,success,sessions!inner(patient_code)&sessions.patient_code=eq." + c))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) recJson = req.downloadHandler.text;
            else Debug.LogWarning("Dashboard records: " + req.error + " " + req.downloadHandler.text);
        }

        Destroy(loading.gameObject);

        if (sessJson == null)
        {
            Label(frame, 0, 500, 1920, 40, "Δεν ήταν δυνατή η σύνδεση με τη βάση.", 24, Body, false, TextAlignmentOptions.Center);
            yield break;
        }

        all = BuildSessions(sessJson, recJson);

        var latest = all.LastOrDefault(s => s.composite.HasValue);
        ShowExercise(latest != null && latest.shortExercise);
    }

    List<Session> BuildSessions(string sessJson, string recJson)
    {
        var result = new List<Session>();
        var byId = new Dictionary<string, Session>();

        foreach (var r in JsonUtility.FromJson<SessList>("{\"items\":" + sessJson + "}").items)
        {
            DateTime.TryParse(r.started_at, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var utc);
            string leg = string.IsNullOrEmpty(r.stance_leg) ? unknownLegAs : r.stance_leg.Trim().ToUpper();
            var s = new Session
            {
                id = r.session_id,
                leg = leg.StartsWith("R") ? "R" : "L",
                shortExercise = r.exercise == "short",
                level = r.level,
                date = utc.ToLocalTime(),
                completed = r.completed
            };
            result.Add(s);
            byId[s.id] = s;
        }

        if (recJson != null)
        {
            var sums = new Dictionary<string, float[]>();
            var counts = new Dictionary<string, int[]>();

            foreach (var r in JsonUtility.FromJson<RecList>("{\"items\":" + recJson + "}").items)
            {
                if (!r.success || r.direction < 0 || r.direction > 7 || !byId.ContainsKey(r.session_id)) continue;
                if (!sums.ContainsKey(r.session_id))
                {
                    sums[r.session_id] = new float[8];
                    counts[r.session_id] = new int[8];
                }
                sums[r.session_id][r.direction] += r.reach_value;
                counts[r.session_id][r.direction]++;
            }

            foreach (var id in sums.Keys)
            {
                var s = byId[id];
                var values = new List<float>();
                for (int d = 0; d < 8; d++)
                {
                    if (counts[id][d] == 0) continue;
                    s.dirs[d] = sums[id][d] / counts[id][d];
                    values.Add(s.dirs[d].Value);
                }
                if (values.Count > 0) s.composite = values.Average();
            }
        }

        return result;
    }

    void BuildHeader()
    {
        TextButton(frame, 120, 36, 400, 30, "← Οι ασθενείς μου", 20, Body, TextAlignmentOptions.Left, BackToList);
        Label(frame, 120, 82, 600, 24, "ΑΣΘΕΝΗΣ", 17, Cyan, true, TextAlignmentOptions.Left, 28);
        Label(frame, 120, 104, 800, 72, code, 60, Title, true);

        Label(frame, 1340, 82, 460, 24, "ΑΣΚΗΣΗ", 17, Body, true, TextAlignmentOptions.Left, 8);
        var bar = Rounded(frame, "ExerciseSwitch", Field, 2.5f);
        TopLeft(bar.rectTransform, 1340, 112, 460, 60);

        string[] names = { "Πλήρης (8)", "Σύντομη (3)" };
        for (int i = 0; i < 2; i++)
        {
            tabBoxes[i] = Rounded(bar.transform, names[i], Color.clear, 3f);
            TopLeft(tabBoxes[i].rectTransform, 6 + i * 227, 6, 221, 48);
            tabTexts[i] = Label(tabBoxes[i].transform, 0, 0, 221, 48, names[i], 20, Body, true, TextAlignmentOptions.Center);
            bool shortTab = i == 1;
            OnClick(tabBoxes[i], () => ShowExercise(shortTab));
        }
    }

    void ShowExercise(bool shortExercise)
    {
        showShort = shortExercise;

        for (int i = 0; i < 2; i++)
        {
            bool on = (i == 1) == showShort;
            tabBoxes[i].color = on ? Cyan : Color.clear;
            tabTexts[i].color = on ? PageEdge : Body;
        }

        if (body != null) Destroy(body.gameObject);
        body = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
        body.SetParent(frame, false);
        Stretch(body);

        var mine = all.Where(s => s.shortExercise == showShort).ToList();
        var withData = mine.Where(s => s.composite.HasValue).ToList();
        var lastL = withData.LastOrDefault(s => s.leg == "L");
        var lastR = withData.LastOrDefault(s => s.leg == "R");

        BuildRadar(lastL, lastR);
        BuildScoreCard(1050, "Σύνθετο σκορ · Αριστερό", lastL, Cyan);
        BuildScoreCard(1435, "Σύνθετο σκορ · Δεξί", lastR, Amber);
        BuildAsymmetry(lastL, lastR);
        BuildConsistency(all);
        BuildProgress(withData);
    }

    Transform CardAt(float x, float y, float w, float h, string title)
    {
        var edge = Rounded(body, "CardEdge", WithAlpha(Cyan, 0.2f), 1.9f);
        TopLeft(edge.rectTransform, x - 1, y - 1, w + 2, h + 2);
        var card = Rounded(body, "Card", Card, 2f);
        TopLeft(card.rectTransform, x, y, w, h);
        if (!string.IsNullOrEmpty(title))
            Label(card.transform, 28, 22, w - 56, 26, title, 18, Body, true);
        return card.transform;
    }

    void BuildRadar(Session left, Session right)
    {
        var card = CardAt(120, 210, 900, 550, "Ανά κατεύθυνση");

        var radar = new GameObject("Radar", typeof(RectTransform)).GetComponent<RectTransform>();
        radar.SetParent(card, false);
        TopLeft(radar, 220, 50, 460, 440);
        const float R = 180f;
        int[] dirs = Dirs;
        int n = dirs.Length;

        foreach (float f in new[] { 0.25f, 0.5f, 0.75f, 1f })
            for (int j = 0; j < n; j++)
                Line(radar, Axis(dirs[j], R * f), Axis(dirs[(j + 1) % n], R * f), 1.5f, Grid);

        foreach (int d in dirs)
        {
            Line(radar, Vector2.zero, Axis(d, R), 1.5f, Grid);
            var lbl = Label(radar, 0, 0, 60, 26, axisNames[d], 18, Title, true, TextAlignmentOptions.Center);
            var p = Axis(d, R + 30);
            Center(lbl.rectTransform, p.x, p.y, 60, 26);
        }

        if (left != null) Shape(radar, left, R, Cyan);
        if (right != null) Shape(radar, right, R, Amber);

        if (left == null && right == null)
            Label(card, 0, 260, 900, 30, "Δεν υπάρχουν ακόμα μετρήσεις σε αυτή την άσκηση.", 20, Body, false, TextAlignmentOptions.Center);

        LegendDot(card, 40, 500, Cyan, "Αριστερό");
        LegendDot(card, 200, 500, Amber, "Δεξί");
    }

    void Shape(RectTransform radar, Session s, float R, Color color)
    {
        int[] dirs = Dirs;
        int n = dirs.Length;
        var pts = new Vector2[n];
        for (int j = 0; j < n; j++)
            pts[j] = Axis(dirs[j], R * Mathf.Clamp01((s.dirs[dirs[j]] ?? 0f) / 100f));

        var go = new GameObject("Shape", typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(radar, false);
        Center(rt, 0, 0, 10, 10);
        var poly = go.AddComponent<PolygonGraphic>();
        poly.color = WithAlpha(color, 0.18f);
        poly.raycastTarget = false;
        poly.SetPoints(pts);

        for (int j = 0; j < n; j++)
        {
            Line(radar, pts[j], pts[(j + 1) % n], 3f, color);
            var dot = Circle(radar, "Dot", color);
            Center(dot.rectTransform, pts[j].x, pts[j].y, 10, 10);
        }
    }

    static string LevelName(string level)
    {
        switch (level)
        {
            case "easy": return "Εύκολο";
            case "hard": return "Δύσκολο";
            case "medium": return "Μέτριο";
            default: return "";
        }
    }

    void BuildScoreCard(float x, string title, Session s, Color color)
    {
        var card = CardAt(x, 210, 365, 160, title);
        string value = s != null ? Mathf.RoundToInt(s.composite.Value) + "%" : "—";
        Label(card, 28, 58, 320, 70, value, 60, color, true);

        string sub = "Καμία συνεδρία";
        if (s != null)
        {
            string lvl = LevelName(s.level);
            sub = "Συνεδρία " + s.date.ToString("d/M") + (lvl != "" ? " · " + lvl : "");
        }
        Label(card, 28, 124, 320, 24, sub, 16, Faint);
    }

    void BuildAsymmetry(Session left, Session right)
    {
        var card = CardAt(1050, 390, 750, 180, "Ασυμμετρία πρόσθιας κατεύθυνσης");

        float? l = left?.dirs[0], r = right?.dirs[0];
        if (l.HasValue && r.HasValue)
        {
            float diff = Mathf.Abs(l.Value - r.Value);
            Label(card, 28, 58, 420, 70, Mathf.RoundToInt(diff) + " μονάδες", 52, Title, true);

            bool over = diff > asymmetryLimit;
            Color c = over ? Amber : Green;
            var badge = Rounded(card, "Badge", WithAlpha(c, 0.14f), 3f);
            TopLeft(badge.rectTransform, 440, 72, 270, 44);
            Label(badge.transform, 0, 0, 270, 44, over ? "Πάνω από το όριο" : "Εντός ορίου", 18, c, true, TextAlignmentOptions.Center);
        }
        else
        {
            Label(card, 28, 58, 700, 70, "—", 52, Title, true);
            Label(card, 120, 76, 600, 40, "Χρειάζονται μετρήσεις και στα δύο πόδια.", 18, Body);
        }

        Label(card, 28, 136, 700, 26, "Διαφορά αριστερού–δεξιού στο σκορ της πρόσθιας κατεύθυνσης (όριο " + asymmetryLimit + ").", 16, Faint);
    }

    void BuildConsistency(List<Session> sessions)
    {
        var card = CardAt(1050, 590, 750, 170, "Συνέπεια (και οι δύο ασκήσεις)");

        int diff = ((int)DateTime.Now.DayOfWeek + 6) % 7;
        DateTime weekStart = DateTime.Now.Date.AddDays(-diff);
        int week = sessions.Count(s => s.completed && s.date >= weekStart);

        Label(card, 28, 64, 300, 36, "Αυτή την εβδομάδα", 22, Title, true);
        for (int k = 0; k < 3; k++)
        {
            bool done = k < Mathf.Min(3, week);
            var dot = Img(card, "Week" + k, done ? Cyan : Faint,
                          Theme != null ? (done ? Theme.circle : Theme.ring) : null);
            TopLeft(dot.rectTransform, 320 + k * 30, 73, 18, 18);
        }

        string last = sessions.Count > 0 ? "Τελευταία συνεδρία: " + sessions.Last().date.ToString("d/M") : "Καμία συνεδρία ακόμα";
        Label(card, 28, 112, 700, 30, last, 19, Body);
    }

    void BuildProgress(List<Session> data)
    {
        var card = CardAt(120, 790, 1680, 250, "Πρόοδος στον χρόνο");
        LegendDot(card, 1380, 26, Cyan, "Αριστερό");
        LegendDot(card, 1530, 26, Amber, "Δεξί");

        var chart = new GameObject("Chart", typeof(RectTransform)).GetComponent<RectTransform>();
        chart.SetParent(card, false);
        TopLeft(chart, 110, 64, 1500, 140);
        const float W = 1500f, H = 140f;

        foreach (int v in new[] { 0, 50, 100 })
        {
            float y = -H / 2 + H * v / 100f;
            Line(chart, new Vector2(-W / 2, y), new Vector2(W / 2, y), 1.5f, Grid);
            var lbl = Label(chart, 0, 0, 70, 24, v + "%", 15, Faint, false, TextAlignmentOptions.Right);
            Center(lbl.rectTransform, -W / 2 - 50, y, 70, 24);
        }

        if (data.Count == 0)
        {
            Label(card, 0, 120, 1680, 30, "Δεν υπάρχουν ακόμα μετρήσεις σε αυτή την άσκηση.", 20, Body, false, TextAlignmentOptions.Center);
            return;
        }

        float step = W / data.Count;
        Vector2 Point(int i) => new Vector2(-W / 2 + step * (i + 0.5f), -H / 2 + H * Mathf.Clamp01(data[i].composite.Value / 100f));

        for (int i = 0; i < data.Count; i++)
        {
            var date = Label(chart, 0, 0, 90, 22, data[i].date.ToString("d/M"), 15, Faint, false, TextAlignmentOptions.Center);
            Center(date.rectTransform, Point(i).x, -H / 2 - 20, 90, 22);
        }

        foreach (var leg in new[] { "L", "R" })
        {
            Color c = leg == "L" ? Cyan : Amber;
            Vector2? prev = null;
            for (int i = 0; i < data.Count; i++)
            {
                if (data[i].leg != leg) continue;
                var p = Point(i);
                if (prev.HasValue) Line(chart, prev.Value, p, 3f, c);
                var dot = Circle(chart, "Dot", c);
                Center(dot.rectTransform, p.x, p.y, 12, 12);
                prev = p;
            }
        }
    }

    void LegendDot(Transform parent, float x, float y, Color c, string text)
    {
        var dot = Circle(parent, "LegendDot", c);
        TopLeft(dot.rectTransform, x, y + 6, 14, 14);
        Label(parent, x + 22, y, 150, 26, text, 17, Body, true);
    }

    static Vector2 Axis(int i, float r)
    {
        float a = Mathf.Deg2Rad * (90f - 45f * (i % 8));
        return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
    }

    Image Line(RectTransform parent, Vector2 a, Vector2 b, float width, Color color)
    {
        var img = Img(parent, "Line", color);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        Vector2 d = b - a;
        rt.sizeDelta = new Vector2(d.magnitude, width);
        rt.anchoredPosition = a;
        rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        return img;
    }

    UnityWebRequest Get(string url)
    {
        var req = UnityWebRequest.Get(url);
        string key = list != null ? list.anonKey.Trim() : "";
        req.SetRequestHeader("apikey", key);
        req.SetRequestHeader("Authorization", "Bearer " + key);
        return req;
    }

    public void BackToList()
    {
        TherapistSession.SelectedPatient = null;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}