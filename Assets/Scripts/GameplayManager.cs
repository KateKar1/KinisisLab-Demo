using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

// Διαχειρίζεται τη ροή της άσκησης: καταγράφει κάθε έγκυρη κίνηση, προχωρά στην επόμενη κατεύθυνση και, όταν ολοκληρωθούν όλες, κλείνει τη συνεδρία και εμφανίζει την οθόνη ολοκλήρωσης 

public class GameplayManager : MonoBehaviour
{
    public ReachDetector reachDetector;
    public SessionRecorder recorder;
    public TextMeshProUGUI counterText;

    public GameObject summaryPanel;
    public TextMeshProUGUI summaryText;
    public CanvasGroup summaryCanvasGroup;
    public float summaryFadeSeconds = 1.2f;
    public float summaryDelay = 9f;

    public int trialsPerDirection = 1;

    private int step = 0;
    private int trialsDone = 0;
    private float sessionStartTime;
    private float sessionSeconds;

    void OnEnable()
    {
        if (reachDetector == null) return;
        reachDetector.OnReachCompleted += HandleReach;
    }

    void OnDisable()
    {
        if (reachDetector == null) return;
        reachDetector.OnReachCompleted -= HandleReach;
    }

    void Start()
    {
        sessionStartTime = Time.time;
        UpdateCounterText();
        if (summaryPanel != null) summaryPanel.SetActive(false);
    }

    void HandleReach(float score, float degrees)
    {
        PlatformController platform = PlatformController.Active;
        int[] dirs = ExerciseSettings.Directions;
        int total = dirs.Length;
        if (step >= total) return;

        if (recorder != null)
            recorder.Record(dirs[step], score, degrees, true);

        trialsDone++;

        if (trialsDone >= trialsPerDirection)
        {
            step++;

            if (platform != null)
                platform.SetCurrent(step < total ? dirs[step] : PlatformController.Done);

            trialsDone = 0;
            UpdateCounterText();

            if (step >= total)
            {
                sessionSeconds = Time.time - sessionStartTime;
                Invoke(nameof(ShowSummary), summaryDelay);
            }
        }
        else
        {
            UpdateCounterText();
        }
    }

    void UpdateCounterText()
    {
        if (counterText == null) return;
        counterText.text = $"{step}/{ExerciseSettings.Directions.Length}";
    }

    void ShowSummary()
    {
        if (recorder != null) recorder.CompleteSession();

        int total = ExerciseSettings.Directions.Length;

        SummaryUI ui = FindFirstObjectByType<SummaryUI>();
        if (ui != null)
        {
            ui.Show(step, total, sessionSeconds);
            return;
        }

        if (summaryPanel == null) return;

        int minutes = Mathf.FloorToInt(sessionSeconds / 60f);
        int seconds = Mathf.FloorToInt(sessionSeconds % 60f);

        if (summaryText != null)
            summaryText.text = $"{step}/{total} κατευθύνσεις     {minutes:00}:{seconds:00} διάρκεια";

        summaryPanel.SetActive(true);

        if (summaryCanvasGroup != null)
            StartCoroutine(FadeInSummary());
    }

    IEnumerator FadeInSummary()
    {
        summaryCanvasGroup.alpha = 0f;
        float t = 0f;
        while (t < summaryFadeSeconds)
        {
            t += Time.deltaTime;
            summaryCanvasGroup.alpha = Mathf.Clamp01(t / summaryFadeSeconds);
            yield return null;
        }
        summaryCanvasGroup.alpha = 1f;
    }

    public void BackToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}