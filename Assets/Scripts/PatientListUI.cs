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

// Εμφανίζει τη λίστα των ασθενών με την τελευταία συνεδρία και τη συνέπεια της εβδομάδας, επιτρέπει την αναζήτηση και δημιουργεί νέους κωδικούς ασθενών με αύξουσα αρίθμηση.
public class PatientListUI : MonoBehaviour
{
    public string menuScene = "MainMenu";
    public string codeKey = "patientCode";
    public string supabaseUrl = "";
    public string anonKey = "";

    [Serializable] class SessionRow { public string patient_code; public string started_at; public bool completed; }
    [Serializable] class PatientRow { public string code; }
    [Serializable] class SessionList { public SessionRow[] items; }
    [Serializable] class PatientList { public PatientRow[] items; }

    class PatientInfo
    {
        public string code;
        public DateTime? last;
        public int thisWeek;
    }

    static readonly Color EmptyDot = Hex("#62748E");
    const float X0 = 255f, CW = 1410f, ListY = 312f, ListH = 643f, CardH = 115f, CardGap = 17f;

    GameObject root;
    TextMeshProUGUI statusText, countText, toastText;
    TMP_InputField search;
    RectTransform listContent;
    readonly List<PatientInfo> patients = new List<PatientInfo>();

    string BaseUrl
    {
        get
        {
            string u = supabaseUrl.Trim().TrimEnd('/');
            if (u.EndsWith("/rest/v1")) u = u.Substring(0, u.Length - 8);
            return u.TrimEnd('/');
        }
    }

    void Start()
    {
        if (TherapistSession.LoggedIn && !string.IsNullOrEmpty(TherapistSession.SelectedPatient))
            return;

        Build();
        if (TherapistSession.LoggedIn) Show();
    }

    public void Show()
    {
        root.SetActive(true);
        StartCoroutine(LoadPatients());
    }

    public void Logout()
    {
        TherapistSession.LoggedIn = false;
        TherapistSession.SelectedPatient = null;
        SceneManager.LoadScene(menuScene);
    }

    void OpenPatient(string code)
    {
        TherapistSession.SelectedPatient = code;
        PlayerPrefs.SetString(codeKey, code);
        PlayerPrefs.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void BackToList()
    {
        TherapistSession.SelectedPatient = null;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void AddPatient()
    {
        StartCoroutine(CreateNextPatient());
    }

    IEnumerator LoadPatients()
    {
        statusText.text = "Φόρτωση…";
        ClearCards();

        string sessionsJson = null, patientsJson = null;

        using (var req = Get(BaseUrl + "/rest/v1/sessions?select=patient_code,started_at,completed&order=started_at.desc"))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) sessionsJson = req.downloadHandler.text;
            else Debug.LogWarning("PatientList sessions: " + req.error + " " + req.downloadHandler.text);
        }

        using (var req = Get(BaseUrl + "/rest/v1/patients?select=code"))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) patientsJson = req.downloadHandler.text;
            else Debug.LogWarning("PatientList patients: " + req.error + " " + req.downloadHandler.text);
        }

        if (sessionsJson == null && patientsJson == null)
        {
            statusText.text = "Δεν ήταν δυνατή η σύνδεση με τη βάση.";
            yield break;
        }

        var map = new Dictionary<string, PatientInfo>();
        DateTime weekStart = StartOfWeek(DateTime.Now);

        if (patientsJson != null)
        {
            foreach (var r in JsonUtility.FromJson<PatientList>("{\"items\":" + patientsJson + "}").items)
                if (!string.IsNullOrEmpty(r.code) && !map.ContainsKey(r.code))
                    map[r.code] = new PatientInfo { code = r.code };
        }

        if (sessionsJson != null)
        {
            foreach (var r in JsonUtility.FromJson<SessionList>("{\"items\":" + sessionsJson + "}").items)
            {
                if (string.IsNullOrEmpty(r.patient_code)) continue;
                if (!map.TryGetValue(r.patient_code, out var info)) continue;

                if (DateTime.TryParse(r.started_at, CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var utc))
                {
                    var local = utc.ToLocalTime();
                    if (info.last == null || local > info.last) info.last = local;
                    if (r.completed && local >= weekStart) info.thisWeek++;
                }
            }
        }

        patients.Clear();
        patients.AddRange(map.Values.OrderBy(p => p.code, StringComparer.OrdinalIgnoreCase));
        statusText.text = patients.Count == 0 ? "Δεν υπάρχουν ακόμα ασθενείς." : "";
        RenderList();
    }

    IEnumerator CreateNextPatient()
    {
        int max = 0;
        foreach (var p in patients)
            if (p.code.Length > 1 && char.ToUpper(p.code[0]) == 'P' && int.TryParse(p.code.Substring(1), out int n))
                max = Mathf.Max(max, n);

        string code = "P" + (max + 1).ToString("00");
        string body = "{\"code\":\"" + code + "\"}";

        using (var req = new UnityWebRequest(BaseUrl + "/rest/v1/patients", "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));
            req.downloadHandler = new DownloadHandlerBuffer();
            AddHeaders(req);
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Prefer", "return=minimal,resolution=merge-duplicates");
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("PatientList add: " + req.error + " " + req.downloadHandler.text);
                ShowToast("Δεν ήταν δυνατή η δημιουργία ασθενή.", Error);
                yield break;
            }
        }

        ShowToast("Δημιουργήθηκε ο ασθενής " + code, Cyan);
        yield return LoadPatients();
    }

    void RenderList()
    {
        ClearCards();
        string filter = search.text.Trim();
        var shown = patients.Where(p => filter.Length == 0 ||
                                        p.code.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

        listContent.sizeDelta = new Vector2(CW, Mathf.Max(ListH, shown.Count * (CardH + CardGap)));
        for (int i = 0; i < shown.Count; i++) BuildCard(shown[i], i * (CardH + CardGap));

        countText.text = patients.Count == 1 ? "1 ασθενής" : patients.Count + " ασθενείς";
        if (patients.Count > 0) statusText.text = shown.Count == 0 ? "Δεν βρέθηκε κωδικός." : "";
    }

    void ClearCards()
    {
        for (int i = listContent.childCount - 1; i >= 0; i--) Destroy(listContent.GetChild(i).gameObject);
    }

    void ShowToast(string text, Color color)
    {
        StopCoroutine(nameof(HideToast));
        toastText.text = text;
        toastText.color = color;
        StartCoroutine(nameof(HideToast));
    }

    IEnumerator HideToast()
    {
        yield return new WaitForSeconds(6f);
        toastText.text = "";
    }

    UnityWebRequest Get(string url)
    {
        var req = UnityWebRequest.Get(url);
        AddHeaders(req);
        return req;
    }

    void AddHeaders(UnityWebRequest req)
    {
        string key = anonKey.Trim();
        req.SetRequestHeader("apikey", key);
        req.SetRequestHeader("Authorization", "Bearer " + key);
    }

    static DateTime StartOfWeek(DateTime now)
    {
        int diff = ((int)now.DayOfWeek + 6) % 7;
        return now.Date.AddDays(-diff);
    }

    void Build()
    {
        root = NewCanvas("PatientListCanvas", 200);
        Background(root.transform);
        var f = Frame(root.transform);

        Label(f, X0, 67, 600, 24, "KINISISLAB", 17, Cyan, true, TextAlignmentOptions.Left, 28);
        Label(f, X0, 100, 800, 64, "Οι ασθενείς μου", 58, Title, true, TextAlignmentOptions.Left);

        var add = Rounded(f, "AddButton", Amber, 2.5f);
        TopLeft(add.rectTransform, 1308, 96, 214, 67);
        Label(add.transform, 0, 0, 214, 67, "+ Νέος ασθενής", 19, PageEdge, true, TextAlignmentOptions.Center);
        OnClick(add, AddPatient);

        TextButton(f, 1551, 96, 114, 67, "Αποσύνδεση", 17, Body, TextAlignmentOptions.Right, Logout);

        var searchEdge = Rounded(f, "SearchEdge", WithAlpha(Cyan, 0.2f), 2.4f);
        TopLeft(searchEdge.rectTransform, X0 - 1, 205, CW + 2, 79);
        var searchBox = Rounded(f, "Search", Card, 2.5f);
        TopLeft(searchBox.rectTransform, X0, 206, CW, 77);

        var lens = Img(searchBox.transform, "Lens", Body, Theme != null ? Theme.ring : null);
        TopLeft(lens.rectTransform, 24, 27, 18, 18);
        var handle = Img(searchBox.transform, "Handle", Body);
        TopLeft(handle.rectTransform, 39, 42, 8, 2.5f);
        handle.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);

        search = InputBox(searchBox.transform, 62, 0, CW - 90, 77, "Αναζήτηση κωδικού…", 20);
        search.onValueChanged.AddListener(_ => RenderList());

        var viewport = Img(f, "List", Color.clear);
        viewport.raycastTarget = true;
        TopLeft(viewport.rectTransform, X0, ListY, CW, ListH);
        viewport.gameObject.AddComponent<RectMask2D>();

        listContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        listContent.SetParent(viewport.transform, false);
        listContent.anchorMin = listContent.anchorMax = new Vector2(0f, 1f);
        listContent.pivot = new Vector2(0f, 1f);
        listContent.anchoredPosition = Vector2.zero;
        listContent.sizeDelta = new Vector2(CW, ListH);

        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport.rectTransform;
        scroll.content = listContent;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        statusText = Label(f, X0, ListY + 40, CW, 40, "", 22, Body, false, TextAlignmentOptions.Center);
        countText = Label(f, X0, ListY + ListH + 22, 600, 26, "", 17, Body, true, TextAlignmentOptions.Left);
        toastText = Label(f, X0 + 600, ListY + ListH + 22, CW - 600, 26, "", 19, Cyan, true, TextAlignmentOptions.Right);

        root.SetActive(false);
    }

    void BuildCard(PatientInfo p, float y)
    {
        var edge = Rounded(listContent, "Card_" + p.code, Cyan, 1.6f);
        TopLeft(edge.rectTransform, 0, y, CW, CardH);

        string code = p.code;
        var button = OnClick(edge, () => OpenPatient(code));
        var colors = button.colors;
        colors.normalColor = new Color(1, 1, 1, 0.22f);
        colors.highlightedColor = new Color(1, 1, 1, 0.6f);
        colors.pressedColor = new Color(1, 1, 1, 0.9f);
        colors.selectedColor = new Color(1, 1, 1, 0.22f);
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        var fill = Rounded(edge.transform, "Fill", Card, 1.65f);
        Stretch(fill.rectTransform);
        fill.rectTransform.offsetMin = new Vector2(1, 1);
        fill.rectTransform.offsetMax = new Vector2(-1, -1);

        var t = edge.transform;
        Label(t, 34, 0, 260, CardH, p.code, 36, Title, true, TextAlignmentOptions.MidlineLeft);

        string last = p.last.HasValue ? "Τελευταία συνεδρία: " + p.last.Value.ToString("d/M") : "Καμία συνεδρία ακόμα";
        Label(t, 294, 0, 600, CardH, last, 19, Body, true, TextAlignmentOptions.MidlineLeft);
        Label(t, 928, 0, 300, CardH, "Αυτή την εβδομάδα", 17, Body, true, TextAlignmentOptions.MidlineRight);

        for (int k = 0; k < 3; k++)
        {
            bool done = k < Mathf.Min(3, p.thisWeek);
            var dot = Img(t, "Week" + k, done ? Cyan : EmptyDot,
                          Theme != null ? (done ? Theme.circle : Theme.ring) : null);
            TopLeft(dot.rectTransform, 1247 + k * 24, (CardH - 14) / 2f, 14, 14);
        }

        if (Theme != null && Theme.iconNext != null)
        {
            var arrow = Img(t, "Arrow", Title, Theme.iconNext);
            TopLeft(arrow.rectTransform, 1347, (CardH - 29) / 2f, 29, 29);
        }
    }
}