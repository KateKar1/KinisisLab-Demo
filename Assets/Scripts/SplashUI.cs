using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using static KinisisUI;

// Αρχική οθόνη: εμφανίζει το λογότυπο με τις ακτίνες που φωτίζονται μία-μία, ενώ στο παρασκήνιο φορτώνεται το μενού.
public class SplashUI : MonoBehaviour
{
    public string nextScene = "MainMenu";
    public float showSeconds = 1.6f;
    public float stepSeconds = 0.3f;
    public float zoomSeconds = 0.4f;
    public float zoomScale = 1f;

    const string Tagline = "ΠΛΑΤΦΟΡΜΑ ΑΞΙΟΛΟΓΗΣΗΣ ΚΙΝΗΣΗΣ & ΙΣΟΡΡΟΠΙΑΣ";
    static readonly Color FooterColor = Hex("#334259");

    RectTransform logo;
    readonly Image[] rays = new Image[8];
    Image dot;
    CanvasGroup texts;
    Image overlay;
    int active;

    IEnumerator Start()
    {
        Build();
        SetActiveRay(0);

        var load = SceneManager.LoadSceneAsync(nextScene);
        if (load == null)
        {
            Debug.LogError($"Splash: η σκηνή '{nextScene}' δεν υπάρχει στο Build Profiles.");
            yield break;
        }
        load.allowSceneActivation = false;

        float t = 0f, step = 0f;
        while (t < showSeconds)
        {
            t += Time.deltaTime;
            step += Time.deltaTime;
            if (step >= stepSeconds)
            {
                step = 0f;
                SetActiveRay((active + 1) % 8);
            }
            yield return null;
        }

        t = 0f;
        while (t < zoomSeconds)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / zoomSeconds);
            logo.localScale = Vector3.one * Mathf.Lerp(1f, zoomScale, p * p * p);
            texts.alpha = 1f - Mathf.Clamp01(p * 3f);
            overlay.color = WithAlpha(PageEdge, Mathf.Clamp01((p - 0.5f) / 0.5f));
            yield return null;
        }

        load.allowSceneActivation = true;
    }

    void SetActiveRay(int k)
    {
        active = k;
        for (int i = 0; i < 8; i++)
        {
            bool on = i == k;
            rays[i].color = on ? Cyan : RayColor;
            rays[i].rectTransform.sizeDelta = new Vector2(on ? 5f : 3.6f, 90f);
        }
        rays[k].transform.SetAsLastSibling();
        dot.transform.SetAsLastSibling();
    }

    void Build()
    {
        var root = NewCanvas("SplashCanvas", 0).transform;
        Background(root);

        var halo = Glow(root, "Halo", WithAlpha(Cyan, 0.10f));
        Center(halo.rectTransform, 0, 120, 520, 520);

        logo = Star(root, 288, 90, rays, out dot);
        Center(logo, 0, 120, 288, 288);

        var group = new GameObject("Texts", typeof(RectTransform), typeof(CanvasGroup));
        group.transform.SetParent(root, false);
        Stretch(group.GetComponent<RectTransform>());
        texts = group.GetComponent<CanvasGroup>();
        var frame = Frame(group.transform);

        Label(frame, 0, 540 + 119 - 55, 1920, 110, "Kinisis<color=#22D3EE>Lab</color>",
              86, Title, true, TextAlignmentOptions.Center, -2);
        Label(frame, 0, 540 + 204 - 18, 1920, 36, Tagline,
              18, WithAlpha(Cyan, 0.5f), true, TextAlignmentOptions.Center, 23);
        Label(frame, 0, 1080 - 63 - 15, 1920, 30, "© 2026",
              14, FooterColor, false, TextAlignmentOptions.Center);

        overlay = Img(root, "Overlay", WithAlpha(PageEdge, 0f));
        Stretch(overlay.rectTransform);
    }
}