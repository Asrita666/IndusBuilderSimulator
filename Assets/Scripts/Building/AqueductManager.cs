using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Core;

namespace IndusBuilder.Building
{
    public class AqueductManager : MonoBehaviour
    {
        [SerializeField] private GameObject _troughPrefab;
        [SerializeField] private Material _waterMaterial;
        [SerializeField] private Transform _creekSourcePoint;
        [SerializeField] private DynamicPoolVolume _poolVolume;
        [SerializeField] private float _snapRadius = 1.75f;
        [SerializeField] private float _flowRate = 1.65f;
        private readonly List<BambooAqueductSegment> _segments = new List<BambooAqueductSegment>();
        private readonly List<GameObject> _pourEffects = new List<GameObject>();
        public int SegmentCount => _segments.Count;
        public int ActiveFlowSegments { get; private set; }
        public void Configure(GameObject troughPrefab, Material waterMaterial, Transform creekSourcePoint, DynamicPoolVolume poolVolume)
        {
            _troughPrefab = troughPrefab;
            _waterMaterial = waterMaterial;
            _creekSourcePoint = creekSourcePoint;
            _poolVolume = poolVolume;
        }
        public BambooAqueductSegment PlaceSegment(Vector3 worldPos, Vector3 forwardDir)
        {
            Vector3 dir = new Vector3(forwardDir.x, -0.05f, forwardDir.z).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 spawnPos = worldPos + Vector3.up * 0.65f;
            if (_segments.Count > 0)
            {
                BambooAqueductSegment last = _segments[_segments.Count - 1];
                if (Vector3.Distance(worldPos, last.OutletWorldPos) < _snapRadius)
                {
                    spawnPos = last.OutletWorldPos + dir * (last.SegmentLength * 0.48f) - Vector3.up * 0.04f;
                }
            }
            else if (_creekSourcePoint != null && Vector3.Distance(worldPos, _creekSourcePoint.position) < _snapRadius * 1.4f)
            {
                spawnPos = _creekSourcePoint.position + dir * 0.96f - Vector3.up * 0.06f;
            }
            GameObject go = _troughPrefab != null ? Instantiate(_troughPrefab, spawnPos, rot, transform) : new GameObject("BambooTrough");
            if (_troughPrefab == null)
            {
                go.transform.position = spawnPos;
                go.transform.rotation = rot;
                go.transform.SetParent(transform);
            }
            var seg = go.AddComponent<BambooAqueductSegment>();
            var streamGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            streamGo.name = "WaterStream";
            Destroy(streamGo.GetComponent<Collider>());
            streamGo.transform.SetParent(go.transform, false);
            streamGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            streamGo.transform.localScale = new Vector3(0.08f, 0.025f, 1.92f);
            if (_waterMaterial != null) streamGo.GetComponent<MeshRenderer>().sharedMaterial = _waterMaterial;
            seg.SetWaterStreamVisual(streamGo);
            var pourGo = CreatePourStreamVisual(go.transform);
            _segments.Add(seg);
            _pourEffects.Add(pourGo);
            RecomputeFlow();
            return seg;
        }
        private GameObject CreatePourStreamVisual(Transform parent)
        {
            var pourRoot = new GameObject("PourEffect");
            pourRoot.transform.SetParent(parent, false);
            pourRoot.transform.localPosition = new Vector3(0f, -0.45f, 0.96f);
            var fallMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fallMesh.name = "FallingStream";
            Destroy(fallMesh.GetComponent<Collider>());
            fallMesh.transform.SetParent(pourRoot.transform, false);
            fallMesh.transform.localScale = new Vector3(0.06f, 0.50f, 0.06f);
            if (_waterMaterial != null) fallMesh.GetComponent<MeshRenderer>().sharedMaterial = _waterMaterial;
            var psGo = new GameObject("SplashParticles");
            psGo.transform.SetParent(pourRoot.transform, false);
            psGo.transform.localPosition = new Vector3(0f, -0.42f, 0f);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.55f;
            main.startSpeed = 1.6f;
            main.startSize = 0.07f;
            main.startColor = Palette.CreekWater;
            main.gravityModifier = 0.9f;
            var emission = ps.emission;
            emission.rateOverTime = 24f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.06f;
            pourRoot.SetActive(false);
            return pourRoot;
        }
        public void RecomputeFlow()
        {
            foreach (var s in _segments) s.SetWaterFlow(false);
            foreach (var p in _pourEffects) if (p != null) p.SetActive(false);
            ActiveFlowSegments = 0;
            if (_creekSourcePoint == null || _segments.Count == 0) return;
            var activeSet = new HashSet<BambooAqueductSegment>();
            var queue = new Queue<BambooAqueductSegment>();
            foreach (var s in _segments)
            {
                if (Vector3.Distance(s.InletWorldPos, _creekSourcePoint.position) <= _snapRadius * 1.6f)
                {
                    if (activeSet.Add(s)) queue.Enqueue(s);
                }
            }
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                cur.SetWaterFlow(true);
                ActiveFlowSegments++;
                foreach (var next in _segments)
                {
                    if (activeSet.Contains(next)) continue;
                    if (Vector3.Distance(cur.OutletWorldPos, next.InletWorldPos) <= _snapRadius && next.InletWorldPos.y <= cur.OutletWorldPos.y + 0.15f)
                    {
                        if (activeSet.Add(next)) queue.Enqueue(next);
                    }
                }
            }
        }
        private void Update()
        {
            if (_poolVolume == null || ActiveFlowSegments == 0) return;
            for (int i = 0; i < _segments.Count; i++)
            {
                var seg = _segments[i];
                if (!seg.HasWaterFlow)
                {
                    if (i < _pourEffects.Count && _pourEffects[i] != null) _pourEffects[i].SetActive(false);
                    continue;
                }
                bool feedsAnother = false;
                for (int j = 0; j < _segments.Count; j++)
                {
                    if (i == j || !_segments[j].HasWaterFlow) continue;
                    if (Vector3.Distance(seg.OutletWorldPos, _segments[j].InletWorldPos) <= _snapRadius)
                    {
                        feedsAnother = true;
                        break;
                    }
                }
                if (i < _pourEffects.Count && _pourEffects[i] != null) _pourEffects[i].SetActive(!feedsAnother);
                if (!feedsAnother)
                {
                    _poolVolume.InjectWater(seg.OutletWorldPos, _flowRate * Time.deltaTime);
                }
            }
        }
    }
}
