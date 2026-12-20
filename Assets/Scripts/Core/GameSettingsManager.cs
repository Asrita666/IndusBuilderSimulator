using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using IndusBuilder.Audio;
using IndusBuilder.Building;
using IndusBuilder.Player;
using IndusBuilder.UI;
using IndusBuilder.VoxelWorld;
using IndusBuilder.World;

namespace IndusBuilder.Core
{
    public class GameSettingsManager : MonoBehaviour
    {
        private const string Prefix = "IndusSet_";
        public static GameSettingsManager Instance { get; private set; }
        private static readonly int[] FpsValues = { 60, 90, 120, -1 };
        private static readonly float[] VrSnapAngles = { 30f, 45f, 60f };
        private static readonly int[] SkylineSectors = { 5, 7, 8, 9, 10, 12 };
        private static readonly float[] SkirtHalfSizes = { 480f, 600f, 720f, 840f, 960f, 1150f };
        private static readonly float[] FogStarts = { 100f, 130f, 160f, 185f, 215f, 265f };
        private static readonly float[] FogEnds = { 500f, 650f, 800f, 940f, 1100f, 1360f };
        private static readonly int[] MsaaSamples = { 1, 2, 4 };
        private static readonly float[] ShadowDistLevels = { 60f, 110f, 160f, 220f };
        private static readonly float[] VegDensityLevels = { 0.65f, 1.0f, 1.35f };
        public static int GetViewDistanceMeters(int viewDistance)
        {
            int idx = Mathf.Clamp(viewDistance - 3, 0, SkylineSectors.Length - 1);
            return SkylineSectors[idx] * 32;
        }
        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        public int WindowMode { get; set; }
        public int ResolutionIndex { get; set; }
        public bool VSync { get; set; }
        public int TargetFpsIndex { get; set; }
        public int GraphicsPreset { get; set; }
        public int TextureQuality { get; set; }
        public int MsaaIndex { get; set; }
        public int ShadowDistanceLevel { get; set; }
        public int VegetationDensity { get; set; }
        public bool BloomEnabled { get; set; }
        public bool VignetteEnabled { get; set; }
        public float ExposureBias { get; set; }
        public int ViewDistance { get; set; }
        public int GrassQuality { get; set; }
        public int ShadowQuality { get; set; }
        public bool PostProcessing { get; set; }
        public float Fov { get; set; }
        public float MasterVolume { get; set; }
        public float AmbientVolume { get; set; }
        public float SfxVolume { get; set; }
        public float MouseSensitivity { get; set; }
        public bool InvertY { get; set; }
        public float HeadBob { get; set; }
        public int VrSnapAngleIndex { get; set; }
        public bool ShowTopHints { get; set; }
        public int CrosshairMode { get; set; }
        public float PreviewAlpha { get; set; }
        public static GameSettingsManager EnsureExists()
        {
            if (Instance != null) return Instance;
            Instance = Object.FindAnyObjectByType<GameSettingsManager>();
            if (Instance != null) return Instance;
            var go = new GameObject("GameSettingsManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameSettingsManager>();
            return Instance;
        }
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildResolutionList();
            Load();
        }
        public List<Vector2Int> GetAvailableResolutions()
        {
            if (_resolutions.Count == 0) BuildResolutionList();
            return _resolutions;
        }
        private void BuildResolutionList()
        {
            _resolutions.Clear();
            var seen = new HashSet<long>();
            var all = Screen.resolutions;
            for (int i = 0; i < all.Length; i++)
            {
                int w = all[i].width;
                int h = all[i].height;
                if (w < 1024 || h < 600) continue;
                long key = ((long)w << 32) | (uint)h;
                if (seen.Add(key)) _resolutions.Add(new Vector2Int(w, h));
            }
            if (_resolutions.Count == 0)
            {
                _resolutions.Add(new Vector2Int(1280, 720));
                _resolutions.Add(new Vector2Int(1920, 1080));
            }
            _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        }
        public string GetResolutionLabel()
        {
            var list = GetAvailableResolutions();
            int idx = Mathf.Clamp(ResolutionIndex, 0, list.Count - 1);
            return $"{list[idx].x}x{list[idx].y}";
        }
        public void ResetDefaults(bool applyAndSave = true)
        {
            WindowMode = 1;
            var list = GetAvailableResolutions();
            ResolutionIndex = Mathf.Max(0, list.Count - 1);
            VSync = false;
            TargetFpsIndex = 1;
            GraphicsPreset = 2;
            TextureQuality = 2;
            MsaaIndex = 1;
            ShadowDistanceLevel = 2;
            VegetationDensity = 1;
            BloomEnabled = true;
            VignetteEnabled = true;
            ExposureBias = 0f;
            ViewDistance = 7;
            GrassQuality = 2;
            ShadowQuality = 2;
            PostProcessing = true;
            Fov = 74f;
            MasterVolume = 0.85f;
            AmbientVolume = 0.80f;
            SfxVolume = 0.90f;
            MouseSensitivity = 0.14f;
            InvertY = false;
            HeadBob = 1.0f;
            VrSnapAngleIndex = 0;
            ShowTopHints = false;
            CrosshairMode = 0;
            PreviewAlpha = 0.18f;
            if (applyAndSave)
            {
                ApplyAll();
                Save();
            }
        }
        public void Load()
        {
            ResetDefaults(false);
            if (!PlayerPrefs.HasKey(Prefix + "Saved")) return;
            WindowMode = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "WindowMode", WindowMode), 0, 2);
            var list = GetAvailableResolutions();
            ResolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "ResIdx", ResolutionIndex), 0, list.Count - 1);
            VSync = PlayerPrefs.GetInt(Prefix + "VSync", VSync ? 1 : 0) != 0;
            TargetFpsIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "FpsIdx", TargetFpsIndex), 0, FpsValues.Length - 1);
            ViewDistance = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "ViewDist", ViewDistance), 3, 8);
            if (!PlayerPrefs.HasKey(Prefix + "ViewDistV2") && ViewDistance == 6) ViewDistance = 7;
            GraphicsPreset = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "GfxPreset", GraphicsPreset), 0, 3);
            TextureQuality = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "TexQ", TextureQuality), 0, 2);
            MsaaIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Msaa", MsaaIndex), 0, 2);
            ShadowDistanceLevel = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "ShDist", ShadowDistanceLevel), 0, 3);
            VegetationDensity = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "VegDen", VegetationDensity), 0, 2);
            BloomEnabled = PlayerPrefs.GetInt(Prefix + "Bloom", BloomEnabled ? 1 : 0) != 0;
            VignetteEnabled = PlayerPrefs.GetInt(Prefix + "Vignette", VignetteEnabled ? 1 : 0) != 0;
            ExposureBias = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Exposure", ExposureBias), -1f, 1f);
            GrassQuality = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "GrassQ", GrassQuality), 0, 3);
            ShadowQuality = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "ShadowQ", ShadowQuality), 0, 2);
            PostProcessing = PlayerPrefs.GetInt(Prefix + "PostFx", PostProcessing ? 1 : 0) != 0;
            Fov = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Fov", Fov), 65f, 105f);
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "VolMaster", MasterVolume));
            AmbientVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "VolAmb", AmbientVolume));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "VolSfx", SfxVolume));
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "MouseSens", MouseSensitivity), 0.04f, 0.35f);
            InvertY = PlayerPrefs.GetInt(Prefix + "InvertY", InvertY ? 1 : 0) != 0;
            HeadBob = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "HeadBob", HeadBob));
            VrSnapAngleIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "VrSnapIdx", VrSnapAngleIndex), 0, VrSnapAngles.Length - 1);
            ShowTopHints = PlayerPrefs.GetInt(Prefix + "TopHints", ShowTopHints ? 1 : 0) != 0;
            CrosshairMode = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Crosshair", CrosshairMode), 0, 2);
            PreviewAlpha = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "PrevAlpha", PreviewAlpha), 0.10f, 0.35f);
        }
        public void Save()
        {
            PlayerPrefs.SetInt(Prefix + "Saved", 1);
            PlayerPrefs.SetInt(Prefix + "WindowMode", WindowMode);
            PlayerPrefs.SetInt(Prefix + "ResIdx", ResolutionIndex);
            PlayerPrefs.SetInt(Prefix + "VSync", VSync ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "FpsIdx", TargetFpsIndex);
            PlayerPrefs.SetInt(Prefix + "ViewDist", ViewDistance);
            PlayerPrefs.SetInt(Prefix + "ViewDistV2", 1);
            PlayerPrefs.SetInt(Prefix + "GfxPreset", GraphicsPreset);
            PlayerPrefs.SetInt(Prefix + "TexQ", TextureQuality);
            PlayerPrefs.SetInt(Prefix + "Msaa", MsaaIndex);
            PlayerPrefs.SetInt(Prefix + "ShDist", ShadowDistanceLevel);
            PlayerPrefs.SetInt(Prefix + "VegDen", VegetationDensity);
            PlayerPrefs.SetInt(Prefix + "Bloom", BloomEnabled ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Vignette", VignetteEnabled ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "Exposure", ExposureBias);
            PlayerPrefs.SetInt(Prefix + "GrassQ", GrassQuality);
            PlayerPrefs.SetInt(Prefix + "ShadowQ", ShadowQuality);
            PlayerPrefs.SetInt(Prefix + "PostFx", PostProcessing ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "Fov", Fov);
            PlayerPrefs.SetFloat(Prefix + "VolMaster", MasterVolume);
            PlayerPrefs.SetFloat(Prefix + "VolAmb", AmbientVolume);
            PlayerPrefs.SetFloat(Prefix + "VolSfx", SfxVolume);
            PlayerPrefs.SetFloat(Prefix + "MouseSens", MouseSensitivity);
            PlayerPrefs.SetInt(Prefix + "InvertY", InvertY ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "HeadBob", HeadBob);
            PlayerPrefs.SetInt(Prefix + "VrSnapIdx", VrSnapAngleIndex);
            PlayerPrefs.SetInt(Prefix + "TopHints", ShowTopHints ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Crosshair", CrosshairMode);
            PlayerPrefs.SetFloat(Prefix + "PrevAlpha", PreviewAlpha);
            PlayerPrefs.Save();
        }
        public void ApplyAll()
        {
            ApplyGraphics();
            ApplyAudio();
            ApplyControls();
            ApplyInterface();
        }
        public void ApplyPreset(int preset)
        {
            GraphicsPreset = Mathf.Clamp(preset, 0, 3);
            if (GraphicsPreset == 0)
            {
                TextureQuality = 0; MsaaIndex = 0; ShadowQuality = 0; ShadowDistanceLevel = 0;
                GrassQuality = 0; VegetationDensity = 0; ViewDistance = 4; BloomEnabled = false; VignetteEnabled = false;
            }
            else if (GraphicsPreset == 1)
            {
                TextureQuality = 1; MsaaIndex = 0; ShadowQuality = 1; ShadowDistanceLevel = 1;
                GrassQuality = 1; VegetationDensity = 0; ViewDistance = 5; BloomEnabled = true; VignetteEnabled = false;
            }
            else if (GraphicsPreset == 2)
            {
                TextureQuality = 2; MsaaIndex = 1; ShadowQuality = 2; ShadowDistanceLevel = 2;
                GrassQuality = 2; VegetationDensity = 1; ViewDistance = 7; BloomEnabled = true; VignetteEnabled = true;
            }
            else
            {
                TextureQuality = 2; MsaaIndex = 2; ShadowQuality = 2; ShadowDistanceLevel = 3;
                GrassQuality = 3; VegetationDensity = 2; ViewDistance = 8; BloomEnabled = true; VignetteEnabled = true;
            }
            ApplyGraphics();
        }
        public void ApplyGraphics()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            int fpsIdx = Mathf.Clamp(TargetFpsIndex, 0, FpsValues.Length - 1);
            Application.targetFrameRate = FpsValues[fpsIdx];
            QualitySettings.globalTextureMipmapLimit = Mathf.Clamp(2 - TextureQuality, 0, 2);
            QualitySettings.shadows = ShadowQuality == 0 ? ShadowQualityEnum(0) : (ShadowQuality == 1 ? ShadowQualityEnum(1) : ShadowQualityEnum(2));
            float shadowDist = ShadowQuality == 0 ? 0f : ShadowDistLevels[Mathf.Clamp(ShadowDistanceLevel, 0, ShadowDistLevels.Length - 1)];
            QualitySettings.shadowDistance = shadowDist;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = shadowDist;
                urp.msaaSampleCount = MsaaSamples[Mathf.Clamp(MsaaIndex, 0, MsaaSamples.Length - 1)];
            }
            if (!Application.isEditor)
            {
                var list = GetAvailableResolutions();
                var res = list[Mathf.Clamp(ResolutionIndex, 0, list.Count - 1)];
                FullScreenMode mode = WindowMode switch
                {
                    0 => FullScreenMode.ExclusiveFullScreen,
                    1 => FullScreenMode.FullScreenWindow,
                    _ => FullScreenMode.Windowed
                };
                Screen.SetResolution(res.x, res.y, mode);
            }
            var vols = Object.FindObjectsByType<Volume>();
            for (int i = 0; i < vols.Length; i++)
            {
                if (vols[i] == null) continue;
                vols[i].enabled = PostProcessing;
                var prof = vols[i].sharedProfile;
                if (prof == null) continue;
                if (prof.TryGet<Tonemapping>(out var tm) && tm != null) tm.active = PostProcessing;
                if (prof.TryGet<Bloom>(out var bl) && bl != null) bl.active = PostProcessing && BloomEnabled;
                if (prof.TryGet<Vignette>(out var vg) && vg != null) vg.active = PostProcessing && VignetteEnabled;
                if (prof.TryGet<WhiteBalance>(out var wb) && wb != null) wb.active = PostProcessing;
                if (prof.TryGet<ShadowsMidtonesHighlights>(out var smh) && smh != null) smh.active = PostProcessing;
                if (prof.TryGet<ColorAdjustments>(out var ca) && ca != null)
                {
                    ca.active = PostProcessing;
                    ca.postExposure.overrideState = true;
                    ca.postExposure.value = 0.10f + ExposureBias;
                }
            }
            int vdIdx = Mathf.Clamp(ViewDistance - 3, 0, SkylineSectors.Length - 1);
            var voxel = Object.FindAnyObjectByType<VoxelWorldManager>();
            if (voxel != null) voxel.SetViewDistanceProfile(ViewDistance, SkirtHalfSizes[vdIdx]);
            var spawner = Object.FindAnyObjectByType<ProceduralVegetationSpawner>();
            if (spawner != null)
            {
                spawner.SetSkylineRadius(SkylineSectors[vdIdx]);
                spawner.SetDensityScale(VegDensityLevels[Mathf.Clamp(VegetationDensity, 0, VegDensityLevels.Length - 1)]);
            }
            var atmo = Object.FindAnyObjectByType<DayNightAtmosphere>();
            if (atmo != null) atmo.SetFogDistances(FogStarts[vdIdx], FogEnds[vdIdx]);
            var cams = Object.FindObjectsByType<Camera>();
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] == null) continue;
                if (cams[i].farClipPlane >= 100f) cams[i].farClipPlane = 2400f;
                if (cams[i].targetTexture == null)
                {
                    cams[i].allowHDR = true;
                    var uacd = cams[i].GetComponent<UniversalAdditionalCameraData>();
                    if (uacd != null) uacd.renderPostProcessing = PostProcessing;
                }
            }
            var grass = Object.FindAnyObjectByType<GrassFieldRenderer>();
            if (grass != null) grass.SetQuality(GrassQuality);
            ApplyControls();
        }
        private static UnityEngine.ShadowQuality ShadowQualityEnum(int level)
        {
            return level switch
            {
                0 => UnityEngine.ShadowQuality.Disable,
                1 => UnityEngine.ShadowQuality.HardOnly,
                _ => UnityEngine.ShadowQuality.All
            };
        }
        public void ApplyAudio()
        {
            AudioListener.volume = Mathf.Clamp01(MasterVolume);
            var am = JungleAudioManager.Instance != null ? JungleAudioManager.Instance : Object.FindAnyObjectByType<JungleAudioManager>();
            if (am != null) am.ApplyVolumes(MasterVolume, AmbientVolume, SfxVolume);
        }
        public void ApplyControls()
        {
            var dpc = Object.FindAnyObjectByType<DesktopPlayerController>();
            if (dpc != null) dpc.ApplyControlSettings(MouseSensitivity, InvertY, HeadBob, Fov);
            var vr = Object.FindAnyObjectByType<VRPlayerController>();
            if (vr != null) vr.SetSnapTurnAngle(VrSnapAngles[Mathf.Clamp(VrSnapAngleIndex, 0, VrSnapAngles.Length - 1)]);
        }
        public void ApplyInterface()
        {
            var hud = Object.FindAnyObjectByType<RustHudController>();
            if (hud != null) hud.ApplyHudSettings(ShowTopHints, CrosshairMode);
            var bsys = Object.FindAnyObjectByType<BuildingPlacementSystem>();
            if (bsys != null) bsys.SetPreviewAlpha(PreviewAlpha);
        }
    }
}
