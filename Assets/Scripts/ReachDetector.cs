using UnityEngine;
using System;

// Κάνει τη βαθμονόμηση, υπολογίζει την κλίση της κνήμης και αναγνωρίζει τις έγκυρες κινήσεις, στέλνοντας το σκορ κάθε κίνησης στο παιχνίδι 
public class ReachDetector : MonoBehaviour
{
    public MicrobitInput microbit;
    public bool useKeyboard = false;

    public float startDegrees = 10f;
    public float endDegrees = 7f;
    public float minValidDegrees = 15f;
    public float minReachSeconds = 0.3f;
    public float restSeconds = 0.5f;

    public float calibrationSeconds = 4f;

    public float keyboardDegreesPerSecond = 40f;
    public float keyboardMaxDegrees = 60f;

    public event Action<float, float> OnReachCompleted;
    public event Action OnReachDiscarded;
    public event Action<float> OnCalibrationProgress;

    private Vector3 verticalReference = Vector3.zero;
    private bool calibrated = false;
    private float calibrationTimer = 0f;
    private Vector3 calibrationSum = Vector3.zero;
    private int calibrationSamples = 0;

    private bool reaching = false;
    private bool resting = false;
    private float peakDegrees = 0f;
    private float reachTimer = 0f;
    private float restTimer = 0f;
    private float liveTilt = 0f;

    private float keyboardDegrees = 0f;

    public bool IsCalibrated => calibrated;
    public bool UsingSensor => !useKeyboard && microbit != null && microbit.Connected;

    public float CurrentTilt => UsingSensor && calibrated
        ? Vector3.Angle(microbit.Acceleration, verticalReference) : 0f;

    public float LiveTilt => liveTilt;
    public float PeakTilt => peakDegrees;

    void Update()
    {
        if (!UsingSensor)
        {
            KeyboardMode();
            return;
        }

        if (!calibrated)
        {
            Calibrate();
            return;
        }

        TrackReach(CurrentTilt);
    }

    void KeyboardMode()
    {
        if (Input.GetKey(KeyCode.Space))
            keyboardDegrees = Mathf.Min(keyboardDegrees + keyboardDegreesPerSecond * Time.deltaTime, keyboardMaxDegrees);
        else
            keyboardDegrees = Mathf.Max(keyboardDegrees - keyboardDegreesPerSecond * 2f * Time.deltaTime, 0f);

        TrackReach(keyboardDegrees);
    }

    void Calibrate()
    {
        if (microbit.Acceleration == Vector3.zero) return;

        calibrationTimer += Time.deltaTime;
        calibrationSum += microbit.Acceleration;
        calibrationSamples++;

        OnCalibrationProgress?.Invoke(Mathf.Clamp01(calibrationTimer / calibrationSeconds));

        if (calibrationTimer >= calibrationSeconds)
        {
            verticalReference = calibrationSum / calibrationSamples;
            calibrated = true;
        }
    }

    public void RestartCalibration()
    {
        calibrated = false;
        calibrationTimer = 0f;
        calibrationSum = Vector3.zero;
        calibrationSamples = 0;
        reaching = false;
        resting = false;
        peakDegrees = 0f;
        restTimer = 0f;
    }

    void TrackReach(float tilt)
    {
        liveTilt = tilt;

        if (!reaching)
        {
            if (tilt >= startDegrees)
            {
                reaching = true;
                resting = false;
                peakDegrees = tilt;
                reachTimer = 0f;
                restTimer = 0f;
            }
            return;
        }

        reachTimer += Time.deltaTime;
        if (tilt > peakDegrees) peakDegrees = tilt;

        if (!resting)
        {
            if (tilt > endDegrees) return;
            resting = true;
            restTimer = 0f;
        }

        if (tilt >= startDegrees)
        {
            resting = false;
            return;
        }

        restTimer += Time.deltaTime;
        if (restTimer < restSeconds) return;

        reaching = false;
        resting = false;

        if (peakDegrees >= minValidDegrees && reachTimer - restTimer >= minReachSeconds)
        {
            float score = Mathf.Sin(peakDegrees * Mathf.Deg2Rad) * 100f;
            Debug.Log($"REACH: {peakDegrees:F0}° → score {score:F0}%");
            OnReachCompleted?.Invoke(score, peakDegrees);
        }
        else
        {
            OnReachDiscarded?.Invoke();
        }

        peakDegrees = 0f;
        restTimer = 0f;
    }
}