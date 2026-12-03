using UnityEngine;

// Παίζει τον ήχο του περιβάλλοντος (ήρεμο νερό) και τους ήχους του παιχνιδιού: ένα απαλό σήμα σε κάθε έγκυρη κίνηση και έναν ήχο όταν ο αστερισμός ανεβαίνει στον ουρανό
public class GameAudio : MonoBehaviour
{
    public ReachDetector reachDetector;

    public AudioClip ambience;
    public AudioClip moveDone;
    public AudioClip ending;

    [Range(0f, 1f)] public float ambienceVolume = 0.35f;
    [Range(0f, 1f)] public float effectsVolume = 0.7f;

    AudioSource loop;
    AudioSource effects;
    bool endingPlayed;

    void Awake()
    {
        loop = gameObject.AddComponent<AudioSource>();
        loop.loop = true;
        loop.playOnAwake = false;
        loop.volume = 0f;

        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
    }

    void OnEnable()
    {
        if (reachDetector != null) reachDetector.OnReachCompleted += OnReach;
    }

    void OnDisable()
    {
        if (reachDetector != null) reachDetector.OnReachCompleted -= OnReach;
    }

    void Start()
    {
        AccessibilitySettings.ApplySound();
        if (ambience != null)
        {
            loop.clip = ambience;
            loop.Play();
        }
    }

    void Update()
    {
        loop.volume = Mathf.MoveTowards(loop.volume, ambienceVolume, Time.unscaledDeltaTime * 0.2f);

        PlatformController p = PlatformController.Active;
        if (!endingPlayed && p != null && p.current >= PlatformController.Done)
        {
            endingPlayed = true;
            Play(ending);
        }
    }

    void OnReach(float score, float degrees)
    {
        if (PlatformController.Active == null) return;
        Play(moveDone);
    }

    public void Play(AudioClip clip)
    {
        if (clip != null) effects.PlayOneShot(clip, effectsVolume);
    }
}