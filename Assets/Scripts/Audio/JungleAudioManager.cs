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
    }
}