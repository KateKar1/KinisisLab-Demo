using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Ελέγχει την πλατφόρμα και τις γραμμές των κατευθύνσεων: γεμίζει ζωντανά τη γραμμή όσο κινείται το πόδι, και στο τέλος σχηματίζει τον αστερισμό, τον ανεβάζει στον ουρανό και εμφανίζει δίπλα του τους προηγούμενους

public class PlatformController : MonoBehaviour
{
    public const int Done = 8;
    public static PlatformController Active;

    public ReachDetector reachDetector;

    [Header("Lanes")]
    public Renderer[] lanes;
    public int[] laneDirections;

    [Header("Materials")]
    public Material laneIdle;
    public Material liveFill;
    public Material doneFill;

    public Transform lightTip;

    [Header("Lines")]
    public float laneStart = 0.3f;
    public float lineWidth = 0.08f;

    [Header("Ending")]
    public float outlineSeconds = 2f;
    public float pauseSeconds = 1f;
    public float riseSeconds = 4f;
    public Transform endCamera;
    public float endCameraPitch = -8f;
    public Vector3 skyOffset = new Vector3(0f, 12f, 15f);
    public float dotSize = 0.18f;

    [Header("Ending glow")]
    public float riseGlow = 2f;
    public float peakGlow = 5f;
    public float swellSeconds = 0.8f;
    public float settleSeconds = 2.5f;
    public float lineGlowEnd = 0.3f;
    public float dotGlowEnd = 1.5f;

    [Header("Past constellations")]
    public bool showPast = true;
    public int pastCount = 6;
    public float pastScale = 0.5f;
    public float pastGlow = 0.6f;
    public Vector3[] pastOffsets =
    {
        new Vector3(-8f, 1.5f, 0f), new Vector3(8f, 1.5f, 0f),
        new Vector3(-14f, -0.5f, 0f), new Vector3(14f, -0.5f, 0f),
        new Vector3(-19f, 3f, 0f), new Vector3(19f, 3f, 0f)
    };

    public int current = 0;

    int[] directions;
    Vector3[] laneEnds;
    LineRenderer[] fills;
    LineRenderer outline;
    float[] reached;
    float liveFraction;
    float outlineTimer = -1f;
    bool lifted = false;

    int SlotOf(int direction) => System.Array.IndexOf(directions, direction);

    void Awake()
    {
        int n = lanes.Length;
        directions = new int[n];
        laneEnds = new Vector3[n];
        reached = new float[n];
        fills = new LineRenderer[n];

        for (int s = 0; s < n; s++)
        {
            directions[s] = (laneDirections != null && laneDirections.Length == n) ? laneDirections[s] : s;

            Bounds b = lanes[s].bounds;
            Vector3 toLane = b.center - transform.position;
            toLane.y = 0f;
            Vector3 dir = toLane.normalized;
            float half = Mathf.Abs(b.extents.x * dir.x) + Mathf.Abs(b.extents.z * dir.z);
            Vector3 end = transform.position + dir * (toLane.magnitude + half);
            laneEnds[s] = transform.InverseTransformPoint(end);

            fills[s] = MakeLine("Fill" + s, transform, 2, false, true);
        }

        outline = MakeLine("Outline", transform, n, true, true);
    }

    void Start()
    {
        SetCurrent(0);
    }

    void Update()
    {
        int slot = SlotOf(current);
        bool playing = Active == this && current < Done && slot >= 0;

        if (playing)
        {
            float tilt = reachDetector != null ? reachDetector.LiveTilt : 0f;
            float target = Mathf.Clamp01(tilt / ExerciseSettings.TargetFor(current));
            liveFraction = Mathf.Lerp(liveFraction, target, 12f * Time.deltaTime);
            DrawFill(slot, liveFraction, liveFill);
        }

        if (lightTip != null)
        {
            lightTip.gameObject.SetActive(playing);
            if (playing) lightTip.position = PointOnLane(slot, liveFraction) + Vector3.up * 0.05f;
        }

        if (lifted) return;

        for (int s = 0; s < fills.Length; s++)
        {
            if (s == slot && playing) continue;
            if (reached[s] > 0.001f) DrawFill(s, reached[s], doneFill);
            else fills[s].enabled = false;
        }

        DrawOutline();
    }

    public void SetCurrent(int direction)
    {
        int old = SlotOf(current);
        if (direction != current && direction != 0 && old >= 0 && reachDetector != null)
            reached[old] = Mathf.Clamp01(reachDetector.PeakTilt / ExerciseSettings.TargetFor(current));

        if (direction == 0)
        {
            for (int s = 0; s < reached.Length; s++) reached[s] = 0f;
            outlineTimer = -1f;
            lifted = false;
        }

        current = direction;
        liveFraction = 0f;

        foreach (Renderer lane in lanes)
            lane.sharedMaterial = laneIdle;

        if (current >= Done && Active == this && isActiveAndEnabled)
        {
            outlineTimer = 0f;
            StartCoroutine(Ending());
        }
    }

    IEnumerator Ending()
    {
        yield return new WaitForSeconds(outlineSeconds + pauseSeconds);

        Material lineMat = new Material(doneFill);
        Material dotMat = new Material(doneFill);
        Color lineEmission = EmissionOf(lineMat);
        Color dotEmission = EmissionOf(dotMat);
        Color lineBase = lineMat.HasProperty("_BaseColor") ? lineMat.GetColor("_BaseColor") : Color.white;

        LineRenderer ring;
        LineRenderer[] rays;
        Transform[] dots;
        GameObject star = BuildConstellation("Constellation", reached, lineMat, dotMat,
                                             lineWidth * 0.6f, lineWidth, dotSize,
                                             out ring, out rays, out dots);

        lifted = true;
        outline.enabled = false;
        foreach (LineRenderer f in fills) f.enabled = false;

        SetEmission(lineMat, lineEmission, riseGlow);
        SetEmission(dotMat, dotEmission, riseGlow);

        Vector3 startPos = star.transform.position;
        Vector3 endPos = transform.position + skyOffset;
        Quaternion endRot = Quaternion.Euler(-90f, 0f, 0f);
        float startPitch = endCamera != null ? endCamera.eulerAngles.x : 0f;
        float yaw = endCamera != null ? endCamera.eulerAngles.y : 0f;

        bool still = AccessibilitySettings.ReduceMotion;
        if (still && endCamera != null)
            endCamera.rotation = Quaternion.Euler(endCameraPitch, yaw, 0f);

        float t = 0f;
        while (t < riseSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / riseSeconds);

            star.transform.position = Vector3.Lerp(startPos, endPos, k);
            star.transform.rotation = Quaternion.Slerp(Quaternion.identity, endRot, k);

            if (endCamera != null && !still)
                endCamera.rotation = Quaternion.Euler(Mathf.LerpAngle(startPitch, endCameraPitch, k), yaw, 0f);

            yield return null;
        }

        t = 0f;
        while (t < swellSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / swellSeconds);
            float glow = Mathf.Lerp(riseGlow, peakGlow, k);
            SetEmission(lineMat, lineEmission, glow);
            SetEmission(dotMat, dotEmission, glow);
            yield return null;
        }

        Material pastLineMat = new Material(doneFill);
        Material pastDotMat = new Material(doneFill);
        Color pastLineEmission = EmissionOf(pastLineMat);
        Color pastDotEmission = EmissionOf(pastDotMat);
        if (pastLineMat.HasProperty("_BaseColor")) pastLineMat.SetColor("_BaseColor", Color.black);
        SetEmission(pastLineMat, pastLineEmission, 0f);
        SetEmission(pastDotMat, pastDotEmission, 0f);

        if (showPast)
        {
            List<float[]> past = SessionHistory.LoadPast(Mathf.Min(pastCount, pastOffsets.Length), directions);
            for (int p = 0; p < past.Count; p++)
            {
                float[] slots = new float[lanes.Length];
                for (int s = 0; s < lanes.Length; s++) slots[s] = past[p][directions[s]];

                GameObject old = BuildConstellation("Past" + p, slots, pastLineMat, pastDotMat,
                                                    lineWidth * 0.2f, lineWidth * 0.15f, dotSize * 0.8f,
                                                    out _, out _, out _);
                old.transform.position = endPos + pastOffsets[p];
                old.transform.rotation = endRot;
                old.transform.localScale = Vector3.one * pastScale;
            }
        }

        float ringWidth = ring.widthMultiplier;
        float rayWidth = rays[0].widthMultiplier;

        t = 0f;
        while (t < settleSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / settleSeconds);

            SetEmission(lineMat, lineEmission, Mathf.Lerp(peakGlow, lineGlowEnd, k));
            SetEmission(dotMat, dotEmission, Mathf.Lerp(peakGlow, dotGlowEnd, k));
            if (lineMat.HasProperty("_BaseColor"))
                lineMat.SetColor("_BaseColor", Color.Lerp(lineBase, Color.black, k));

            ring.widthMultiplier = Mathf.Lerp(ringWidth, ringWidth * 0.5f, k);
            foreach (LineRenderer r in rays)
                r.widthMultiplier = Mathf.Lerp(rayWidth, rayWidth * 0.4f, k);
            foreach (Transform d in dots)
                d.localScale = Vector3.one * Mathf.Lerp(dotSize, dotSize * 0.7f, k);

            SetEmission(pastLineMat, pastLineEmission, lineGlowEnd * pastGlow * k);
            SetEmission(pastDotMat, pastDotEmission, dotGlowEnd * pastGlow * k);

            yield return null;
        }
    }

    GameObject BuildConstellation(string name, float[] fractions, Material lineMat, Material dotMat,
                                  float ringWidth, float rayWidth, float dot,
                                  out LineRenderer ring, out LineRenderer[] rays, out Transform[] dots)
    {
        int n = lanes.Length;

        Vector3 centre = transform.position;
        centre.y = PointOnLane(0, 0f).y;

        GameObject star = new GameObject(name);
        star.transform.position = centre;

        Vector3[] tips = new Vector3[n];
        for (int s = 0; s < n; s++)
            tips[s] = PointOnLane(s, fractions[s]) - centre;

        ring = MakeLine("Outline", star.transform, n, true, false);
        ring.widthMultiplier = ringWidth;
        ring.sharedMaterial = lineMat;
        ring.SetPositions(tips);
        ring.enabled = true;

        rays = new LineRenderer[n];
        dots = new Transform[n];
        for (int s = 0; s < n; s++)
        {
            rays[s] = MakeLine("Ray" + s, star.transform, 2, false, false);
            rays[s].widthMultiplier = rayWidth;
            rays[s].sharedMaterial = lineMat;
            rays[s].SetPosition(0, Vector3.zero);
            rays[s].SetPosition(1, tips[s]);
            rays[s].enabled = true;

            GameObject d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(d.GetComponent<Collider>());
            d.name = "Dot" + s;
            d.transform.SetParent(star.transform, false);
            d.transform.localPosition = tips[s];
            d.transform.localScale = Vector3.one * dot;
            d.GetComponent<Renderer>().sharedMaterial = dotMat;
            dots[s] = d.transform;
        }

        return star;
    }

    Color EmissionOf(Material m)
    {
        Color c = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.white;
        if (c.maxColorComponent < 0.01f) c = Color.white;
        m.EnableKeyword("_EMISSION");
        return c;
    }

    void SetEmission(Material m, Color baseColor, float intensity)
    {
        m.SetColor("_EmissionColor", baseColor * intensity);
    }

    void DrawFill(int slot, float fraction, Material mat)
    {
        LineRenderer line = fills[slot];
        line.enabled = fraction > 0.01f;
        if (!line.enabled) return;

        line.sharedMaterial = mat;
        line.SetPosition(0, PointOnLane(slot, 0f));
        line.SetPosition(1, PointOnLane(slot, fraction));
    }

    void DrawOutline()
    {
        if (outlineTimer < 0f)
        {
            outline.enabled = false;
            return;
        }

        outlineTimer += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, outlineTimer / outlineSeconds);

        outline.enabled = true;
        outline.sharedMaterial = doneFill;
        outline.widthMultiplier = lineWidth * 0.6f * t;
        for (int s = 0; s < lanes.Length; s++)
            outline.SetPosition(s, PointOnLane(s, reached[s]));
    }

    LineRenderer MakeLine(string name, Transform parent, int points, bool loop, bool world)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        LineRenderer line = go.AddComponent<LineRenderer>();
        line.positionCount = points;
        line.loop = loop;
        line.useWorldSpace = world;
        line.widthMultiplier = lineWidth;
        line.numCapVertices = 4;
        line.numCornerVertices = 4;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.enabled = false;
        return line;
    }

    Vector3 PointOnLane(int slot, float fraction)
    {
        Vector3 end = transform.TransformPoint(laneEnds[slot]);
        Vector3 toEnd = end - transform.position;
        toEnd.y = 0f;

        float length = toEnd.magnitude - laneStart - 0.05f;
        Vector3 p = transform.position + toEnd.normalized * (laneStart + length * fraction);
        p.y = lanes[slot].bounds.max.y + 0.01f;
        return p;
    }
}