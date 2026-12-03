using UnityEngine;
using UnityEngine.UI;
// Γραφικό στοιχείο της διεπαφής που σχεδιάζει ένα γεμάτο πολύγωνο από ένα σύνολο σημείων. Χρησιμοποιείται για την περιοχή του διαγράμματος ραντάρ στο dashboard του φυσικοθεραπευτή.
public class PolygonGraphic : MaskableGraphic
{
    Vector2[] points = new Vector2[0];

    public void SetPoints(Vector2[] p)
    {
        points = p;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (points == null || points.Length < 3) return;

        var v = UIVertex.simpleVert;
        v.color = color;
        v.position = Vector2.zero;
        vh.AddVert(v);

        foreach (var p in points)
        {
            v.position = p;
            vh.AddVert(v);
        }

        for (int i = 0; i < points.Length; i++)
            vh.AddTriangle(0, 1 + i, 1 + (i + 1) % points.Length);
    }
}