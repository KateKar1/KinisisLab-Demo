using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using static KinisisUI;
//Οθόνη ρυθμίσεων προσβασιμότητας: ο χρήστης ενεργοποιεί ή απενεργοποιεί το μεγάλο κείμενο, την υψηλή αντίθεση, τη λιγότερη κίνηση και τον ήχο. Οι αλλαγές εφαρμόζονται αμέσως και η οθόνη ανοίγει από το μενού ή από την παύση κατα τη διάρκεια του παιχνιδιού. 
public class AccessibilityPanel : MonoBehaviour
{
    public bool cornerButton = true;

    class Row
    {
        public Image box;
        public TextMeshProUGUI text;
        public System.Func<bool> get;
        public System.Action<bool> set;
        public bool textSetting;
    }

    readonly List<Row> rows = new List<Row>();
    GameObject panel;

    void Start()
    {
        AccessibilitySettings.ApplySound();
        Build();
    }

    void Update()
    {
        if (panel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    public void Open()
    {
        panel.SetActive(true);
    }

    void Build()
    {
        GameObject root = NewCanvas("AccessibilityCanvas", 200);

        if (cornerButton)
        {
            var corner = new GameObject("AccessibilityCorner", typeof(RectTransform)).GetComponent<RectTransform>();
            corner.SetParent(root.transform, false);
            corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(1f, 1f);
            corner.anchoredPosition = new Vector2(-36, -30);
            corner.sizeDelta = new Vector2(260, 56);
            var open = Rounded(corner, "Open", WithAlpha(Card, 0.8f), 1.7f);
            Stretch(open.rectTransform);
            Label(open.transform, 0, 0, 260, 56, "Προσβασιμότητα", 22, Body, true, TextAlignmentOptions.Center);
            OnClick(open, Open);
        }

        var layer = Img(root.transform, "Layer", WithAlpha(PageEdge, 0.85f));
        layer.raycastTarget = true;
        Stretch(layer.rectTransform);
        panel = layer.gameObject;

        var card = Rounded(layer.transform, "Card", Card, 2f);
        Center(card.rectTransform, 0, 0, 800, 640);
        Transform c = card.transform;

        Label(c, 50, 40, 700, 26, "ΠΡΟΣΒΑΣΙΜΟΤΗΤΑ", 18, Cyan, true, TextAlignmentOptions.Left, 8f);
        Label(c, 50, 70, 700, 50, "Ρυθμίσεις εμφάνισης και ήχου", 34, Title, true);

        AddRow(c, 150, "Μεγάλο κείμενο", "Όλα τα κείμενα 25% μεγαλύτερα.",
               () => AccessibilitySettings.LargeText, v => AccessibilitySettings.LargeText = v, true);
        AddRow(c, 245, "Υψηλή αντίθεση", "Πιο φωτεινά κείμενα πάνω στο σκούρο φόντο.",
               () => AccessibilitySettings.HighContrast, v => AccessibilitySettings.HighContrast = v, true);
        AddRow(c, 340, "Λιγότερη κίνηση", "Μειώνει τις κινήσεις και τις ομαλές μεταβάσεις.",
               () => AccessibilitySettings.ReduceMotion, v => AccessibilitySettings.ReduceMotion = v, false);
        AddRow(c, 435, "Ήχος", "Απαλοί ήχοι όταν ολοκληρώνεις μια κίνηση.",
               () => AccessibilitySettings.Sound, v => { AccessibilitySettings.Sound = v; AccessibilitySettings.ApplySound(); }, false);

        var ok = Rounded(c, "Ok", Amber, 1.7f);
        TopLeft(ok.rectTransform, 50, 545, 260, 60);
        Label(ok.transform, 0, 0, 260, 60, "Εντάξει", 24, PageEdge, true, TextAlignmentOptions.Center);
        OnClick(ok, Close);

        panel.SetActive(false);
    }

    void AddRow(Transform c, float y, string title, string description,
                System.Func<bool> get, System.Action<bool> set, bool textSetting)
    {
        Label(c, 50, y, 520, 36, title, 26, Title, true);
        Label(c, 50, y + 38, 520, 40, description, 19, Body, false, TextAlignmentOptions.TopLeft);

        var row = new Row { get = get, set = set, textSetting = textSetting };
        row.box = Rounded(c, title, Field, 1.7f);
        TopLeft(row.box.rectTransform, 600, y + 8, 150, 56);
        row.text = Label(row.box.transform, 0, 0, 150, 56, "", 22, Body, true, TextAlignmentOptions.Center);

        OnClick(row.box, () =>
        {
            row.set(!row.get());
            if (row.textSetting) RefreshText();
            foreach (Row r in rows) Paint(r);
        });

        rows.Add(row);
        Paint(row);
    }

    void Paint(Row r)
    {
        bool on = r.get();
        r.box.color = on ? Cyan : Field;
        r.text.text = on ? "Ναι" : "Όχι";
        r.text.color = on ? PageEdge : Body;
    }

    void Close()
    {
        panel.SetActive(false);
    }
}