using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Audio;

namespace IndusBuilder.World
{
    public class SkyBirdFlockController : MonoBehaviour
    {
        private sealed class BirdAgent
        {
            public Transform Root;
            public Transform WingL;
            public Transform WingR;
            public float OrbitRadius;
            public float Altitude;
            public float Angle;
            public float AngularSpeed;
            public float Phase;
            public float BobAmp;
            public float FlapTimer;
            public float FlapDuration;
            public int FlockIdx;
        }
        [SerializeField] private GameObject _birdPrefab;
        [SerializeField] private int _birdCount = 12;
        private readonly List<BirdAgent> _birds = new List<BirdAgent>();
        private Transform _anchor;
        private float _callTimer = 18f;
        private Vector3[] _flockOffsets;
        public int ActiveBirdCount => _birds.Count;
        public void Configure(GameObject birdPrefab, int birdCount = 12)
        {
            _birdPrefab = birdPrefab;
            _birdCount = Mathf.Clamp(birdCount, 4, 24);
        }
        private void Start()
        {
            SpawnFlock();
        }
        public void SpawnFlock()
        {
            for (int i = _birds.Count - 1; i >= 0; i--)
            {
                if (_birds[i].Root != null)
                {
                    if (Application.isPlaying) Destroy(_birds[i].Root.gameObject);
                    else DestroyImmediate(_birds[i].Root.gameObject);
                }
            }
            _birds.Clear();
            if (_birdPrefab == null) return;
            _flockOffsets = new[]
            {
                new Vector3(22f, 0f, 34f),
                new Vector3(-38f, 0f, 18f),
                new Vector3(12f, 0f, -28f)
            };
            for (int i = 0; i < _birdCount; i++)
            {
                int flockIdx = i % _flockOffsets.Length;
                var go = Instantiate(_birdPrefab, transform);
                go.name = $"SkyBird_{i}";
                go.transform.localScale = Vector3.one * Random.Range(1.15f, 1.65f);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                Transform wl = null;
                Transform wr = null;
                var trs = go.GetComponentsInChildren<Transform>(true);
                for (int k = 0; k < trs.Length; k++)
                {
                    if (trs[k].name == "WingL") wl = trs[k];
                    else if (trs[k].name == "WingR") wr = trs[k];
                }
                _birds.Add(new BirdAgent
                {
                    Root = go.transform,
                    WingL = wl,
                    WingR = wr,
                    OrbitRadius = Random.Range(28f, 68f),
                    Altitude = Random.Range(22f, 44f),
                    Angle = Random.Range(0f, Mathf.PI * 2f),
                    AngularSpeed = Random.Range(0.10f, 0.20f) * (flockIdx == 1 ? -1f : 1f),
                    Phase = Random.Range(0f, 100f),
                    BobAmp = Random.Range(1.4f, 3.2f),
                    FlapTimer = Random.Range(1.5f, 6.0f),
                    FlapDuration = 0f,
                    FlockIdx = flockIdx
                });
            }
            _callTimer = Random.Range(12f, 24f);
        }
        private void Update()
        {
            if (_birds.Count == 0) return;
            if (_anchor == null && Camera.main != null) _anchor = Camera.main.transform;
            Vector3 center = _anchor != null ? _anchor.position : Vector3.zero;
            float dt = Time.deltaTime;
            float t = Time.time;
            for (int i = 0; i < _birds.Count; i++)
            {
                var b = _birds[i];
                if (b.Root == null) continue;
                Vector3 prevPos = b.Root.position;
                b.Angle += b.AngularSpeed * dt;
                Vector3 fOff = _flockOffsets[b.FlockIdx];
                float r = b.OrbitRadius + Mathf.Sin(t * 0.22f + b.Phase) * 8f;
                float x = center.x + fOff.x + Mathf.Cos(b.Angle) * r;
                float z = center.z + fOff.z + Mathf.Sin(b.Angle) * r;
                float y = b.Altitude + Mathf.Sin(t * 0.35f + b.Phase) * b.BobAmp;
                Vector3 nextPos = new Vector3(x, y, z);
                b.Root.position = nextPos;
                Vector3 dir = nextPos - prevPos;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    float bank = b.AngularSpeed > 0f ? -18f : 18f;
                    b.Root.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, 180f, -bank);
                }
                if (b.FlapDuration > 0f)
                {
                    b.FlapDuration -= dt;
                    float flap = Mathf.Sin(t * 14f + b.Phase) * 32f;
                    if (b.WingL != null) b.WingL.localRotation = Quaternion.Euler(0f, 0f, flap);
                    if (b.WingR != null) b.WingR.localRotation = Quaternion.Euler(0f, 0f, -flap);
                }
                else
                {
                    b.FlapTimer -= dt;
                    float glide = Mathf.Sin(t * 1.4f + b.Phase) * 5f + 6f;
                    if (b.WingL != null) b.WingL.localRotation = Quaternion.Euler(0f, 0f, glide);
                    if (b.WingR != null) b.WingR.localRotation = Quaternion.Euler(0f, 0f, -glide);
                    if (b.FlapTimer <= 0f)
                    {
                        b.FlapDuration = Random.Range(0.9f, 1.9f);
                        b.FlapTimer = Random.Range(3.5f, 8.5f);
                    }
                }
            }
            if (Application.isPlaying)
            {
                _callTimer -= dt;
                if (_callTimer <= 0f)
                {
                    _callTimer = Random.Range(22f, 48f);
                    var b = _birds[Random.Range(0, _birds.Count)];
                    if (b.Root != null && JungleAudioManager.Instance != null)
                    {
                        JungleAudioManager.Instance.PlayDistantBird(b.Root.position);
                    }
                }
            }
        }
    }
}
