using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using TMPro;
using System.Collections;
using static KinisisUI;

// Μενού: ο ασθενής γράφει τον κωδικό του, η εφαρμογή ελέγχει ότι υπάρχει στη βάση και ξεκινά την άσκηση. Από εδώ ανοίγει και η είσοδος του φυσικοθεραπευτή.
public class MainMenuUI : MonoBehaviour
{
    public string gameScene = "Game";
    public string dashboardScene = "Dashboard";
    public string codeKey = "patientCode";
    public string supabaseUrl = "";
    public string anonKey = "";

    static readonly Color IconBox = Hex("#0E1F38");

    TMP_InputField input;
    TextMeshProUGUI errorText;
    Image fade;
    bool checking;

    string BaseUrl
    {
        get
        {
            string u = supabaseUrl.Trim().TrimEnd('/');
            if (u.EndsWith("/rest/v1")) u = u.Substring(0, u.Length - 8);
            return u.TrimEnd('/');
        }
    }

    IEnumerator Start()
    {
        Build();

        input.text = PlayerPrefs.GetString(codeKey, "");
        EventSystem.current.SetSelectedGameObject(input.gameObject);
        input.ActivateInputField();

        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            fade.color = WithAlpha(PageEdge, 1f - t / 0.35f);
            yield return null;
        }
        fade.gameObject.SetActive(false);
    }

    public void Continue()
    {
        if (checking) return;

        string code = input.text.Trim().ToUpper();
        if (code.StartsWith("P")) code = "P" + code.Substring(1).Replace('O', '0');

        if (string.IsNullOrEmpty(code))
        {
            errorText.text = "Γράψε τον κωδικό σου για να συνεχίσεις.";
            input.ActivateInputField();
            return;
        }

        StartCoroutine(CheckAndEnter(code));
    }

    IEnumerator CheckAndEnter(string code)
    {
        checking = true;
        errorText.text = "";

        if (!string.IsNullOrEmpty(supabaseUrl) && !string.IsNullOrEmpty(anonKey))
        {
            string url = BaseUrl + "/rest/v1/patients?select=code&code=eq." + UnityWebRequest.EscapeURL(code);
            using (var req = UnityWebRequest.Get(url))
            {
                req.SetRequestHeader("apikey", anonKey.Trim());
                req.SetRequestHeader("Authorization", "Bearer " + anonKey.Trim());
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success && req.downloadHandler.text.Trim() == "[]")
                {
                    errorText.text = "Ο κωδικός δεν βρέθηκε. Ζήτησέ τον από τον φυσικοθεραπευτή σου.";
                    input.ActivateInputField();
                    checking = false;
                    yield break;
                }
            }
        }

        PlayerPrefs.SetString(codeKey, code);
        PlayerPrefs.Save();
        SceneManager.LoadScene(gameScene);
    }

    public void OpenTherapist()
    {
        SceneManager.LoadScene(dashboardScene);
    }

    void Build()
    {
        var root = NewCanvas("MenuCanvas", 0).transform;
        Background(root);

        var blobA = Glow(root, "BlobCyan", WithAlpha(Cyan, 0.12f));
        Center(blobA.rectTransform, -560, 220, 1100, 1100);
        var blobB = Glow(root, "BlobAmber", WithAlpha(Amber, 0.07f));
        Center(blobB.rectTransform, 640, -320, 1000, 1000);

        BuildIcon(root);

        var f = Frame(root);
        Label(f, 560, 347, 800, 30, "KINISISLAB", 19, Cyan, true, TextAlignmentOptions.Center, 10);
        Label(f, 510, 383, 900, 70, "Καλώς ήρθες", 53, Title, true, TextAlignmentOptions.Center);
        Label(f, 543, 529, 300, 60, "Ο κωδικός σου", 26, Body, true, TextAlignmentOptions.Right);

        var fieldEdge = Rounded(root, "FieldEdge", Cyan, 2.3f);
        Center(fieldEdge.rectTransform, 104, -19, 388, 90);
        var field = Rounded(root, "Field", Field, 2.5f);
        Center(field.rectTransform, 104, -19, 384, 86);
        input = InputBox(field.transform, 29, 0, 326, 86, "π.χ. P01", 29);
        input.onSubmit.AddListener(_ => Continue());
        input.onValueChanged.AddListener(_ => errorText.text = "");

        errorText = Label(f, 510, 620, 900, 30, "", 18, Error, false, TextAlignmentOptions.Center);

        var shadow = Glow(root, "ButtonGlow", WithAlpha(Amber, 0.18f));
        Center(shadow.rectTransform, 0, -185, 640, 200);
        var start = Rounded(root, "StartButton", Amber, 2.2f);
        Center(start.rectTransform, 0, -177, 480, 96);
        Label(start.transform, 0, 0, 480, 96, "Ξεκίνα", 31, PageEdge, true, TextAlignmentOptions.Center);
        OnClick(start, Continue);

        var link = TextButton(f, 760, 828, 400, 40, "Είσοδος φυσικοθεραπευτή", 19, Faint,
                              TextAlignmentOptions.Center, OpenTherapist);
        link.fontStyle |= FontStyles.Underline;

        fade = Img(root, "FadeIn", PageEdge);
        Stretch(fade.rectTransform);
    }

    void BuildIcon(Transform root)
    {
        var halo = Glow(root, "IconGlow", WithAlpha(Cyan, 0.25f));
        Center(halo.rectTransform, 0, 271, 190, 190);

        var edge = Rounded(root, "IconEdge", Cyan, 1.75f);
        Center(edge.rectTransform, 0, 271, 106, 106);
        var box = Rounded(root, "Icon", IconBox, 1.8f);
        Center(box.rectTransform, 0, 271, 102, 102);

        for (int i = 0; i < 8; i++)
        {
            var ray = Img(box.transform, "Ray" + i, WithAlpha(Cyan, i == 0 ? 1f : 0.45f));
            var rt = ray.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(i == 0 ? 3.5f : 2.5f, 30f);
            rt.localRotation = Quaternion.Euler(0f, 0f, -45f * i);
        }

        var dot = Circle(box.transform, "Dot", Color.white);
        Center(dot.rectTransform, 0, 0, 9, 9);
    }
}