using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using static KinisisUI;

// Οθόνη ολοκλήρωσης: εμφανίζεται όταν ο αστερισμός ανέβει στον ουρανό και δείχνει στον ασθενή πόσες κινήσεις έκανε και πόσο χρόνο χρειάστηκε. Με το κουμπί «Τέλος» επιστρέφει στο μενού.
public class SummaryUI : MonoBehaviour
{
    public string menuScene = "MainMenu";
    public float fadeSeconds = 1.2f;

    GameObject root;
    CanvasGroup group;
    TextMeshProUGUI stats;

    void Start()
    {
        root = NewCanvas("SummaryCanvas", 50);
        group = root.AddComponent<CanvasGroup>();
        RectTransform frame = Frame(root.transform);

        var shade = Glow(frame, "Shade", WithAlpha(PageEdge, 0.85f));
        Center(shade.rectTransform, 0, -470, 1800, 600);

        var card = Rounded(frame, "Card", Card, 2f);
        Center(card.rectTransform, 0, -340, 820, 250);

        Label(card.transform, 0, 30, 820, 30, "ΟΛΟΚΛΗΡΩΘΗΚΕ", 20, Cyan, true, TextAlignmentOptions.Center, 8f);
        Label(card.transform, 0, 66, 820, 50, "Αυτό είναι το αστέρι σου σήμερα", 38, Title, true, TextAlignmentOptions.Center);
        stats = Label(card.transform, 0, 120, 820, 34, "", 24, Body, false, TextAlignmentOptions.Center);

        var button = Rounded(card.transform, "Button", Amber, 1.7f);
        TopLeft(button.rectTransform, 290, 170, 240, 56);
        Label(button.transform, 0, 0, 240, 56, "Τέλος", 24, PageEdge, true, TextAlignmentOptions.Center);
        OnClick(button, () => SceneManager.LoadScene(menuScene));

        root.SetActive(false);
    }

    public void Show(int done, int total, float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        stats.text = $"{done}/{total} κινήσεις   ·   {m:00}:{s:00}";

        root.SetActive(true);
        StartCoroutine(Fade());
    }

    IEnumerator Fade()
    {
        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.deltaTime;
            group.alpha = Mathf.SmoothStep(0f, 1f, t / fadeSeconds);
            yield return null;
        }
        group.alpha = 1f;
    }
}