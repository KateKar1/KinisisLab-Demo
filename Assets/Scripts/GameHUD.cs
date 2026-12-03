using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using static KinisisUI;

// Οθόνη της άσκησης: ο ασθενής βλέπει προς ποια κατεύθυνση πρέπει να κινηθεί και πόσες κινήσεις απομένουν. Από εδώ μπορεί επίσης να κάνει παύση, ενώ αν χαθεί η σύνδεση με τον αισθητήρα η άσκηση σταματά μέχρι να επανέλθει. 
public class GameHUD : MonoBehaviour
{
    public ReachDetector reachDetector;
    public Sprite[] posesLeft = new Sprite[8];
    public Sprite[] posesRight = new Sprite[8];
    public string menuScene = "MainMenu";
    public int canvasOrder = -10;

    static readonly string[] cuesLeft =
    {
        "Μπροστά", "Διαγώνια μπροστά δεξιά", "Στο πλάι δεξιά", "Διαγώνια πίσω δεξιά",
        "Πίσω", "Διαγώνια πίσω αριστερά", "Στο πλάι αριστερά", "Διαγώνια μπροστά αριστερά"
    };

    static readonly string[] cuesRight =
    {
        "Μπροστά", "Διαγώνια μπροστά αριστερά", "Στο πλάι αριστερά", "Διαγώνια πίσω αριστερά",
        "Πίσω", "Διαγώνια πίσω δεξιά", "Στο πλάι δεξιά", "Διαγώνια μπροστά δεξιά"
    };

    CanvasGroup group;
    Image pose;
    TextMeshProUGUI cue, hint;
    GameObject pauseLayer;
    Image[] dots = new Image[8];
    int shownKey = -1;
    float fade = 1f;
    bool paused;

    GameObject lostLayer, lostResume;
    TextMeshProUGUI lostTitle, lostText;

    void Start()
    {
        Build();
    }

    void Update()
    {
        PlatformController platform = PlatformController.Active;

        if (platform == null)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            return;
        }

        int[] dirs = ExerciseSettings.Directions;
        int total = dirs.Length;
        int current = platform.current;
        bool playing = current < PlatformController.Done;

        group.alpha = Mathf.MoveTowards(group.alpha, playing ? 1f : 0f, Time.unscaledDeltaTime * 1.5f);
        group.blocksRaycasts = playing;
        if (!playing) return;

        CheckSensor();

        if (Input.GetKeyDown(KeyCode.Escape) && !lostLayer.activeSelf) SetPaused(!paused);

        int step = Mathf.Max(0, System.Array.IndexOf(dirs, current));
        bool left = PlayerPrefs.GetString("stanceLeg", "L") != "R";

        int key = current * 100 + total * 2 + (left ? 1 : 0);
        if (key != shownKey)
        {
            shownKey = key;
            Refresh(step, current, total, left);
            fade = 0f;
        }

        if (fade < 1f)
        {
            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime * 3f);
            cue.alpha = fade;
            pose.color = new Color(1f, 1f, 1f, fade);
        }
    }

    void Refresh(int step, int direction, int total, bool left)
    {
        string[] cues = left ? cuesLeft : cuesRight;
        Sprite[] poses = left ? posesLeft : posesRight;

        cue.text = cues[direction];
        Sprite s = (poses != null && direction < poses.Length) ? poses[direction] : null;
        pose.sprite = s;
        pose.enabled = s != null;

        hint.gameObject.SetActive(step == 0);

        float startX = -(total - 1) * 15f;
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].gameObject.SetActive(i < total);
            Center(dots[i].rectTransform, startX + i * 30, 0, 14, 14);
            if (i < step) dots[i].color = Cyan;
            else if (i == step) dots[i].color = Amber;
            else dots[i].color = WithAlpha(Faint, 0.6f);
        }
    }

    bool SensorMissing()
    {
        if (reachDetector == null || reachDetector.useKeyboard) return false;
        if (reachDetector.microbit == null || !reachDetector.IsCalibrated) return false;
        return !reachDetector.microbit.Connected;
    }

    void CheckSensor()
    {
        if (SensorMissing())
        {
            if (!lostLayer.activeSelf)
            {
                lostLayer.SetActive(true);
                reachDetector.enabled = false;
            }
            lostTitle.text = "Ο αισθητήρας αποσυνδέθηκε";
            lostText.text = "Έλεγξε το καλώδιο USB. Η άσκηση θα σε περιμένει.";
            lostResume.SetActive(false);
        }
        else if (lostLayer.activeSelf)
        {
            lostTitle.text = "Ο αισθητήρας συνδέθηκε ξανά";
            lostText.text = "Όταν θέλεις, συνέχισε από εκεί που σταμάτησες.";
            lostResume.SetActive(true);
        }
    }

    void ResumeAfterSensor()
    {
        lostLayer.SetActive(false);
        if (reachDetector != null) reachDetector.enabled = true;
    }

    void SetPaused(bool value)
    {
        paused = value;
        Time.timeScale = value ? 0f : 1f;
        if (reachDetector != null) reachDetector.enabled = !value;
        pauseLayer.SetActive(value);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    RectTransform Corner(Transform parent, string name, Vector2 corner, Vector2 offset, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = corner;
        rt.anchoredPosition = offset;
        rt.sizeDelta = size;
        return rt;
    }

    void Build()
    {
        GameObject root = NewCanvas("HUDCanvas", canvasOrder);
        group = root.AddComponent<CanvasGroup>();

        RectTransform top = Corner(root.transform, "Progress", new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(300, 20));
        for (int i = 0; i < dots.Length; i++)
            dots[i] = Circle(top, "Dot" + i, Faint);

        RectTransform pauseCorner = Corner(root.transform, "PauseCorner", new Vector2(1f, 1f), new Vector2(-36, -30), new Vector2(160, 56));
        var pauseButton = Rounded(pauseCorner, "PauseButton", WithAlpha(Card, 0.7f), 1.7f);
        Stretch(pauseButton.rectTransform);
        Label(pauseButton.transform, 0, 0, 160, 56, "Παύση", 22, Body, true, TextAlignmentOptions.Center);
        OnClick(pauseButton, () => SetPaused(true));

        RectTransform move = Corner(root.transform, "MoveCorner", Vector2.zero, new Vector2(30, 20), new Vector2(400, 480));

        var halo = Glow(move, "Halo", WithAlpha(PageEdge, 0.92f));
        Center(halo.rectTransform, 0, -20, 820, 820);

        pose = Img(move, "Pose", Color.white);
        TopLeft(pose.rectTransform, 40, 0, 320, 320);
        pose.preserveAspect = true;

        cue = Label(move, 0, 325, 400, 90, "", 38, Title, true, TextAlignmentOptions.Top);
        cue.enableWordWrapping = true;

        hint = Label(move, 0, 418, 400, 50, "Άγγιξε ελαφρά και γύρνα στο κέντρο", 20, Body, false, TextAlignmentOptions.Top);
        hint.enableWordWrapping = true;

        BuildPause(root.transform);
        BuildSensorLost(root.transform);
    }

    void BuildPause(Transform root)
    {
        var layer = Img(root, "PauseLayer", WithAlpha(PageEdge, 0.88f));
        layer.raycastTarget = true;
        Stretch(layer.rectTransform);
        pauseLayer = layer.gameObject;

        RectTransform f = Frame(layer.transform, "PauseFrame");
        Label(f, 0, 380, 1920, 40, "ΠΑΥΣΗ", 22, Cyan, true, TextAlignmentOptions.Center, 8f);
        Label(f, 0, 430, 1920, 70, "Πάρε μια ανάσα", 52, Title, true, TextAlignmentOptions.Center);
        Label(f, 0, 510, 1920, 40, "Όταν θέλεις, συνέχισε από εκεί που σταμάτησες.", 26, Body, false, TextAlignmentOptions.Center);

        var resume = Rounded(f, "Resume", Amber, 1.7f);
        TopLeft(resume.rectTransform, 820, 600, 280, 64);
        Label(resume.transform, 0, 0, 280, 64, "Συνέχεια", 26, PageEdge, true, TextAlignmentOptions.Center);
        OnClick(resume, () => SetPaused(false));

        TextButton(f, 760, 690, 400, 40, "Προσβασιμότητα", 22, Cyan, TextAlignmentOptions.Center, () =>
        {
            AccessibilityPanel panel = FindFirstObjectByType<AccessibilityPanel>();
            if (panel != null) panel.Open();
        });

        TextButton(f, 760, 746, 400, 40, "Έξοδος στην αρχή", 22, Body, TextAlignmentOptions.Center, () =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScene);
        });

        pauseLayer.SetActive(false);
    }

    void BuildSensorLost(Transform root)
    {
        var layer = Img(root, "SensorLostLayer", WithAlpha(PageEdge, 0.9f));
        layer.raycastTarget = true;
        Stretch(layer.rectTransform);
        lostLayer = layer.gameObject;

        RectTransform f = Frame(layer.transform, "SensorLostFrame");
        Label(f, 0, 380, 1920, 40, "ΑΙΣΘΗΤΗΡΑΣ", 22, Amber, true, TextAlignmentOptions.Center, 8f);
        lostTitle = Label(f, 0, 430, 1920, 70, "", 48, Title, true, TextAlignmentOptions.Center);
        lostText = Label(f, 0, 510, 1920, 40, "", 26, Body, false, TextAlignmentOptions.Center);

        var resume = Rounded(f, "Resume", Amber, 1.7f);
        TopLeft(resume.rectTransform, 820, 600, 280, 64);
        Label(resume.transform, 0, 0, 280, 64, "Συνέχεια", 26, PageEdge, true, TextAlignmentOptions.Center);
        OnClick(resume, ResumeAfterSensor);
        lostResume = resume.gameObject;

        TextButton(f, 760, 690, 400, 40, "Έξοδος στην αρχή", 22, Body, TextAlignmentOptions.Center, () =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScene);
        });

        lostLayer.SetActive(false);
    }
}