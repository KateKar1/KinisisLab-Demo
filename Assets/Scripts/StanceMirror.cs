using UnityEngine;

// Καθρεφτίζει την πλατφόρμα όταν το πόδι στήριξης είναι το δεξί, ώστε οι κατευθύνσεις να αντιστοιχούν σωστά και στα δύο πόδια.
public class StanceMirror : MonoBehaviour
{
    public PlatformController platform;

    void Update()
    {
        if (platform != null && platform.current > 0) return;

        bool left = PlayerPrefs.GetString("stanceLeg", "L") != "R";

        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * (left ? 1f : -1f);
        transform.localScale = s;
    }
}