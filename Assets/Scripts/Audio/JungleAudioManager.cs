using UnityEngine;

namespace IndusBuilder.Audio
{
    public class JungleAudioManager : MonoBehaviour
    {
        public static JungleAudioManager Instance { get; private set; }
        [SerializeField] private AudioClip _ambientClip;
        [SerializeField] private AudioClip _creekClip;
        [SerializeField] private AudioClip _stepGrass;
        [SerializeField] private AudioClip _stepSand;
        [SerializeField] private AudioClip _stepWater;
        [SerializeField] private AudioClip _digClip;
        [SerializeField] private AudioClip _chopClip;
        [SerializeField] private AudioClip _treeFallClip;
        [SerializeField] private AudioClip _pickupClip;
        [SerializeField] private AudioClip _distantBirdClip;
        [SerializeField] private AudioClip _fireCrackleClip;
        [SerializeField] private AudioClip _toolBreakClip;
        private AudioSource _ambientSrc;
        private AudioSource _creekSrc;
        private AudioSource _sfxSrc;
        private AudioClip _damageHitClip;
        private AudioClip _heartbeatClip;
        private AudioClip _coldShiverClip;
        private AudioClip _heatGaspClip;
        private float _lastSurvivalSfxTime = -10f;
        private Transform _listenerAnchor;
        private float _masterVolume = 1f;
        private float _ambientVolume = 1f;
        private float _sfxVolume = 1f;
        public AudioClip FireCrackleClip => _fireCrackleClip;
        private void Awake()
        {
            Instance = this;
            SetupSources();
            ApplyVolumes(_masterVolume, _ambientVolume, _sfxVolume);
        }
        public void ApplyVolumes(float master, float ambient, float sfx)
        {
            _masterVolume = Mathf.Clamp01(master);
            _ambientVolume = Mathf.Clamp01(ambient);
            _sfxVolume = Mathf.Clamp01(sfx);
            AudioListener.volume = _masterVolume;
            if (_ambientSrc != null) _ambientSrc.volume = 0.24f * _ambientVolume;
            if (_creekSrc != null) _creekSrc.volume = 0.48f * _ambientVolume;
            if (_sfxSrc != null) _sfxSrc.volume = 0.72f * _sfxVolume;
        }
        public void ConfigureExtraClips(AudioClip distantBird, AudioClip fireCrackle, AudioClip toolBreak)
        {
            _distantBirdClip = distantBird;
            _fireCrackleClip = fireCrackle;
            _toolBreakClip = toolBreak;
        }
        private void Update()
        {
            if (!Application.isPlaying || _creekSrc == null) return;
            if (_listenerAnchor == null && Camera.main != null) _listenerAnchor = Camera.main.transform;
            if (_listenerAnchor != null)
            {
                float px = _listenerAnchor.position.x;
                float rz = IndusBuilder.VoxelWorld.VoxelWorldManager.EvaluateCreekCenterZ(px);
                _creekSrc.transform.position = new Vector3(px, IndusBuilder.VoxelWorld.VoxelWorldManager.WaterLevelY, rz);
            }
        }
        public void ConfigureClips(AudioClip ambient, AudioClip creek, AudioClip stepGrass, AudioClip stepSand, AudioClip stepWater, AudioClip dig, AudioClip chop, AudioClip treeFall, AudioClip pickup)
        {
            _ambientClip = ambient;
            _creekClip = creek;
            _stepGrass = stepGrass;
            _stepSand = stepSand;
            _stepWater = stepWater;
            _digClip = dig;
            _chopClip = chop;
            _treeFallClip = treeFall;
            _pickupClip = pickup;
        }
        private void SetupSources()
        {
            if (_ambientSrc == null)
            {
                _ambientSrc = gameObject.AddComponent<AudioSource>();
                _ambientSrc.loop = true;
                _ambientSrc.spatialBlend = 0f;
                _ambientSrc.volume = 0.30f;
                _ambientSrc.clip = _ambientClip;
                if (_ambientClip != null && Application.isPlaying) _ambientSrc.Play();
            }
            if (_creekSrc == null && _creekClip != null)
            {
                var cgo = new GameObject("CreekAudio");
                cgo.transform.SetParent(transform, false);
                cgo.transform.position = new Vector3(0f, 2.0f, 12.0f);
                _creekSrc = cgo.AddComponent<AudioSource>();
                _creekSrc.loop = true;
                _creekSrc.spatialBlend = 1f;
                _creekSrc.minDistance = 4f;
                _creekSrc.maxDistance = 32f;
                _creekSrc.volume = 0.55f;
                _creekSrc.clip = _creekClip;
                if (Application.isPlaying) _creekSrc.Play();
            }
            if (_sfxSrc == null)
            {
                _sfxSrc = gameObject.AddComponent<AudioSource>();
                _sfxSrc.spatialBlend = 0f;
                _sfxSrc.volume = 0.72f;
            }
            if (_damageHitClip == null) _damageHitClip = BuildDamageHitClip();
            if (_heartbeatClip == null) _heartbeatClip = BuildHeartbeatClip();
            if (_coldShiverClip == null) _coldShiverClip = BuildColdShiverClip();
            if (_heatGaspClip == null) _heatGaspClip = BuildHeatGaspClip();
        }
        public void PlayFootstep(int surfaceType)
        {
            if (_sfxSrc == null) return;
            AudioClip clip = surfaceType switch
            {
                1 => _stepSand,
                2 => _stepWater,
                _ => _stepGrass
            };
            if (clip == null) return;
            _sfxSrc.pitch = Random.Range(0.88f, 1.14f);
            _sfxSrc.PlayOneShot(clip, surfaceType == 2 ? 0.55f : 0.38f);
        }
        public void PlayDig(Vector3 pos)
        {
            if (_digClip != null) AudioSource.PlayClipAtPoint(_digClip, pos, 0.65f * _sfxVolume);
        }
        public void PlayChop(Vector3 pos)
        {
            if (_chopClip != null) AudioSource.PlayClipAtPoint(_chopClip, pos, 0.78f * _sfxVolume);
        }
        public void PlayTreeFall(Vector3 pos)
        {
            if (_treeFallClip != null) AudioSource.PlayClipAtPoint(_treeFallClip, pos, 0.85f * _sfxVolume);
        }
        public void PlayPickup()
        {
            if (_sfxSrc != null && _pickupClip != null)
            {
                _sfxSrc.pitch = Random.Range(0.95f, 1.08f);
                _sfxSrc.PlayOneShot(_pickupClip, 0.52f);
            }
        }
        public void PlayDistantBird(Vector3 pos)
        {
            if (_distantBirdClip == null) return;
            var go = new GameObject("DistantBirdCall");
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = _distantBirdClip;
            src.spatialBlend = 0.65f;
            src.minDistance = 28f;
            src.maxDistance = 160f;
            src.pitch = Random.Range(0.92f, 1.08f);
            src.volume = 0.28f * _ambientVolume;
            src.Play();
            Destroy(go, _distantBirdClip.length + 0.5f);
        }
        public void PlayToolBreak(Vector3 pos)
        {
            if (_toolBreakClip != null) AudioSource.PlayClipAtPoint(_toolBreakClip, pos, 0.85f * _sfxVolume);
            else PlayChop(pos);
        }
        public void PlayDamageHit()
        {
            if (_sfxSrc == null || _damageHitClip == null) return;
            _sfxSrc.pitch = Random.Range(0.92f, 1.08f);
            _sfxSrc.PlayOneShot(_damageHitClip, 0.90f);
        }
        public void PlayHeartbeatPulse()
        {
            if (_sfxSrc == null || _heartbeatClip == null) return;
            if (Time.unscaledTime - _lastSurvivalSfxTime < 2.0f) return;
            _lastSurvivalSfxTime = Time.unscaledTime;
            _sfxSrc.pitch = 1f;
            _sfxSrc.PlayOneShot(_heartbeatClip, 0.68f);
        }
        public void PlayColdShiver()
        {
            if (_sfxSrc == null || _coldShiverClip == null) return;
            if (Time.unscaledTime - _lastSurvivalSfxTime < 2.0f) return;
            _lastSurvivalSfxTime = Time.unscaledTime;
            _sfxSrc.pitch = Random.Range(0.94f, 1.06f);
            _sfxSrc.PlayOneShot(_coldShiverClip, 0.56f);
        }
        public void PlayHeatGasp()
        {
            if (_sfxSrc == null || _heatGaspClip == null) return;
            if (Time.unscaledTime - _lastSurvivalSfxTime < 2.0f) return;
            _lastSurvivalSfxTime = Time.unscaledTime;
            _sfxSrc.pitch = Random.Range(0.95f, 1.05f);
            _sfxSrc.PlayOneShot(_heatGaspClip, 0.58f);
        }
        private static AudioClip BuildDamageHitClip()
        {
            int sr = 22050;
            int n = Mathf.RoundToInt(sr * 0.22f);
            float[] data = new float[n];
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)n;
                float freq = Mathf.Lerp(110f, 44f, u);
                phase += Mathf.PI * 2f * freq / sr;
                float env = Mathf.Exp(-t * 18f);
                float noise = (Mathf.PerlinNoise(i * 0.37f, 1.7f) * 2f - 1f);
                lp = Mathf.Lerp(lp, noise, 0.18f);
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.78f + lp * 0.45f) * env, -1f, 1f);
            }
            var clip = AudioClip.Create("DamageHitSfx", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
        private static AudioClip BuildHeartbeatClip()
        {
            int sr = 22050;
            int n = Mathf.RoundToInt(sr * 0.42f);
            float[] data = new float[n];
            float p1 = 0f;
            float p2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float s = 0f;
                if (t < 0.16f)
                {
                    p1 += Mathf.PI * 2f * 62f / sr;
                    float e = Mathf.Sin(Mathf.Clamp01(t / 0.03f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 22f);
                    s += Mathf.Sin(p1) * e * 0.9f;
                }
                if (t >= 0.18f && t < 0.38f)
                {
                    float t2 = t - 0.18f;
                    p2 += Mathf.PI * 2f * 50f / sr;
                    float e = Mathf.Sin(Mathf.Clamp01(t2 / 0.03f) * Mathf.PI * 0.5f) * Mathf.Exp(-t2 * 24f);
                    s += Mathf.Sin(p2) * e * 0.65f;
                }
                data[i] = Mathf.Clamp(s, -1f, 1f);
            }
            var clip = AudioClip.Create("HeartbeatSfx", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
        private static AudioClip BuildColdShiverClip()
        {
            int sr = 22050;
            int n = Mathf.RoundToInt(sr * 0.36f);
            float[] data = new float[n];
            float lp = 0f;
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = Mathf.Sin(u * Mathf.PI) * (0.65f + 0.35f * Mathf.Sin(u * Mathf.PI * 10f));
                float raw = Mathf.PerlinNoise(i * 0.61f, 3.1f) * 2f - 1f;
                lp = Mathf.Lerp(lp, raw, 0.32f);
                float bp = lp - prev * 0.5f;
                prev = lp;
                data[i] = Mathf.Clamp(bp * env * 0.85f, -1f, 1f);
            }
            var clip = AudioClip.Create("ColdShiverSfx", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
        private static AudioClip BuildHeatGaspClip()
        {
            int sr = 22050;
            int n = Mathf.RoundToInt(sr * 0.26f);
            float[] data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 2.1f);
                float raw = Mathf.PerlinNoise(i * 0.29f, 7.3f) * 2f - 1f;
                lp = Mathf.Lerp(lp, raw, 0.16f);
                data[i] = Mathf.Clamp(lp * env * 1.1f, -1f, 1f);
            }
            var clip = AudioClip.Create("HeatGaspSfx", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}