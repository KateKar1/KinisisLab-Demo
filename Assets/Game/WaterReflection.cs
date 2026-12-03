using UnityEngine;
using UnityEngine.Rendering.Universal;

[ExecuteAlways]
// Δημιουργεί την αντανάκλαση στην επιφάνεια του νερού: μια δεύτερη κάμερα, τοποθετημένη συμμετρικά κάτω από το νερό, αποτυπώνει τη σκηνή σε μια υφή την οποία χρησιμοποιεί ο shader του νερού.
public class WaterReflection : MonoBehaviour
{
    public Camera mainCamera;
    [Range(0.25f, 1f)] public float resolution = 0.5f;

    Camera reflectionCamera;
    RenderTexture texture;

    void OnEnable()
    {
        CreateCamera();
    }

    void OnDisable()
    {
        Cleanup();
    }

    void CreateCamera()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null || reflectionCamera != null) return;

        GameObject go = new GameObject("ReflectionCamera");
        go.hideFlags = HideFlags.HideAndDontSave;

        reflectionCamera = go.AddComponent<Camera>();
        reflectionCamera.CopyFrom(mainCamera);
        reflectionCamera.depth = mainCamera.depth - 1;
        reflectionCamera.cullingMask = mainCamera.cullingMask & ~(1 << gameObject.layer);

        var data = reflectionCamera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;
        data.renderShadows = false;

        UpdateTexture();
    }

    void UpdateTexture()
    {
        int w = Mathf.Max(64, (int)(mainCamera.pixelWidth * resolution));
        int h = Mathf.Max(64, (int)(mainCamera.pixelHeight * resolution));
        if (texture != null && texture.width == w && texture.height == h) return;

        if (texture != null)
        {
            reflectionCamera.targetTexture = null;
            texture.Release();
            SafeDestroy(texture);
        }

        texture = new RenderTexture(w, h, 16, RenderTextureFormat.DefaultHDR);
        texture.hideFlags = HideFlags.HideAndDontSave;
        reflectionCamera.targetTexture = texture;
        Shader.SetGlobalTexture("_KinisisReflectionTex", texture);
    }

    void LateUpdate()
    {
        if (reflectionCamera == null) CreateCamera();
        if (reflectionCamera == null) return;

        UpdateTexture();

        float waterHeight = transform.position.y;
        Vector3 pos = mainCamera.transform.position;
        pos.y = 2f * waterHeight - pos.y;
        Vector3 rot = mainCamera.transform.eulerAngles;

        reflectionCamera.transform.SetPositionAndRotation(pos, Quaternion.Euler(-rot.x, rot.y, -rot.z));
        reflectionCamera.fieldOfView = mainCamera.fieldOfView;
        reflectionCamera.aspect = mainCamera.aspect;
    }

    void Cleanup()
    {
        if (reflectionCamera != null)
        {
            reflectionCamera.targetTexture = null;
            SafeDestroy(reflectionCamera.gameObject);
        }
        if (texture != null)
        {
            texture.Release();
            SafeDestroy(texture);
        }
        reflectionCamera = null;
        texture = null;
    }

    void SafeDestroy(Object obj)
    {
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }
}