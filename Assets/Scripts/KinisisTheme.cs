using UnityEngine;
using TMPro;

[CreateAssetMenu(fileName = "KinisisTheme", menuName = "KinisisLab/Theme")]
// Αρχείο ρυθμίσεων εμφάνισης: συγκεντρώνει σε ένα σημείο τις γραμματοσειρές, τα βασικά σχήματα (στρογγυλεμένα πλαίσια, κύκλους, λάμψη) και τα εικονίδια που χρησιμοποιούν οι οθόνες της εφαρμογής.
public class KinisisTheme : ScriptableObject
{
    public TMP_FontAsset font;
    public TMP_FontAsset boldFont;

    public Sprite rounded;
    public Sprite circle;
    public Sprite ring;
    public Sprite glow;

    public Sprite iconPrev;
    public Sprite iconNext;
    public Sprite iconPlay;
    public Sprite iconPause;
}