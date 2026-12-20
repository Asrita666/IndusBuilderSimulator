using System.Collections;
using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public enum TreeResourceKind
    {
        TimberTree = 0,
        PalmTree = 1,
        BambooClump = 2
    }
    public enum TreeState
    {
        Standing = 0,
        Falling = 1,
        FallenTrunk = 2
    }
    public class TreeStumpPiece : MonoBehaviour
    {
    }
    public class HarvestableTree : MonoBehaviour
    {
        [SerializeField] private string _treeName = "Пальма";
        [SerializeField] private float _maxHealth = 125f;
        [SerializeField] private int _woodDropCount = 3;
        [SerializeField] private TreeResourceKind _resourceKind = TreeResourceKind.PalmTree;
        [SerializeField] private GameObject _treeStumpPrefab;
        [SerializeField] private GameObject _palmStumpPrefab;
        [SerializeField] private GameObject _trunkCutCapPrefab;
        [SerializeField] private Texture2D _woodCutTexture;
        private float _currentHealth;
        private float _trunkHealth = 95f;
        private TreeState _state = TreeState.Standing;
        private float _wobbleTimer;
        private Vector3 _wobbleAxis;
        private Quaternion _baseRotation;
        private ParticleSystem _chipParticles;
        private MeshFilter _trunkFilter;
        private MeshCollider _trunkMeshCol;
        private Mesh _trunkMesh;
        private Vector3[] _origVerts;
        private Vector3[] _workVerts;
        private bool _cutInitialized;
        private float _cutLocalY = 1.0f;
        private float _cutCenterX;
        private float _cutCenterZ;
        private float _cutRadius = 0.28f;
        private Vector2 _cutLocalDir = Vector2.up;
        private GameObject _wedgeObj;
        private Mesh _wedgeMesh;
        private Material _woodCutMat;
        private static Material _chipMat;
        private static Mesh _chipMesh;
        private static Material _stumpBarkFallbackMat;
        private static Material _stumpCutFallbackMat;
        public string TreeName => _treeName;
        public TreeResourceKind ResourceKind => _resourceKind;
        public TreeState State => _state;
        public float CurrentHealth => _state == TreeState.FallenTrunk ? _trunkHealth : _currentHealth;
        public float MaxHealth => _state == TreeState.FallenTrunk ? 95f : _maxHealth;
        public bool IsFalling => _state == TreeState.Falling;
        public bool IsFallenTrunk => _state == TreeState.FallenTrunk;
        public bool HasNotch => _cutInitialized && _wedgeObj != null && _wedgeObj.activeSelf;
        public bool HasCutCap { get; private set; }
        public System.Action OnConsumed;
        private void Awake()
        {
            _currentHealth = _maxHealth;
            _baseRotation = transform.localRotation;
        }
        public void Configure(string treeName, float maxHealth, int woodDropCount, TreeResourceKind kind = TreeResourceKind.TimberTree)
        {
            _treeName = treeName;
            _resourceKind = kind;
            _maxHealth = Mathf.Max(10f, maxHealth);
            _currentHealth = _maxHealth;
            _trunkHealth = 95f;
            _woodDropCount = Mathf.Max(1, woodDropCount);
            _state = TreeState.Standing;
            _baseRotation = transform.localRotation;
        }
        public void ConfigureCutAssets(GameObject treeStump, GameObject palmStump, GameObject trunkCutCap, Texture2D woodCutTexture)
        {
            _treeStumpPrefab = treeStump;
            _palmStumpPrefab = palmStump;
            _trunkCutCapPrefab = trunkCutCap;
            _woodCutTexture = woodCutTexture;
        }
        private void Update()
        {
            if (_state != TreeState.Standing) return;
            if (_wobbleTimer > 0f)
            {
                _wobbleTimer = Mathf.Max(0f, _wobbleTimer - Time.deltaTime * 5f);
                float angle = Mathf.Sin(_wobbleTimer * Mathf.PI * 3f) * _wobbleTimer * 4.5f;
                transform.localRotation = Quaternion.AngleAxis(angle, _wobbleAxis) * _baseRotation;
            }
            else if (transform.localRotation != _baseRotation)
            {
                transform.localRotation = _baseRotation;
            }
        }
        private void EnsureMaterials()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_chipMat == null)
            {
                _chipMat = new Material(sh);
                _chipMat.color = new Color(0.60f, 0.44f, 0.25f, 1f);
                _chipMat.SetFloat("_Smoothness", 0.14f);
            }
            if (_stumpBarkFallbackMat == null)
            {
                _stumpBarkFallbackMat = new Material(sh);
                _stumpBarkFallbackMat.color = new Color(0.24f, 0.17f, 0.11f, 1f);
                _stumpBarkFallbackMat.SetFloat("_Smoothness", 0.08f);
            }
            if (_stumpCutFallbackMat == null)
            {
                _stumpCutFallbackMat = new Material(sh);
                _stumpCutFallbackMat.color = new Color(0.62f, 0.46f, 0.28f, 1f);
                _stumpCutFallbackMat.SetFloat("_Smoothness", 0.16f);
            }
            if (_woodCutMat == null)
            {
                _woodCutMat = new Material(sh);
                if (_woodCutTexture != null)
                {
                    _woodCutMat.SetTexture("_BaseMap", _woodCutTexture);
                    _woodCutMat.color = Color.white;
                }
                else
                {
                    _woodCutMat.color = new Color(0.64f, 0.48f, 0.29f, 1f);
                }
                _woodCutMat.SetFloat("_Smoothness", 0.15f);
                _woodCutMat.SetFloat("_Cull", 0f);
            }
        }
        private bool EnsureTrunkCutInitialized(Vector3 hitPoint, Vector3 flatDir)
        {
            if (_resourceKind == TreeResourceKind.BambooClump) return false;
            if (_cutInitialized) return _trunkMesh != null;
            var filters = GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh == null) continue;
                if (!filters[i].gameObject.name.Contains("Trunk")) continue;
                _trunkFilter = filters[i];
                _trunkMeshCol = filters[i].gameObject.GetComponent<MeshCollider>();
                break;
            }
            if (_trunkFilter == null) return false;
            _trunkMesh = Instantiate(_trunkFilter.sharedMesh);
            _trunkMesh.name = _trunkFilter.sharedMesh.name + "_CutInstance";
            _trunkFilter.sharedMesh = _trunkMesh;
            _origVerts = _trunkMesh.vertices;
            _workVerts = new Vector3[_origVerts.Length];
            System.Array.Copy(_origVerts, _workVerts, _origVerts.Length);
            Vector3 localHit = _trunkFilter.transform.InverseTransformPoint(hitPoint);
            _cutLocalY = Mathf.Clamp(localHit.y, 0.65f, 1.65f);
            float sx = 0f;
            float sz = 0f;
            int cnt = 0;
            for (int i = 0; i < _origVerts.Length; i++)
            {
                if (Mathf.Abs(_origVerts[i].y - _cutLocalY) < 0.22f)
                {
                    sx += _origVerts[i].x;
                    sz += _origVerts[i].z;
                    cnt++;
                }
            }
            if (cnt > 0)
            {
                _cutCenterX = sx / cnt;
                _cutCenterZ = sz / cnt;
                float rSum = 0f;
                for (int i = 0; i < _origVerts.Length; i++)
                {
                    if (Mathf.Abs(_origVerts[i].y - _cutLocalY) < 0.22f)
                    {
                        float dx = _origVerts[i].x - _cutCenterX;
                        float dz = _origVerts[i].z - _cutCenterZ;
                        rSum += Mathf.Sqrt(dx * dx + dz * dz);
                    }
                }
                _cutRadius = Mathf.Clamp(rSum / cnt, 0.16f, 0.62f);
            }
            Vector3 ld = _trunkFilter.transform.InverseTransformDirection(flatDir);
            _cutLocalDir = new Vector2(ld.x, ld.z);
            if (_cutLocalDir.sqrMagnitude < 0.001f) _cutLocalDir = Vector2.up;
            _cutLocalDir.Normalize();
            _cutInitialized = true;
            return true;
        }
        private void UpdateChopNotch(Vector3 hitPoint, Vector3 flatDir)
        {
            EnsureMaterials();
            if (!EnsureTrunkCutInitialized(hitPoint, flatDir)) return;
            float dmgRatio = Mathf.Clamp01(1f - _currentHealth / Mathf.Max(1f, _maxHealth));
            float cutHalfH = Mathf.Lerp(0.16f, 0.30f, dmgRatio);
            float maxDepth = _cutRadius * Mathf.Lerp(0.26f, 1.05f, dmgRatio);
            for (int i = 0; i < _origVerts.Length; i++)
            {
                Vector3 v = _origVerts[i];
                float dy = Mathf.Abs(v.y - _cutLocalY);
                if (dy < cutHalfH)
                {
                    Vector2 rVec = new Vector2(v.x - _cutCenterX, v.z - _cutCenterZ);
                    if (rVec.sqrMagnitude > 0.0001f)
                    {
                        float sideDot = Vector2.Dot(rVec.normalized, -_cutLocalDir);
                        if (sideDot > -0.18f)
                        {
                            float vFactor = 1f - dy / cutHalfH;
                            float sideFactor = Mathf.Clamp01((sideDot + 0.18f) / 1.18f);
                            float push = maxDepth * vFactor * sideFactor;
                            v.x += _cutLocalDir.x * push;
                            v.z += _cutLocalDir.y * push;
                        }
                    }
                }
                _workVerts[i] = v;
            }
            _trunkMesh.vertices = _workVerts;
            _trunkMesh.RecalculateNormals();
            _trunkMesh.RecalculateBounds();
            if (_trunkMeshCol != null) _trunkMeshCol.sharedMesh = _trunkMesh;
            UpdateWedgeVisual(dmgRatio, cutHalfH, maxDepth);
        }
        private void UpdateWedgeVisual(float dmgRatio, float cutHalfH, float maxDepth)
        {
            if (_trunkFilter == null) return;
            if (_wedgeObj == null)
            {
                _wedgeObj = new GameObject("ChopCutWedge");
                _wedgeObj.transform.SetParent(_trunkFilter.transform, false);
                var mf = _wedgeObj.AddComponent<MeshFilter>();
                var mr = _wedgeObj.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _woodCutMat;
                _wedgeMesh = new Mesh();
                mf.sharedMesh = _wedgeMesh;
            }
            Vector3 fwd = new Vector3(_cutLocalDir.x, 0f, _cutLocalDir.y).normalized;
            Vector3 side = new Vector3(-fwd.z, 0f, fwd.x);
            Vector3 c = new Vector3(_cutCenterX, _cutLocalY, _cutCenterZ);
            float halfW = _cutRadius * Mathf.Lerp(0.42f, 0.72f, dmgRatio);
            float outerOffset = -_cutRadius * 0.78f;
            float innerOffset = outerOffset + Mathf.Min(maxDepth * 0.92f, _cutRadius * 0.98f);
            float edgeBack = _cutRadius * 0.14f;
            Vector3 lTop = c + fwd * (outerOffset + edgeBack) + Vector3.up * (cutHalfH * 0.76f) - side * halfW;
            Vector3 mTop = c + fwd * outerOffset + Vector3.up * (cutHalfH * 0.80f);
            Vector3 rTop = c + fwd * (outerOffset + edgeBack) + Vector3.up * (cutHalfH * 0.76f) + side * halfW;
            Vector3 lBot = c + fwd * (outerOffset + edgeBack) - Vector3.up * (cutHalfH * 0.76f) - side * halfW;
            Vector3 mBot = c + fwd * outerOffset - Vector3.up * (cutHalfH * 0.80f);
            Vector3 rBot = c + fwd * (outerOffset + edgeBack) - Vector3.up * (cutHalfH * 0.76f) + side * halfW;
            Vector3 lIn = c + fwd * innerOffset - side * (halfW * 0.76f);
            Vector3 mIn = c + fwd * innerOffset;
            Vector3 rIn = c + fwd * innerOffset + side * (halfW * 0.76f);
            _wedgeMesh.Clear();
            _wedgeMesh.vertices = new[] { lTop, mTop, rTop, lIn, mIn, rIn, lBot, mBot, rBot };
            _wedgeMesh.uv = new[]
            {
                new Vector2(0.18f, 0.82f), new Vector2(0.50f, 0.88f), new Vector2(0.82f, 0.82f),
                new Vector2(0.22f, 0.50f), new Vector2(0.50f, 0.50f), new Vector2(0.78f, 0.50f),
                new Vector2(0.18f, 0.18f), new Vector2(0.50f, 0.12f), new Vector2(0.82f, 0.18f)
            };
            _wedgeMesh.triangles = new[]
            {
                0, 1, 4, 0, 4, 3, 1, 2, 5, 1, 5, 4,
                3, 4, 7, 3, 7, 6, 4, 5, 8, 4, 8, 7
            };
            _wedgeMesh.RecalculateNormals();
            _wedgeObj.SetActive(true);
        }
        private void SliceTrunkAndAttachCap()
        {
            EnsureMaterials();
            if (_trunkFilter == null || _trunkMesh == null || _origVerts == null) return;
            float maxRim = _cutRadius * 0.80f;
            for (int i = 0; i < _origVerts.Length; i++)
            {
                Vector3 v = _origVerts[i];
                if (v.y < _cutLocalY + 0.04f)
                {
                    v.y = _cutLocalY + 0.01f;
                    Vector2 off = new Vector2(v.x - _cutCenterX, v.z - _cutCenterZ);
                    float d = off.magnitude;
                    if (d > maxRim && d > 0.0001f)
                    {
                        off = off / d * maxRim;
                        v.x = _cutCenterX + off.x;
                        v.z = _cutCenterZ + off.y;
                    }
                    else
                    {
                        v.x = Mathf.Lerp(_cutCenterX, v.x, 0.84f);
                        v.z = Mathf.Lerp(_cutCenterZ, v.z, 0.84f);
                    }
                }
                _workVerts[i] = v;
            }
            _trunkMesh.vertices = _workVerts;
            _trunkMesh.RecalculateNormals();
            _trunkMesh.RecalculateBounds();
            if (_trunkMeshCol != null) _trunkMeshCol.sharedMesh = _trunkMesh;
            if (_wedgeObj != null) _wedgeObj.SetActive(false);
            if (_trunkCutCapPrefab != null)
            {
                var cap = Instantiate(_trunkCutCapPrefab, _trunkFilter.transform);
                cap.name = "TrunkRearCutCap";
                cap.transform.localPosition = new Vector3(_cutCenterX, _cutLocalY, _cutCenterZ);
                cap.transform.localRotation = Quaternion.identity;
                float s = _cutRadius * 1.03f;
                cap.transform.localScale = new Vector3(s, s, s);
                HasCutCap = true;
            }
        }
        private static Mesh GetChipMesh()
        {
            if (_chipMesh != null) return _chipMesh;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _chipMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            return _chipMesh;
        }
        private void SpawnWoodChips(Vector3 hitPoint, Vector3 flatDir)
        {
            EnsureMaterials();
            if (_chipParticles == null)
            {
                var pgo = new GameObject("WoodChipFX");
                pgo.transform.SetParent(transform, true);
                _chipParticles = pgo.AddComponent<ParticleSystem>();
                var main = _chipParticles.main;
                main.playOnAwake = false;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 4.2f);
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(0.035f, 0.065f);
                main.startSizeY = new ParticleSystem.MinMaxCurve(0.015f, 0.028f);
                main.startSizeZ = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 0.44f, 0.24f), new Color(0.32f, 0.21f, 0.12f));
                main.gravityModifier = 1.65f;
                var rotLife = _chipParticles.rotationOverLifetime;
                rotLife.enabled = true;
                rotLife.separateAxes = true;
                rotLife.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
                rotLife.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
                rotLife.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
                var em = _chipParticles.emission;
                em.enabled = false;
                var shape = _chipParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 36f;
                shape.radius = 0.08f;
                var pr = pgo.GetComponent<ParticleSystemRenderer>();
                pr.renderMode = ParticleSystemRenderMode.Mesh;
                pr.mesh = GetChipMesh();
                pr.sharedMaterial = _chipMat;
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _chipParticles.transform.position = hitPoint;
            _chipParticles.transform.rotation = Quaternion.LookRotation(-flatDir + Vector3.up * 0.45f, Vector3.up);
            _chipParticles.Emit(16);
        }
        private void SpawnStump(Vector3 groundPos, Vector3 fallDir)
        {
            EnsureMaterials();
            if (_resourceKind != TreeResourceKind.BambooClump)
            {
                GameObject prefab = _resourceKind == TreeResourceKind.PalmTree ? _palmStumpPrefab : _treeStumpPrefab;
                if (prefab != null)
                {
                    var stump = Instantiate(prefab);
                    stump.name = $"{_treeName}_Stump";
                    stump.transform.position = groundPos - Vector3.up * 0.14f;
                    stump.transform.rotation = Quaternion.LookRotation(fallDir, Vector3.up) * Quaternion.Euler(0f, -90f, 0f);
                    stump.transform.localScale = Vector3.one * transform.localScale.x;
                    var sc = stump.GetComponent<Collider>();
                    if (sc == null)
                    {
                        var bc = stump.AddComponent<BoxCollider>();
                        bc.size = new Vector3(0.68f, 0.56f, 0.68f);
                        bc.center = new Vector3(0f, 0.28f, 0f);
                    }
                    stump.AddComponent<TreeStumpPiece>();
                    return;
                }
            }
            var fallback = new GameObject($"{_treeName}_Stump");
            fallback.transform.position = groundPos - Vector3.up * 0.10f;
            fallback.AddComponent<TreeStumpPiece>();
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "StumpBody";
            body.transform.SetParent(fallback.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            float rad = _resourceKind == TreeResourceKind.BambooClump ? 0.18f : 0.34f;
            body.transform.localScale = new Vector3(rad * 2f, 0.26f, rad * 2f);
            body.GetComponent<MeshRenderer>().sharedMaterial = _stumpBarkFallbackMat;
            var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            top.name = "StumpCutTop";
            var tc = top.GetComponent<Collider>();
            if (tc != null) Destroy(tc);
            top.transform.SetParent(fallback.transform, false);
            top.transform.localPosition = new Vector3(0f, 0.485f, 0f);
            top.transform.localScale = new Vector3(rad * 1.88f, 0.015f, rad * 1.88f);
            top.GetComponent<MeshRenderer>().sharedMaterial = _stumpCutFallbackMat;
        }
        public bool TakeChopDamage(float dmg, Vector3 hitPoint, Vector3 hitDir)
        {
            if (_state == TreeState.Falling) return false;
            Vector3 flatDir = new Vector3(hitDir.x, 0f, hitDir.z);
            if (flatDir.sqrMagnitude < 0.01f) flatDir = Vector3.forward;
            flatDir.Normalize();
            SpawnWoodChips(hitPoint, flatDir);
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop(hitPoint);
            if (_state == TreeState.FallenTrunk)
            {
                _trunkHealth -= Mathf.Max(1f, dmg);
                if (_trunkHealth <= 0f)
                {
                    SpawnFallenDrops();
                    Destroy(gameObject);
                    return true;
                }
                return false;
            }
            _currentHealth -= Mathf.Max(1f, dmg);
            _wobbleAxis = Vector3.Cross(Vector3.up, flatDir).normalized;
            _wobbleTimer = _resourceKind == TreeResourceKind.BambooClump ? 1.35f : 1f;
            if (_resourceKind == TreeResourceKind.BambooClump && _currentHealth > 0f)
            {
                if (!IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote) WorldPickupItem.SpawnDrop(ItemType.BambooWood, 1, hitPoint + Vector3.up * 0.25f - flatDir * 0.35f, -flatDir * 0.9f + Vector3.up * 1.4f);
                _baseRotation = Quaternion.AngleAxis(10f, _wobbleAxis) * _baseRotation;
            }
            UpdateChopNotch(hitPoint, flatDir);
            if (_currentHealth <= 0f)
            {
                _state = TreeState.Falling;
                OnConsumed?.Invoke();
                OnConsumed = null;
                transform.SetParent(null, true);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayTreeFall(transform.position);
                StartCoroutine(FallRoutine(flatDir));
                return true;
            }
            return false;
        }
        private void SpawnFallenDrops()
        {
            if (IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote) return;
            Vector3 trunkAxis = transform.up;
            int logCount = Mathf.Max(3, _woodDropCount);
            for (int i = 0; i < logCount; i++)
            {
                Vector3 dropPos = transform.position + trunkAxis * (0.95f + i * 1.05f) + Vector3.up * 0.45f;
                Vector3 imp = Random.insideUnitSphere * 0.55f + Vector3.up * 1.0f;
                WorldPickupItem.SpawnDrop(ItemType.TimberLog, 1, dropPos, imp);
            }
            for (int i = 0; i < 2; i++)
            {
                Vector3 dropPos = transform.position + trunkAxis * (2.4f + i * 0.9f) + Vector3.up * 0.55f + Random.insideUnitSphere * 0.35f;
                WorldPickupItem.SpawnDrop(ItemType.Stick, 1, dropPos, Random.insideUnitSphere * 0.7f + Vector3.up * 1.2f);
            }
            if (_resourceKind == TreeResourceKind.PalmTree)
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector3 dropPos = transform.position + trunkAxis * (3.4f + i * 0.7f) + Vector3.up * 0.55f + Random.insideUnitSphere * 0.35f;
                    WorldPickupItem.SpawnDrop(ItemType.PalmLeaf, 1, dropPos, Random.insideUnitSphere * 0.6f + Vector3.up * 1.1f);
                }
                int cocoCount = Random.Range(1, 3);
                for (int i = 0; i < cocoCount; i++)
                {
                    Vector3 dropPos = transform.position + trunkAxis * (3.8f + i * 0.5f) + Vector3.up * 0.55f + Random.insideUnitSphere * 0.35f;
                    WorldPickupItem.SpawnDrop(ItemType.Coconut, 1, dropPos, Random.insideUnitSphere * 0.7f + Vector3.up * 1.2f);
                }
            }
            else if (_resourceKind == TreeResourceKind.TimberTree)
            {
                int resinCount = Random.Range(1, 3);
                for (int i = 0; i < resinCount; i++)
                {
                    Vector3 dropPos = transform.position + trunkAxis * (1.8f + i * 1.1f) + Vector3.up * 0.55f + Random.insideUnitSphere * 0.35f;
                    WorldPickupItem.SpawnDrop(ItemType.TreeResin, 1, dropPos, Random.insideUnitSphere * 0.55f + Vector3.up * 1.15f);
                }
            }
        }
        private IEnumerator FallRoutine(Vector3 fallDir)
        {
            Vector3 basePos = transform.position;
            float groundY = VoxelWorldManager.EvaluateTerrainHeight(basePos.x, basePos.z);
            SpawnStump(new Vector3(basePos.x, groundY, basePos.z), fallDir);
            if (_resourceKind != TreeResourceKind.BambooClump)
            {
                SliceTrunkAndAttachCap();
            }
            float trunkSampleDist = 4.2f;
            float tipGroundY = VoxelWorldManager.EvaluateTerrainHeight(basePos.x + fallDir.x * trunkSampleDist, basePos.z + fallDir.z * trunkSampleDist);
            float slopeDeg = Mathf.Clamp(Mathf.Atan2(tipGroundY - groundY, trunkSampleDist) * Mathf.Rad2Deg, -22f, 22f);
            float targetAngle = Mathf.Clamp(88f - slopeDeg, 68f, 110f);
            float trunkRadius = _resourceKind == TreeResourceKind.BambooClump ? 0.20f : (_cutRadius * transform.localScale.x);
            Vector3 cutPivotWorld = (_resourceKind != TreeResourceKind.BambooClump && _trunkFilter != null)
                ? _trunkFilter.transform.TransformPoint(new Vector3(_cutCenterX, _cutLocalY, _cutCenterZ))
                : new Vector3(basePos.x, groundY + 0.55f, basePos.z);
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            Vector3 pivotOffset = startPos - cutPivotWorld;
            Vector3 settleShift = new Vector3(fallDir.x * (trunkRadius * 1.25f + 0.55f), (groundY + trunkRadius * 0.95f) - cutPivotWorld.y, fallDir.z * (trunkRadius * 1.25f + 0.55f));
            Vector3 tipAxis = Vector3.Cross(Vector3.up, fallDir).normalized;
            if (tipAxis.sqrMagnitude < 0.01f) tipAxis = Vector3.right;
            float duration = _resourceKind == TreeResourceKind.BambooClump ? 1.05f : 1.50f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = u < 0.86f ? (u / 0.86f) * (u / 0.86f) : 1f - Mathf.Sin(((u - 0.86f) / 0.14f) * Mathf.PI) * 0.04f;
                Quaternion q = Quaternion.AngleAxis(eased * targetAngle, tipAxis);
                float dropT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, u));
                transform.position = cutPivotWorld + q * pivotOffset + settleShift * dropT;
                transform.rotation = q * startRot;
                yield return null;
            }
            Quaternion finalQ = Quaternion.AngleAxis(targetAngle, tipAxis);
            transform.position = cutPivotWorld + finalQ * pivotOffset + settleShift;
            transform.rotation = finalQ * startRot;
            if (_resourceKind == TreeResourceKind.BambooClump)
            {
                Vector3 axis = transform.up;
                int count = Mathf.Max(3, _woodDropCount);
                for (int i = 0; i < count; i++)
                {
                    Vector3 dropPos = transform.position + axis * (0.6f + i * 0.85f) + Vector3.up * 0.35f;
                    WorldPickupItem.SpawnDrop(ItemType.BambooWood, 1, dropPos, Random.insideUnitSphere * 0.5f + Vector3.up * 1.0f);
                }
                Destroy(gameObject);
                yield break;
            }
            _state = TreeState.FallenTrunk;
            _trunkHealth = 95f;
        }
    }
}