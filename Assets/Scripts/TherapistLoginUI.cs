using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using static KinisisUI;
// Οθόνη εισόδου του φυσικοθεραπευτή: ζητά ένα τετραψήφιο PIN και, αν είναι σωστό, ανοίγει τη λίστα των ασθενών. Η είσοδος ισχύει όσο είναι ανοιχτή η εφαρμογή.
public class TherapistLoginUI : MonoBehaviour
{
    public string pin = "1234";
    public string menuScene = "MainMenu";

    static readonly Color Slot = new Color(8 / 255f, 13 / 255f, 26 / 255f, 0.8f);

    GameObject root;
    readonly Image[] slotEdges = new Image[4];
    readonly Image[] dots = new Image[4];
    Image enterButton;
    TextMeshProUGUI errorText;
    string typed = "";

    void Start()
    {
        if (TherapistSession.LoggedIn) return;
        Build();
        Refresh();
    }

    void Update()
    {
        if (root == null || !root.activeSelf) return;

        foreach (char c in UnityEngine.Input.inputString)
        {
            if (c == '\b')
            {
                if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1);
                errorText.text = "";
            }
            else if (c == '\n' || c == '\r') Submit();
            else if (char.IsDigit(c) && typed.Length < 4)
            {
                typed += c;
                errorText.text = "";
            }
        }
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < 4; i++)
        {
            dots[i].enabled = i < typed.Length;
            slotEdges[i].color = i == typed.Length ? Cyan : CardEdge;
        }
        enterButton.color = typed.Length == 4 ? Amber : Disabled;
    }

    public void Submit()
    {
        if (typed.Length < 4) return;

        if (typed == pin)
        {
            TherapistSession.LoggedIn = true;
            root.SetActive(false);
            var list = FindFirstObjectByType<PatientListUI>();
            if (list != null) list.Show();
        }
        else
        {
            errorText.text = "Λάθος PIN. Δοκίμασε ξανά.";
            typed = "";
        }
    }

    public void Back()
    {
        SceneManager.LoadScene(menuScene);
    }

    void Build()
    {
        root = NewCanvas("TherapistLoginCanvas", 210);
        Background(root.transform);

        const float cw = 806f, ch = 557f;
        var edge = Rounded(root.transform, "CardEdge", CardEdge, 1f);
        Center(edge.rectTransform, 0, 0, cw + 2, ch + 2);
        var card = Rounded(root.transform, "Card", Card, 1f);
        Center(card.rectTransform, 0, 0, cw, ch);
        var c = card.transform;

        Label(c, 0, 58, cw, 24, "KINISISLAB", 17, Cyan, true, TextAlignmentOptions.Center, 28);
        Label(c, 0, 104, cw, 50, "Είσοδος φυσικοθεραπευτή", 43, Title, true, TextAlignmentOptions.Center);

        const float sw = 96f, sh = 115f, gap = 19f;
        float startX = (cw - (4 * sw + 3 * gap)) / 2f;
        for (int i = 0; i < 4; i++)
        {
            float x = startX + i * (sw + gap);
            slotEdges[i] = Rounded(c, "SlotEdge" + i, CardEdge, 2.4f);
            TopLeft(slotEdges[i].rectTransform, x - 1, 201, sw + 2, sh + 2);
            var slot = Rounded(c, "Slot" + i, Slot, 2.5f);
            TopLeft(slot.rectTransform, x, 202, sw, sh);

            dots[i] = Circle(slot.transform, "Dot" + i, Title);
            Center(dots[i].rectTransform, 0, 0, 20, 20);
        }

        errorText = Label(c, 0, 326, cw, 28, "", 18, Error, false, TextAlignmentOptions.Center);

        enterButton = Rounded(c, "EnterButton", Disabled, 2.4f);
        TopLeft(enterButton.rectTransform, 68, 365, 670, 82);
        Label(enterButton.transform, 0, 0, 670, 82, "Είσοδος", 24, PageEdge, true, TextAlignmentOptions.Center);
        OnClick(enterButton, Submit);

        TextButton(c, 0, 476, cw, 26, "← Πίσω", 17, Body, TextAlignmentOptions.Center, Back);
    }
}