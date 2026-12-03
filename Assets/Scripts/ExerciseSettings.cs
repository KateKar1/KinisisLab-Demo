using UnityEngine;

// Κρατά τις επιλογές της άσκησης (πλήρης ή σύντομη, επίπεδο δυσκολίας) και υπολογίζει τον στόχο κάθε κατεύθυνσης από την καλύτερη προηγούμενη επίδοση του ασθενή 

public static class ExerciseSettings
{
    public static readonly int[] EightDirections = { 0, 1, 2, 3, 4, 5, 6, 7 };
    public static readonly int[] ThreeDirections = { 0, 3, 5 };

    public static readonly string[] LevelNames = { "Εύκολο", "Μέτριο", "Δύσκολο" };
    public static readonly float[] LevelPercent = { 0.8f, 0.9f, 1.0f };

    public const float FirstTimeBest = 40f;
    public const float MinTarget = 20f;

    static float[] targets;

    public static bool ThreeOnly
    {
        get => PlayerPrefs.GetInt("exerciseThree", 0) == 1;
        set { PlayerPrefs.SetInt("exerciseThree", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static int Level
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("level", 1), 0, 2);
        set { PlayerPrefs.SetInt("level", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
    }

    public static int[] Directions => ThreeOnly ? ThreeDirections : EightDirections;

    public static void PrepareTargets()
    {
        float[] best = SessionHistory.BestDegrees(Directions);
        targets = new float[8];
        for (int d = 0; d < 8; d++)
        {
            float b = best[d] > 0f ? best[d] : FirstTimeBest;
            targets[d] = Mathf.Max(MinTarget, b * LevelPercent[Level]);
        }
    }

    public static float TargetFor(int direction)
    {
        if (targets == null) PrepareTargets();
        return targets[Mathf.Clamp(direction, 0, 7)];
    }
}