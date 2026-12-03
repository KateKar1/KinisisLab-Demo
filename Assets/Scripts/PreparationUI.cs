using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using static KinisisUI;

// Οθόνη προετοιμασίας: αρχικά ελέγχει ότι ο αισθητήρας είναι συνδεδεμένος, στη συνέχεια εμφανίζει αντίστροφη μέτρηση ώστε ο ασθενής να πάρει τη θέση του και, τέλος, δείχνει την πρόοδο της βαθμονόμησης.

public class PreparationUI : MonoBehaviour
{
    public ReachDetector reachDetector;
    public MicrobitInput microbit;
    public Sprite legImage;
    public int countdownSeconds = 5;

    GameObject root, attachPhase, countdownPhase, calibratePhase;
    Image statusBox, statusDot, goButton;
    TextMeshProUGUI statusText, goText, countdownText;
    readonly Image[] rays = new Image[8];

    enum Phase { Hidden, Attach, Countdown, Calibrate }
    Phase phase = Phase.Hidden;
    bool ready;

    void Awake()
    {
        Build();
        root.SetActive(false);
    }

    void OnEnable()
    {
        if (reachDetector != null) reachDetector.OnCalibrationProgress += UpdateProgress;
    }

    void OnDisable()
    {
        if (reachDetector != null) reachDetector.OnCalibrationProgress -= UpdateProgress;
    }

    public void Begin()
    {
        root.SetActive(true);
        ShowPhase(Phase.Attach);
    }

    void Update()
    {
        if (phase == Phase.Attach) RefreshStatus();
    }

    void RefreshStatus()
    {
        bool keyboard = reachDetector != null && reachDetector.useKeyboard;
        bool streaming = microbit != null && microbit.Connected && microbit.Acceleration != Vector3.zero;

        if (keyboard) SetStatus(Cyan, "ΛΕΙΤΟΥΡΓΙΑ ΔΟΚΙΜΗΣ ΧΩΡΙΣ ΑΙΣΘΗΤΗΡΑ", true);
        else if (streaming) SetStatus(Green, "Ο ΑΙΣΘΗΤΗΡΑΣ ΣΥΝΔΕΘΗΚΕ", true);
        else SetStatus(Amber, "ΣΥΝΔΕΣΕ ΤΟ MICRO:BIT ΜΕ ΤΟ ΚΑΛΩΔΙΟ USB", false);
    }

    void SetStatus(Color c, string text, bool canContinue)
    {
        statusBox.color = WithAlpha(c, 0.10f);
        statusDot.color = c;
        statusText.color = c;
        statusText.text = text;
        ready = canContinue;
        goButton.color = canContinue ? Amber : Disabled;
        goText.color = canContinue ? PageEdge : WithAlpha(PageEdge, 0.5f);
    }

    public void Go()
    {
        if (!ready) return;
        StartCoroutine(CountdownThenCalibrate());
    }

    IEnumerator CountdownThenCalibrate()
    {
        ShowPhase(Phase.Countdown);
        for (int n = countdownSeconds; n > 0; n--)
        {
            countdownText.text = n.ToString();
            yield return new WaitForSeconds(1f);
        }

        ShowPhase(Phase.Calibrate);
        SetProgress(0f);

        bool sensor = reachDetector != null && reachDetector.UsingSensor;
        if (sensor)
        {
            reachDetector.RestartCalibration();
            reachDetector.enabled = true;
            while (!reachDetector.IsCalibrated) yield return null;
        }
        else
        {
            float t = 0f;
            while (t < 4f)
            {
                t += Time.deltaTime;
                SetProgress(t / 4f);
                yield return null;
            }
            if (reachDetector != null) reachDetector.enabled = true;
        }

        SetProgress(1f);
        yield return new WaitForSeconds(0.5f);
        root.SetActive(false);
        phase = Phase.Hidden;
    }

    void UpdateProgress(float p)
    {
        if (phase == Phase.Calibrate) SetProgress(p);
    }

    void SetProgress(float p)
    {
        int lit = Mathf.Clamp(Mathf.FloorToInt(p * 8f + 0.001f), 0, 8);
        for (int i = 0; i < 8; i++)
        {
            bool on = i < lit;
            rays[i].color = on ? Cyan : RayColor;
            rays[i].rectTransform.sizeDelta = new Vector2(on ? 6f : 4f, 112f);
        }
    }

    void ShowPhase(Phase p)
    {
        phase = p;
        attachPhase.SetActive(p == Phase.Attach);
        countdownPhase.SetActive(p == Phase.Countdown);
        calibratePhase.SetActive(p == Phase.Calibrate);
    }

    void Build()
    {
        root = NewCanvas("PreparationCanvas", 90);
        Background(root.transform);
        var frame = Frame(root.transform);

        attachPhase = Frame(frame, "Attach").gameObject;
        countdownPhase = Frame(frame, "Countdown").gameObject;
        calibratePhase = Frame(frame, "Calibrate").gameObject;

        BuildAttach(attachPhase.transform);
        BuildCountdown(countdownPhase.transform);
        BuildCalibrate(calibratePhase.transform);
    }

    void BuildAttach(Transform p)
    {
        Label(p, 144, 210, 800, 34, "ΕΤΟΙΜΑΣΟΥ", 24, Cyan, true, TextAlignmentOptions.Left, 30);
        var title = Label(p, 144, 260, 1000, 260, "ΔΕΣΕ ΤΟΝ\nΑΙΣΘΗΤΗΡΑ", 110, Title, true, TextAlignmentOptions.TopLeft);
        title.lineSpacing = -18;
        Label(p, 144, 548, 940, 110, "Στερέωσε το micro:bit μπροστά στην κνήμη, λίγο κάτω από το γόνατο.",
              34, Body, false, TextAlignmentOptions.TopLeft);

        statusBox = Rounded(p, "Status", WithAlpha(Color.white, 0.08f), 2.5f);
        TopLeft(statusBox.rectTransform, 144, 690, 860, 76);
        statusDot = Circle(statusBox.transform, "Dot", Green);
        TopLeft(statusDot.rectTransform, 30, 29, 18, 18);
        statusText = Label(statusBox.transform, 64, 0, 780, 76, "", 28, Green, true, TextAlignmentOptions.MidlineLeft);

        goButton = Rounded(p, "GoButton", Amber, 2f);
        TopLeft(goButton.rectTransform, 144, 810, 420, 120);
        goText = Label(goButton.transform, 0, 0, 420, 120, "ΠΑΜΕ", 46, PageEdge, true, TextAlignmentOptions.Center);
        OnClick(goButton, Go);

        var card = Rounded(p, "LegCard", Card, 1.4f);
        TopLeft(card.rectTransform, 1180, 60, 660, 960);
        if (legImage != null)
        {
            var leg = Img(card.transform, "Leg", Color.white, legImage);
            leg.preserveAspect = true;
            TopLeft(leg.rectTransform, 60, 80, 540, 800);
        }
    }

    void BuildCountdown(Transform p)
    {
        Label(p, 0, 170, 1920, 34, "ΠΡΟΕΤΟΙΜΑΣΙΑ", 24, Cyan, true, TextAlignmentOptions.Center, 30);
        Label(p, 0, 220, 1920, 110, "ΠΗΓΑΙΝΕ ΣΤΗ ΘΕΣΗ ΣΟΥ", 88, Title, true, TextAlignmentOptions.Center);
        Label(p, 0, 350, 1920, 50, "Στάσου σε ελεύθερο χώρο, περίπου 2 μέτρα από την οθόνη.", 36, Body, false, TextAlignmentOptions.Center);
        Label(p, 0, 404, 1920, 50, "Άφησε χώρο γύρω σου.", 36, Body, false, TextAlignmentOptions.Center);
        countdownText = Label(p, 0, 490, 1920, 360, "5", 300, Amber, true, TextAlignmentOptions.Center);
    }

    void BuildCalibrate(Transform p)
    {
        Label(p, 0, 110, 1920, 34, "ΒΑΘΜΟΝΟΜΗΣΗ ΑΙΣΘΗΤΗΡΑ", 24, Cyan, true, TextAlignmentOptions.Center, 30);
        Label(p, 0, 160, 1920, 120, "ΣΤΑΣΟΥ ΣΤΑΘΕΡΑ", 100, Title, true, TextAlignmentOptions.Center);
        Label(p, 0, 290, 1920, 56, "Στάσου στα δύο πόδια, ακίνητα, με τα χέρια στη μέση.", 38, Body, false, TextAlignmentOptions.Center);

        var halo = Glow(p, "Halo", WithAlpha(Cyan, 0.10f));
        TopLeft(halo.rectTransform, 640, 270, 640, 640);

        var star = Star(p, 350, 112, rays, out _);
        TopLeft(star, 785, 415, 350, 350);
    }
}