using UnityEngine;

//Αποθηκεύει τις ρυθμίσεις προσβασιμότητας (μεγάλο κείμενο, υψηλή αντίθεση, λιγότερη κίνηση, ήχος) στον υπολογιστή, ώστε να διατηρούνται και στις επόμενες συνεδρίες. 
public static class AccessibilitySettings
{
    public static bool LargeText    { get => Get("a11yLargeText", false); set => Set("a11yLargeText", value); }
    public static bool HighContrast { get => Get("a11yContrast", false);  set => Set("a11yContrast", value); }
    public static bool ReduceMotion { get => Get("a11yMotion", false);    set => Set("a11yMotion", value); }
    public static bool Sound        { get => Get("a11ySound", true);      set => Set("a11ySound", value); }

    public static float TextScale => LargeText ? 1.25f : 1f;

    public static void ApplySound()
    {
        AudioListener.volume = Sound ? 1f : 0f;
    }

    static bool Get(string key, bool fallback) => PlayerPrefs.GetInt(key, fallback ? 1 : 0) == 1;

    static void Set(string key, bool value)
    {
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
    }
}