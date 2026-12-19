using UnityEngine;

namespace IndusBuilder.World
{
    [ExecuteAlways]
    public class DayNightAtmosphere : MonoBehaviour
    {
        [SerializeField] private Light _sunLight;
        [SerializeField] private Material _skyboxMaterial;
        [SerializeField, Range(0f, 24f)] private float _timeOfDay = 10.5f;
        [SerializeField] private float _dayLengthSeconds = 900f;
        [SerializeField] private bool _advanceTime = true;
        [SerializeField] private float _fogStartDistance = 210f;
        [SerializeField] private float _fogEndDistance = 1080f;
        private bool _isPaused;
        public float TimeOfDay => _timeOfDay;
        public void SetFogDistances(float startDist, float endDist)
        {
            _fogStartDistance = Mathf.Max(60f, startDist);
            _fogEndDistance = Mathf.Max(_fogStartDistance + 150f, endDist);
            ApplyAtmosphere();
        }
        public void SetPaused(bool paused)
        {
            _isPaused = paused;
        }
        public void SetTimeConfig(float startHour, bool advanceTime)
        {
            _timeOfDay = Mathf.Repeat(startHour, 24f);
            _advanceTime = advanceTime;
            ApplyAtmosphere();
        }
        public void Configure(Light sunLight, Material skyboxMaterial, float startHour = 10.5f)
        {
            _sunLight = sunLight;
            _skyboxMaterial = skyboxMaterial;
            _timeOfDay = startHour;
            ApplyAtmosphere();
        }
        private void OnEnable()
        {
            ApplyAtmosphere();
        }
        private void Update()
        {
            if (Application.isPlaying && !_isPaused && _advanceTime && _dayLengthSeconds > 10f)
            {
                _timeOfDay = (_timeOfDay + (Time.deltaTime / _dayLengthSeconds) * 24f) % 24f;
            }
            ApplyAtmosphere();
        }
        public void ApplyAtmosphere()
        {
            float t = Mathf.Clamp01((_timeOfDay - 6f) / 12f);
            float elevation = Mathf.Sin(t * Mathf.PI) * 62f + 4f;
            float azimuth = Mathf.Lerp(-68f, 68f, t) + 18f;
            if (_sunLight != null)
            {
                _sunLight.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);
                float sunFactor = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI));
                _sunLight.color = Color.Lerp(new Color(1.0f, 0.72f, 0.45f), new Color(1.0f, 0.96f, 0.88f), Mathf.SmoothStep(0f, 1f, sunFactor * 1.4f));
                _sunLight.intensity = Mathf.Lerp(0.85f, 2.35f, sunFactor);
            }
            if (_skyboxMaterial != null)
            {
                RenderSettings.skybox = _skyboxMaterial;
                float rot = (24f + _timeOfDay * 0.6f) % 360f;
                if (_skyboxMaterial.HasProperty("_Rotation")) _skyboxMaterial.SetFloat("_Rotation", rot);
                if (_skyboxMaterial.HasProperty("_Exposure")) _skyboxMaterial.SetFloat("_Exposure", Mathf.Lerp(0.82f, 1.12f, Mathf.Clamp01(Mathf.Sin(t * Mathf.PI))));
            }
            float fogSun = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI));
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = Mathf.Lerp(0.75f, 1.05f, fogSun);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = _fogStartDistance;
            RenderSettings.fogEndDistance = _fogEndDistance;
            RenderSettings.fogColor = Color.Lerp(new Color(0.66f, 0.70f, 0.74f), new Color(0.73f, 0.81f, 0.87f), fogSun);
        }
    }
}