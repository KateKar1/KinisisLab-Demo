using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
using TMPro;
using static KinisisUI;

// Οθόνη επιλογής άσκησης: εμφανίζει τις δύο πλατφόρμες (πλήρης με 8 κατευθύνσεις, σύντομη με 3), ο ασθενής επιλέγει με το ποντίκι ή με τα βέλη και το Enter, και στη συνέχεια ανοίγουν οι οδηγίες.
public class ExerciseSelect : MonoBehaviour
{
    public PlatformController fullPlatform;
    public PlatformController shortPlatform;
    public TutorialUI tutorial;
    public Camera cam;

    const float Spacing = 6f;
    const float BobHeight = 0.12f;
    const float HoverLift = 0.35f;
    const float MoveSeconds = 1f;
    static readonly Vector3 OverviewOffset = new Vector3(0f, 8f, -19f);
    const float TopHeight = 22f;
    const float TopLookZ = -1f;
    const float TopBehind = 2f;

    static readonly Color LaneGlow = new Color(0.13f, 0.83f, 0.93f) * 2f;

    enum Mode { Overview, Detail, Chosen }
    Mode mode = Mode.Overview;

    Vector3 home;
    Vector3 gamePos;
    Quaternion gameRot;
    PlatformController hovered, selected;
    float liftFull, liftShort;
    Vector3 lastMouse;
    Coroutine moving;
    Material laneBright;

    GameObject root, header, detail;
    RectTransform fullTag, shortTag;
    TextMeshProUGUI fullTitle, shortTitle, detailName, detailCount, detailText;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        home = fullPlatform.transform.position;
        gamePos = cam.transform.position;
        gameRot = cam.transform.rotation;

        fullPlatform.gameObject.SetActive(true);
        shortPlatform.gameObject.SetActive(true);

        laneBright = new Material(fullPlatform.laneIdle);
        laneBright.EnableKeyword("_EMISSION");
        laneBright.SetColor("_EmissionColor", LaneGlow);
    }

    void Start()
    {
        BuildUI();
        EnterOverview(true);
    }

    Vector3 SlotPos(PlatformController p) => home + Vector3.right * (p == fullPlatform ? -Spacing : Spacing);

    void SetVisible(PlatformController p, bool visible)
    {
        foreach (Renderer r in p.GetComponentsInChildren<Renderer>(true))
            r.enabled = visible;
    }

    void SetLanesBright(PlatformController p, bool bright)
    {
        foreach (Renderer lane in p.lanes)
            lane.sharedMaterial = bright ? laneBright : p.laneIdle;
    }

    void Update()
    {
        if (mode == Mode.Chosen) return;

        SetLanesBright(fullPlatform, true);
        SetLanesBright(shortPlatform, true);

        Float(fullPlatform, ref liftFull, hovered == fullPlatform, 0f);
        Float(shortPlatform, ref liftShort, hovered == shortPlatform, 1.7f);

        bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

        if (mode == Mode.Overview)
        {
            PlatformController mouse = PlatformUnderMouse();
            if (Input.mousePosition != lastMouse)
            {
                hovered = mouse;
                lastMouse = Input.mousePosition;
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow)) hovered = fullPlatform;
            if (Input.GetKeyDown(KeyCode.RightArrow)) hovered = shortPlatform;

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Input.GetMouseButtonDown(0) && mouse != null && !overUI) Focus(mouse);
            else if (enter && hovered != null) Focus(hovered);

            PlaceTag(fullTag, fullTitle, fullPlatform);
            PlaceTag(shortTag, shortTitle, shortPlatform);
        }
        else if (mode == Mode.Detail)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) EnterOverview(false);
            else if (enter) Choose();
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow))
                Focus(selected == fullPlatform ? shortPlatform : fullPlatform);
        }
    }

    void Float(PlatformController p, ref float lift, bool up, float phase)
    {
        bool still = AccessibilitySettings.ReduceMotion;
        float target = up ? HoverLift : 0f;
        lift = still ? target : Mathf.Lerp(lift, target, 6f * Time.deltaTime);
        float bob = still ? 0f : Mathf.Sin(Time.time * 0.8f + phase) * BobHeight;
        p.transform.position = SlotPos(p) + Vector3.up * (lift + bob);
    }

    PlatformController PlatformUnderMouse()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        Plane top = new Plane(Vector3.up, home + Vector3.up * 1.5f);
        if (!top.Raycast(ray, out float distance)) return null;

        Vector3 hit = ray.GetPoint(distance);
        foreach (PlatformController p in new[] { fullPlatform, shortPlatform })
        {
            Vector3 c = SlotPos(p);
            c.y = hit.y;
            if (Vector3.Distance(hit, c) < 4.6f) return p;
        }
        return null;
    }

    void EnterOverview(bool instant)
    {
        mode = Mode.Overview;
        selected = null;

        SetVisible(fullPlatform, true);
        SetVisible(shortPlatform, true);

        header.SetActive(true);
        fullTag.gameObject.SetActive(true);
        shortTag.gameObject.SetActive(true);
        detail.SetActive(false);

        MoveCamera(home + OverviewOffset, home + Vector3.up * 0.5f, instant);
    }

    void Focus(PlatformController p)
    {
        mode = Mode.Detail;
        selected = p;
        hovered = p;

        SetVisible(fullPlatform, p == fullPlatform);
        SetVisible(shortPlatform, p == shortPlatform);

        header.SetActive(false);
        fullTag.gameObject.SetActive(false);
        shortTag.gameObject.SetActive(false);
        detail.SetActive(true);

        bool full = p == fullPlatform;
        detailCount.text = full ? "8 ΚΑΤΕΥΘΥΝΣΕΙΣ" : "3 ΚΑΤΕΥΘΥΝΣΕΙΣ";
        detailName.text = full ? "Πλήρης δοκιμασία" : "Σύντομη δοκιμασία";
        detailText.text = full
            ? "Η πλήρης άσκηση ισορροπίας: απλώνεις το πόδι σε 8 κατευθύνσεις γύρω από το πόδι στήριξης."
            : "Μπροστά και διαγώνια πίσω. Πιο γρήγορη, για καθημερινή εξάσκηση.";

        Vector3 c = SlotPos(p);
        Vector3 look = c + new Vector3(0f, 0f, TopLookZ);
        Vector3 pos = c + new Vector3(0f, TopHeight, TopLookZ - TopBehind);
        MoveCamera(pos, look, false);
    }

    void Choose()
    {
        if (selected == null) return;
        mode = Mode.Chosen;

        ExerciseSettings.ThreeOnly = selected == shortPlatform;

        PlatformController other = selected == fullPlatform ? shortPlatform : fullPlatform;
        SetVisible(other, false);
        SetVisible(selected, true);
        other.transform.position = home + Vector3.down * 50f;
        selected.transform.position = home;

        SetLanesBright(fullPlatform, false);
        SetLanesBright(shortPlatform, false);

        if (moving != null) StopCoroutine(moving);
        cam.transform.SetPositionAndRotation(gamePos, gameRot);

        PlatformController.Active = selected;
        selected.SetCurrent(0);

        root.SetActive(false);
        if (tutorial != null) tutorial.Open();
    }

    public void Reopen()
    {
        PlatformController.Active = null;
        root.SetActive(true);
        EnterOverview(false);
    }

    void MoveCamera(Vector3 pos, Vector3 look, bool instant)
    {
        Quaternion rot = Quaternion.LookRotation(look - pos);
        if (moving != null) StopCoroutine(moving);

        if (instant || AccessibilitySettings.ReduceMotion) cam.transform.SetPositionAndRotation(pos, rot);
        else moving = StartCoroutine(MoveRoutine(pos, rot));
    }

    IEnumerator MoveRoutine(Vector3 pos, Quaternion rot)
    {
        Vector3 p0 = cam.transform.position;
        Quaternion r0 = cam.transform.rotation;
        float t = 0f;
        while (t < MoveSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / MoveSeconds);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(p0, pos, k), Quaternion.Slerp(r0, rot, k));
            yield return null;
        }
        moving = null;
    }

    void PlaceTag(RectTransform tag, TextMeshProUGUI title, PlatformController p)
    {
        Vector3 world = p.transform.position + new Vector3(0f, 0f, -5.2f);
        tag.position = cam.WorldToScreenPoint(world);
        title.color = hovered == p ? Cyan : Title;
    }

    void BuildUI()
    {
        root = NewCanvas("ExerciseSelectCanvas", 90);
        RectTransform frame = Frame(root.transform);

        var head = new GameObject("Header", typeof(RectTransform)).GetComponent<RectTransform>();
        head.SetParent(frame, false);
        Stretch(head);
        header = head.gameObject;
        Label(head, 0, 70, 1920, 30, "ΕΠΙΛΟΓΗ ΑΣΚΗΣΗΣ", 20, Cyan, true, TextAlignmentOptions.Center, 8f);
        Label(head, 0, 108, 1920, 64, "Ποια άσκηση θα κάνεις σήμερα;", 48, Title, true, TextAlignmentOptions.Center);
        Label(head, 0, 180, 1920, 34, "Κάνε κλικ σε μια πλατφόρμα  ·  ή ← → και Enter", 22, Body, false, TextAlignmentOptions.Center);

        fullTag = Tag(root.transform, "Πλήρης δοκιμασία", "8 κατευθύνσεις", out fullTitle);
        shortTag = Tag(root.transform, "Σύντομη δοκιμασία", "3 κατευθύνσεις", out shortTitle);

        var card = Rounded(frame, "Detail", Card, 2f);
        TopLeft(card.rectTransform, 560, 770, 800, 260);
        detail = card.gameObject;
        detailCount = Label(card.transform, 40, 28, 720, 26, "", 18, Cyan, true, TextAlignmentOptions.Left, 6f);
        detailName = Label(card.transform, 40, 58, 720, 56, "", 40, Title, true);
        detailText = Label(card.transform, 40, 118, 720, 60, "", 22, Body, false, TextAlignmentOptions.TopLeft);
        detailText.enableWordWrapping = true;

        var choose = Rounded(card.transform, "Choose", Amber, 1.7f);
        TopLeft(choose.rectTransform, 40, 186, 260, 56);
        Label(choose.transform, 0, 0, 260, 56, "Επιλογή", 24, PageEdge, true, TextAlignmentOptions.Center);
        OnClick(choose, Choose);

        TextButton(card.transform, 330, 186, 220, 56, "← Πίσω", 22, Body, TextAlignmentOptions.MidlineLeft,
                   () => EnterOverview(false));

        detail.SetActive(false);
    }

    RectTransform Tag(Transform parent, string title, string sub, out TextMeshProUGUI titleText)
    {
        var rt = new GameObject("Tag", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(500, 90);
        titleText = Label(rt, 0, 0, 500, 50, title, 34, Title, true, TextAlignmentOptions.Center);
        Label(rt, 0, 50, 500, 30, sub, 20, Body, false, TextAlignmentOptions.Center);
        return rt;
    }
}