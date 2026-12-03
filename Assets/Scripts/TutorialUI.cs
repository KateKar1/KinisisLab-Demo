using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.Serialization;
using TMPro;
using static KinisisUI;

// Οδηγίες πριν από την άσκηση: δείχνει με εικόνες και γραπτές οδηγίες κάθε κατεύθυνση της άσκησης που επιλέχθηκε, και ο ασθενής διαλέγει το πόδι στήριξης και τη δυσκολία πριν ξεκινήσει.
public class TutorialUI : MonoBehaviour
{
    public ReachDetector reachDetector;
    public PreparationUI preparation;

    [FormerlySerializedAs("poses")] public Sprite[] posesLeft;
    public Sprite[] posesRight;
    public float autoPlaySeconds = 2.2f;

    static readonly string[] titles =
    {
        "Πρόσθια", "Προσθιο-εσωτερική", "Εσωτερική", "Οπισθο-εσωτερική",
        "Οπίσθια", "Οπισθο-εξωτερική", "Εξωτερική", "Προσθιο-εξωτερική"
    };

    static readonly string[] cellNames =
    {
        "Πρόσθια", "Προσθιο-\nεσωτερική", "Εσωτερική", "Οπισθο-\nεσωτερική",
        "Οπίσθια", "Οπισθο-\nεξωτερική", "Εξωτερική", "Προσθιο-\nεξωτερική"
    };

    static readonly string[] cuesLeft =
    {
        "Τέντωσε το πόδι ίσια μπροστά.",
        "Τέντωσε το πόδι διαγώνια μπροστά δεξιά.",
        "Τέντωσε το πόδι στο πλάι δεξιά.",
        "Τέντωσε το πόδι διαγώνια πίσω δεξιά.",
        "Τέντωσε το πόδι ίσια πίσω.",
        "Τέντωσε το πόδι διαγώνια πίσω αριστερά.",
        "Τέντωσε το πόδι στο πλάι αριστερά.",
        "Τέντωσε το πόδι διαγώνια μπροστά αριστερά."
    };

    static readonly string[] cuesRight =
    {
        "Τέντωσε το πόδι ίσια μπροστά.",
        "Τέντωσε το πόδι διαγώνια μπροστά αριστερά.",
        "Τέντωσε το πόδι στο πλάι αριστερά.",
        "Τέντωσε το πόδι διαγώνια πίσω αριστερά.",
        "Τέντωσε το πόδι ίσια πίσω.",
        "Τέντωσε το πόδι διαγώνια πίσω δεξιά.",
        "Τέντωσε το πόδι στο πλάι δεξιά.",
        "Τέντωσε το πόδι διαγώνια μπροστά δεξιά."
    };

    static readonly string[] stepTitles = { "Στήριξη", "Έκταση", "Επιστροφή" };
    static readonly string[] stepRules = { "Χέρια στη μέση", "Άγγιξε ελαφρά, χωρίς βάρος", "Γύρνα στο κέντρο" };
    static readonly string[] legNames = { "Αριστερό", "Δεξί" };

    static readonly Color Page = Hex("#020618");
    static readonly Color Stage = Hex("#171717");
    static readonly Color Side = Hex("#0C1021");
    static readonly Color Cell = new Color(15 / 255f, 23 / 255f, 43 / 255f, 0.6f);
    static readonly Color Panel = new Color(15 / 255f, 23 / 255f, 43 / 255f, 0.8f);
    static readonly Color CellSelected = new Color(116 / 255f, 212 / 255f, 1f, 0.10f);
    static readonly Color Soft = new Color(1f, 1f, 1f, 0.05f);
    static readonly Color TutAmber = Hex("#FFB900");
    static readonly Color Sky = Hex("#B8E6FE");
    static readonly Color TextMain = Hex("#F1F5F9");
    static readonly Color TextStep = Hex("#E2E8F0");
    static readonly Color TextCounter = Hex("#CAD5E2");
    static readonly Color TextBody = Hex("#90A1B9");
    static readonly Color TextLabel = Hex("#62748E");

    GameObject root;
    ExerciseSelect selector;
    Image poseImage, playIcon;
    TextMeshProUGUI startText, stepLabel, directionName, counterText, cueText, exerciseTitle, levelLabel;
    readonly Image[] cellBoxes = new Image[8];
    readonly Image[] thumbs = new Image[8];
    readonly TextMeshProUGUI[] cellLabels = new TextMeshProUGUI[8];

    Image[] legBoxes, levelBoxes;
    TextMeshProUGUI[] legTexts, levelTexts;

    float gridX, gridY, cellW, cellH, cellGap;

    int pos;
    bool playing;
    float timer;
    bool rightLeg;

    Sprite[] CurrentPoses => rightLeg && posesRight != null && posesRight.Length > 0 ? posesRight : posesLeft;

    void Start()
    {
        if (preparation == null) preparation = FindFirstObjectByType<PreparationUI>();
        selector = FindFirstObjectByType<ExerciseSelect>();

        rightLeg = PlayerPrefs.GetString("stanceLeg", "L") == "R";
        if (reachDetector != null) reachDetector.enabled = false;
        Build();
        ApplyChoices();
        Show(0);

        if (selector != null) root.SetActive(false);
    }

    public void Open()
    {
        root.SetActive(true);
        ApplyChoices();
        Show(0);
    }

    void BackToExercises()
    {
        playing = false;
        root.SetActive(false);
        if (selector != null) selector.Reopen();
    }

    void Update()
    {
        if (!playing) return;
        timer += Time.deltaTime;
        if (timer < autoPlaySeconds) return;
        timer = 0f;
        Show(pos + 1);
    }

    public void Show(int p)
    {
        int[] dirs = ExerciseSettings.Directions;
        int n = dirs.Length;
        pos = (p % n + n) % n;
        int d = dirs[pos];

        var set = CurrentPoses;
        poseImage.sprite = set != null && d < set.Length ? set[d] : null;
        stepLabel.text = $"ΚΙΝΗΣΗ {pos + 1:00}";
        directionName.text = titles[d];
        counterText.text = $"{pos + 1} / {n}";
        cueText.text = (rightLeg ? cuesRight : cuesLeft)[d];

        for (int k = 0; k < 8; k++)
        {
            bool selected = k == d;
            cellBoxes[k].color = selected ? CellSelected : Cell;
            cellLabels[k].color = selected ? Sky : TextMain;
        }
    }

    void PickLeg(int i)
    {
        rightLeg = i == 1;
        PlayerPrefs.SetString("stanceLeg", rightLeg ? "R" : "L");
        PlayerPrefs.Save();
        ApplyChoices();
        Show(pos);
    }

    void PickLevel(int i)
    {
        ExerciseSettings.Level = i;
        ApplyChoices();
    }

    void ApplyChoices()
    {
        exerciseTitle.text = ExerciseSettings.ThreeOnly ? "Σύντομη δοκιμασία" : "Πλήρης δοκιμασία";

        var set = CurrentPoses;
        for (int k = 0; k < 8; k++)
            thumbs[k].sprite = set != null && k < set.Length ? set[k] : null;

        int[] dirs = ExerciseSettings.Directions;
        for (int k = 0; k < 8; k++)
            cellBoxes[k].gameObject.SetActive(false);
        for (int j = 0; j < dirs.Length; j++)
        {
            Image cell = cellBoxes[dirs[j]];
            cell.gameObject.SetActive(true);
            float cx = gridX + (j % 2) * (cellW + 12);
            float cy = gridY + (j / 2) * (cellH + cellGap);
            TopLeft(cell.rectTransform, cx, cy, cellW, cellH);
        }

        Paint(legBoxes, legTexts, rightLeg ? 1 : 0);
        Paint(levelBoxes, levelTexts, ExerciseSettings.Level);

        int percent = Mathf.RoundToInt(ExerciseSettings.LevelPercent[ExerciseSettings.Level] * 100f);
        levelLabel.text = $"ΔΥΣΚΟΛΙΑ  ·  ΣΤΟΧΟΣ {percent}% ΤΟΥ ΚΑΛΥΤΕΡΟΥ ΣΟΥ";

        startText.text = rightLeg ? "Ξεκίνα με στήριξη στο δεξί" : "Ξεκίνα με στήριξη στο αριστερό";
    }

    void Paint(Image[] boxes, TextMeshProUGUI[] texts, int selected)
    {
        for (int i = 0; i < boxes.Length; i++)
        {
            boxes[i].color = i == selected ? Sky : Color.clear;
            texts[i].color = i == selected ? Page : TextBody;
        }
    }

    public void TogglePlay()
    {
        playing = !playing;
        timer = 0f;
        if (Theme != null) playIcon.sprite = playing ? Theme.iconPause : Theme.iconPlay;
    }

    public void StartExercise()
    {
        playing = false;
        root.SetActive(false);

        ExerciseSettings.PrepareTargets();

        var recorder = FindFirstObjectByType<SessionRecorder>();
        if (recorder != null)
            recorder.SendMessage("SetStanceLeg", rightLeg ? "R" : "L", SendMessageOptions.DontRequireReceiver);

        if (preparation != null) preparation.Begin();
        else if (reachDetector != null) reachDetector.enabled = true;
    }

    void Build()
    {
        root = NewCanvas("TutorialCanvas", 100);
        var bg = Img(root.transform, "Background", Page);
        bg.raycastTarget = true;
        Stretch(bg.rectTransform);
        var frame = Frame(root.transform);

        BuildStage(frame);
        BuildSidebar(frame);
    }

    void BuildStage(Transform frame)
    {
        var card = Box(frame, "Stage", 60, 60, 1160, 960, Stage, 1.5f).transform;

        stepLabel = Label(card, 52, 48, 600, 26, "", 18, TutAmber, true, TextAlignmentOptions.Left, 14);
        directionName = Label(card, 52, 82, 900, 80, "", 60, Color.white, true);

        var pill = Box(card, "Counter", 1008, 48, 100, 44, Soft, 2.2f).transform;
        counterText = Label(pill, 0, 0, 100, 44, "", 18, TextCounter, true, TextAlignmentOptions.Center);

        poseImage = Img(card, "Pose", Color.white);
        poseImage.preserveAspect = true;
        TopLeft(poseImage.rectTransform, 260, 190, 640, 640);

        Label(card, 52, 846, 400, 24, "ΟΔΗΓΙΑ ΚΙΝΗΣΗΣ", 16, TextLabel, true, TextAlignmentOptions.Left, 8);
        cueText = Label(card, 52, 878, 800, 50, "", 26, TextMain, true, TextAlignmentOptions.TopLeft);

        RoundButton(card, 904, Theme?.iconPrev, Soft, Color.white, () => Show(pos - 1));
        playIcon = RoundButton(card, 976, Theme?.iconPlay, TutAmber, Page, TogglePlay);
        RoundButton(card, 1048, Theme?.iconNext, Soft, Color.white, () => Show(pos + 1));
    }

    void BuildSidebar(Transform frame)
    {
        var card = Box(frame, "Sidebar", 1250, 60, 610, 960, Side, 1.5f).transform;
        const float x = 40, w = 530;

        Label(card, x, 40, 300, 22, "ΟΔΗΓΙΕΣ ΕΚΤΕΛΕΣΗΣ", 16, TextLabel, true, TextAlignmentOptions.Left, 14);
        TextButton(card, x + w - 200, 36, 200, 30, "← Άσκηση", 18, Sky, TextAlignmentOptions.Right, BackToExercises);
        exerciseTitle = Label(card, x, 72, w, 44, "", 32, Color.white, true, TextAlignmentOptions.TopLeft);

        for (int s = 0; s < 3; s++)
        {
            var row = Box(card, "Rule" + (s + 1), x, 136 + s * 58, w, 50, Panel, 3f).transform;
            Label(row, 20, 0, 44, 50, "0" + (s + 1), 18, Sky, true, TextAlignmentOptions.MidlineLeft);
            Label(row, 72, 5, w - 90, 18, stepTitles[s], 13, TextLabel, true);
            Label(row, 72, 23, w - 90, 24, stepRules[s], 17, TextStep, true);
        }

        Segmented(card, x, 330, w, "ΠΟΔΙ ΣΤΗΡΙΞΗΣ", legNames, PickLeg, out legBoxes, out legTexts, out _);
        Segmented(card, x, 418, w, "ΔΥΣΚΟΛΙΑ", ExerciseSettings.LevelNames, PickLevel,
                  out levelBoxes, out levelTexts, out levelLabel);

        gridX = x;
        gridY = 520;
        cellW = (w - 12) / 2f;
        cellH = 50;
        cellGap = 8;
        for (int k = 0; k < 8; k++)
        {
            cellBoxes[k] = Box(card, "Direction" + (k + 1), 0, 0, cellW, cellH, Cell, 3f);

            thumbs[k] = Img(cellBoxes[k].transform, "Thumb", Color.white);
            thumbs[k].preserveAspect = true;
            TopLeft(thumbs[k].rectTransform, 8, 3, 40, 44);

            cellLabels[k] = Label(cellBoxes[k].transform, 56, 0, cellW - 64, cellH, cellNames[k], 14, TextMain, true,
                                  TextAlignmentOptions.MidlineLeft);

            int captured = k;
            OnClick(cellBoxes[k], () => Show(System.Array.IndexOf(ExerciseSettings.Directions, captured)));
        }

        var start = Box(card, "StartButton", x, 840, w, 80, TutAmber, 2.5f);
        startText = Label(start.transform, 0, 0, w, 80, "", 23, Page, true, TextAlignmentOptions.Center);
        OnClick(start, StartExercise);
    }

    void Segmented(Transform card, float x, float y, float w, string label, string[] options,
                   UnityAction<int> pick, out Image[] boxes, out TextMeshProUGUI[] texts, out TextMeshProUGUI title)
    {
        title = Label(card, x, y, w, 22, label, 14, TextLabel, true, TextAlignmentOptions.Left, 6);
        var bar = Box(card, label, x, y + 26, w, 48, Panel, 2.5f).transform;

        int n = options.Length;
        float itemW = (w - 12 - (n - 1) * 6) / n;
        boxes = new Image[n];
        texts = new TextMeshProUGUI[n];

        for (int i = 0; i < n; i++)
        {
            boxes[i] = Box(bar, options[i], 6 + i * (itemW + 6), 5, itemW, 38, Color.clear, 3f);
            texts[i] = Label(boxes[i].transform, 0, 0, itemW, 38, options[i], 16, TextBody, true, TextAlignmentOptions.Center);
            int captured = i;
            OnClick(boxes[i], () => pick(captured));
        }
    }

    Image Box(Transform parent, string name, float x, float y, float w, float h, Color color, float roundness)
    {
        var img = Rounded(parent, name, color, roundness);
        TopLeft(img.rectTransform, x, y, w, h);
        return img;
    }

    Image RoundButton(Transform parent, float x, Sprite icon, Color fill, Color iconColor, UnityAction action)
    {
        var bg = Circle(parent, "Button", fill);
        TopLeft(bg.rectTransform, x, 868, 60, 60);
        OnClick(bg, action);

        var iconImg = Img(bg.transform, "Icon", iconColor, icon);
        Center(iconImg.rectTransform, 0, 0, 24, 24);
        return iconImg;
    }
}