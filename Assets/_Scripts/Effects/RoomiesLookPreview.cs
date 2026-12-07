using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>EffectsDemo 用。本編アセットを変更せず、朝／夜の仕上げを共有する。</summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Volume))]
public sealed class RoomiesLookPreview : MonoBehaviour
{
    public enum TimeOfDay { [InspectorName("朝")] Morning, [InspectorName("夜")] Night }
    [System.Serializable]
    public struct Look
    {
        public VolumeProfile profile;
        public Material skybox;
        public Color sunColor, fogColor;
        public float sunIntensity, ambientIntensity, reflectionIntensity;
    }

    [SerializeField, InspectorName("時間帯")] private TimeOfDay timeOfDay;
    [SerializeField, InspectorName("太陽を合わせる")] private bool applySun = true;
    [SerializeField, InspectorName("環境光・空を合わせる")] private bool applyEnvironment = true;
    [SerializeField, InspectorName("フォグを合わせる")] private bool applyFog = true;
    [SerializeField] private Light previewSun;
    [SerializeField] private Look morning, night;
    [SerializeField] private Quaternion sunRotation = Quaternion.Euler(50, -30, 0);
    [SerializeField] private bool fogEnabled = true;
    [SerializeField] private FogMode fogMode = FogMode.Linear;
    [SerializeField] private float fogDensity = .01f, fogStart = 80, fogEnd = 700;

    private bool pending = true, sunApplied, environmentApplied, fogApplied;
    private Look original;
    private Quaternion originalRotation;
    private Light originalSun;
    private bool originalLightEnabled, originalFog;
    private AmbientMode originalAmbientMode;
    private FogMode originalFogMode;
    private float originalDensity, originalStart, originalEnd;
    private Volume targetVolume;

    private void OnEnable() { pending = true; }
    // OnValidate can run off the main thread; defer Unity API calls to Update.
    private void OnValidate() { pending = true; }
    private void Update() { if (pending) Apply(); }

    public void Configure(Look morningLook, Look nightLook, Light sun, Quaternion rotation,
        bool fog, FogMode mode, float density, float start, float end)
    {
        morning = morningLook; night = nightLook; previewSun = sun; sunRotation = rotation;
        fogEnabled = fog; fogMode = mode; fogDensity = density; fogStart = start; fogEnd = end;
        pending = true;
    }

    [ContextMenu("選んだ時間帯を反映")]
    public void Apply()
    {
        if (!isActiveAndEnabled || !gameObject.scene.IsValid() ||
            gameObject.scene != SceneManager.GetActiveScene()) return;
        pending = false;
        var look = timeOfDay == TimeOfDay.Morning ? morning : night;
        if (targetVolume == null) targetVolume = GetComponent<Volume>();
        if (look.profile != null)
        {
            targetVolume.isGlobal = true;
            targetVolume.weight = 1;
            targetVolume.sharedProfile = look.profile;
        }
        if (applySun && previewSun != null)
        {
            if (!sunApplied)
            {
                original.sunColor = previewSun.color; original.sunIntensity = previewSun.intensity;
                originalRotation = previewSun.transform.rotation; originalLightEnabled = previewSun.enabled;
                originalSun = RenderSettings.sun; sunApplied = true;
            }
            previewSun.enabled = true;
            previewSun.color = look.sunColor; previewSun.intensity = look.sunIntensity;
            previewSun.transform.rotation = sunRotation; RenderSettings.sun = previewSun;
        }
        else RestoreSun();
        if (applyEnvironment)
        {
            if (!environmentApplied)
            {
                original.skybox = RenderSettings.skybox; originalAmbientMode = RenderSettings.ambientMode;
                original.ambientIntensity = RenderSettings.ambientIntensity;
                original.reflectionIntensity = RenderSettings.reflectionIntensity; environmentApplied = true;
            }
            RenderSettings.skybox = look.skybox; RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = look.ambientIntensity;
            RenderSettings.reflectionIntensity = look.reflectionIntensity;
            DynamicGI.UpdateEnvironment();
        }
        else RestoreEnvironment();
        if (applyFog)
        {
            if (!fogApplied)
            {
                originalFog = RenderSettings.fog; original.fogColor = RenderSettings.fogColor;
                originalFogMode = RenderSettings.fogMode; originalDensity = RenderSettings.fogDensity;
                originalStart = RenderSettings.fogStartDistance; originalEnd = RenderSettings.fogEndDistance;
                fogApplied = true;
            }
            RenderSettings.fog = fogEnabled; RenderSettings.fogColor = look.fogColor;
            RenderSettings.fogMode = fogMode; RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
        }
        else RestoreFog();
    }

    private void RestoreSun()
    {
        if (!sunApplied) return;
        if (previewSun != null)
        {
            previewSun.color = original.sunColor; previewSun.intensity = original.sunIntensity;
            previewSun.transform.rotation = originalRotation; previewSun.enabled = originalLightEnabled;
        }
        RenderSettings.sun = originalSun; sunApplied = false;
    }
    private void RestoreEnvironment()
    {
        if (!environmentApplied) return;
        RenderSettings.skybox = original.skybox; RenderSettings.ambientMode = originalAmbientMode;
        RenderSettings.ambientIntensity = original.ambientIntensity;
        RenderSettings.reflectionIntensity = original.reflectionIntensity;
        environmentApplied = false; DynamicGI.UpdateEnvironment();
    }
    private void RestoreFog()
    {
        if (!fogApplied) return;
        RenderSettings.fog = originalFog; RenderSettings.fogColor = original.fogColor;
        RenderSettings.fogMode = originalFogMode; RenderSettings.fogDensity = originalDensity;
        RenderSettings.fogStartDistance = originalStart; RenderSettings.fogEndDistance = originalEnd;
        fogApplied = false;
    }
    private void OnDisable()
    {
        RestoreSun();
        if (gameObject.scene == SceneManager.GetActiveScene()) { RestoreEnvironment(); RestoreFog(); }
    }
}
