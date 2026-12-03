using UnityEngine;
using System;
using System.IO;

// Βοηθητικό εργαλείο: με το πλήκτρο F12 αποθηκεύει στιγμιότυπο της οθόνης στον φάκελο Screenshots. Χρησιμοποιήθηκε για τις εικόνες της αναφοράς.
public class ScreenshotKey : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject("ScreenshotKey");
        DontDestroyOnLoad(go);
        go.AddComponent<ScreenshotKey>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F12))
        {
            string dir = Path.Combine(Application.dataPath, "..", "Screenshots");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "shot_" + DateTime.Now.ToString("HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log("Screenshot saved: " + file);
        }
    }
}