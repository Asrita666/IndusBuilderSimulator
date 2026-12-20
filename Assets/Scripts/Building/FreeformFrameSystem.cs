using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.Building
{
    [System.Serializable]
    public struct SavedFrameNodeData
    {
        public int Id;
        public float X;
        public float Y;
        public float Z;
    }
    [System.Serializable]
    public struct SavedFrameBeamData
    {
        public int NodeAId;
        public int NodeBId;
        public int SourceItem;
    }
    [System.Serializable]
    public struct SavedFrameFaceData
    {
        public string Key;
        public int FilledClay;
        public bool IsThatch;
        public int CureState;
    }
    public enum FrameAngleSnapMode
    {
        Free = 0,
        Deg15 = 1,
        Pentagon36 = 2
    }
    public sealed class FrameNode
    {
        public int Id;
        public Vector3 Position;
        public readonly List<FrameBeam> Edges = new List<FrameBeam>();
        public GameObject JointVisual;
    }
    public class FrameBeam : MonoBehaviour
    {
        [System.NonSerialized] public FrameNode NodeA;
        [System.NonSerialized] public FrameNode NodeB;
        public ItemType SourceItem;
        public float Radius;
        public FreeformFrameSystem Owner;
        public void BuildGeometry(Material mat)
        {
            Vector3 a = NodeA.Position;
            Vector3 b = NodeB.Position;
            Vector3 diff = b - a;
            float len = diff.magnitude;
            if (len < 0.05f) return;
            transform.position = (a + b) * 0.5f;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, diff / len);
            var mf = gameObject.GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            var mr = gameObject.GetComponent<MeshRenderer>();
            if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mf.sharedMesh = BuildCylinderMesh(Radius, len, 12);
            var col = gameObject.GetComponent<CapsuleCollider>();
            if (col == null) col = gameObject.AddComponent<CapsuleCollider>();
            col.direction = 1;
            col.radius = Mathf.Max(Radius * 1.18f, 0.055f);
            col.height = len + Radius * 0.4f;
            col.center = Vector3.zero;
        }
        public static Mesh BuildCylinderMesh(float radius, float length, int segs)
        {
            var mesh = new Mesh();
            float half = length * 0.5f;
            var verts = new Vector3[(segs + 1) * 2 + 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segs * 12];
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float ang = t * Mathf.PI * 2f;
                float cx = Mathf.Cos(ang) * radius;
                float cz = Mathf.Sin(ang) * radius;
                verts[i] = new Vector3(cx, -half, cz);
                uvs[i] = new Vector2(t, 0f);
                verts[segs + 1 + i] = new Vector3(cx, half, cz);
                uvs[segs + 1 + i] = new Vector2(t, length * 1.4f);
            }
            int botC = (segs + 1) * 2;
            int topC = botC + 1;
            verts[botC] = new Vector3(0f, -half, 0f);
            uvs[botC] = new Vector2(0.5f, 0.5f);
            verts[topC] = new Vector3(0f, half, 0f);
            uvs[topC] = new Vector2(0.5f, 0.5f);
            int ti = 0;
            for (int i = 0; i < segs; i++)
            {
                int b0 = i;
                int b1 = i + 1;
                int t0 = segs + 1 + i;
                int t1 = segs + 2 + i;
                tris[ti++] = b0;
                tris[ti++] = t0;
                tris[ti++] = b1;
                tris[ti++] = b1;
                tris[ti++] = t0;
                tris[ti++] = t1;
                tris[ti++] = botC;
                tris[ti++] = b0;
                tris[ti++] = b1;
                tris[ti++] = topC;
                tris[ti++] = t1;
                tris[ti++] = t0;
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
        public FrameNode OtherNode(FrameNode n)
        {
            return NodeA == n ? NodeB : NodeA;
        }
        public string GetPromptText()
        {
            var def = ItemRegistry.Get(SourceItem);
            string nm = def != null ? def.DisplayName : SourceItem.ToString();
            return $"Жердь каркаса ({nm}) — [X] Разобрать";
        }
    }
    public class FrameFacePanel : MonoBehaviour
    {
        public readonly List<FrameNode> LoopNodes = new List<FrameNode>();
        public string CanonicalKey;
        public Vector3 Centroid;
        public Vector3 Normal;
        public float Area;
        public int RequiredClay = 1;
        public int FilledClay;
        public bool IsThatch;
        public ClayCureState CureState = ClayCureState.RawWet;
        public FreeformFrameSystem Owner;
        private MeshFilter _mf;
        private MeshRenderer _mr;
        private MeshCollider _mc;
        private Mesh _openMesh;
        private Mesh _solidMesh;
        private bool _hoverActive;
        public bool IsFilled => FilledClay > 0 || IsThatch;
        public bool IsFullClay => FilledClay >= RequiredClay && !IsThatch;
        public void Initialize(List<FrameNode> orderedNodes, Vector3 centroid, Vector3 normal, float area, string key, FreeformFrameSystem owner)
        {
            LoopNodes.Clear();
            LoopNodes.AddRange(orderedNodes);
            Centroid = centroid;
            Normal = normal.normalized;
            Area = area;
            CanonicalKey = key;
            Owner = owner;
            RequiredClay = Mathf.Clamp(Mathf.CeilToInt(area * 1.4f), 1, 5);
            FilledClay = 0;
            IsThatch = false;
            CureState = ClayCureState.RawWet;
            _mf = gameObject.GetComponent<MeshFilter>();
            if (_mf == null) _mf = gameObject.AddComponent<MeshFilter>();
            _mr = gameObject.GetComponent<MeshRenderer>();
            if (_mr == null) _mr = gameObject.AddComponent<MeshRenderer>();
            _mc = gameObject.GetComponent<MeshCollider>();
            if (_mc == null) _mc = gameObject.AddComponent<MeshCollider>();
            RebuildMeshes();
            ApplyOpenState();
        }
        public bool ContainsEdge(FrameNode a, FrameNode b)
        {
            int n = LoopNodes.Count;
            for (int i = 0; i < n; i++)
            {
                FrameNode n0 = LoopNodes[i];
                FrameNode n1 = LoopNodes[(i + 1) % n];
                if ((n0 == a && n1 == b) || (n0 == b && n1 == a)) return true;
            }
            return false;
        }
        private void RebuildMeshes()
        {
            if (_openMesh != null) Destroy(_openMesh);
            _openMesh = BuildThinPolygonMesh(0.01f);
            RebuildSolidMesh();
        }
        private void RebuildSolidMesh()
        {
            if (_solidMesh != null) Destroy(_solidMesh);
            float thick = IsThatch ? 0.08f : Mathf.Lerp(0.08f, 0.16f, FilledClay / (float)Mathf.Max(1, RequiredClay));
            _solidMesh = BuildExtrudedPolygonMesh(thick);
        }
        private Mesh BuildThinPolygonMesh(float inset)
        {
            int n = LoopNodes.Count;
            var mesh = new Mesh();
            Vector3 u = Vector3.Cross(Mathf.Abs(Normal.y) < 0.9f ? Vector3.up : Vector3.right, Normal).normalized;
            Vector3 v = Vector3.Cross(Normal, u).normalized;
            var verts = new Vector3[n * 2];
            var uvs = new Vector2[n * 2];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = LoopNodes[i].Position - Centroid;
                p = Vector3.Lerp(p, Vector3.zero, inset);
                verts[i] = p + Normal * 0.012f;
                verts[n + i] = p - Normal * 0.012f;
                Vector2 uv = new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) * 0.65f;
                uvs[i] = uv;
                uvs[n + i] = uv;
            }
            var tris = new int[(n - 2) * 6];
            int ti = 0;
            for (int i = 1; i < n - 1; i++)
            {
                tris[ti++] = 0;
                tris[ti++] = i;
                tris[ti++] = i + 1;
                tris[ti++] = n;
                tris[ti++] = n + i + 1;
                tris[ti++] = n + i;
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
        private Mesh BuildExtrudedPolygonMesh(float thickness)
        {
            int n = LoopNodes.Count;
            float half = thickness * 0.5f;
            Vector3 u = Vector3.Cross(Mathf.Abs(Normal.y) < 0.9f ? Vector3.up : Vector3.right, Normal).normalized;
            Vector3 v = Vector3.Cross(Normal, u).normalized;
            var verts = new List<Vector3>(n * 6);
            var uvs = new List<Vector2>(n * 6);
            var tris = new List<int>((n - 2) * 6 + n * 6);
            for (int i = 0; i < n; i++)
            {
                Vector3 lp = LoopNodes[i].Position - Centroid;
                verts.Add(lp + Normal * half);
                uvs.Add(new Vector2(Vector3.Dot(lp, u), Vector3.Dot(lp, v)) * 0.72f);
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 lp = LoopNodes[i].Position - Centroid;
                verts.Add(lp - Normal * half);
                uvs.Add(new Vector2(Vector3.Dot(lp, u), Vector3.Dot(lp, v)) * 0.72f);
            }
            bool flip = Vector3.Dot(Vector3.Cross(verts[1] - verts[0], verts[2] - verts[0]), Normal) < 0f;
            for (int i = 1; i < n - 1; i++)
            {
                if (!flip)
                {
                    tris.Add(0);
                    tris.Add(i);
                    tris.Add(i + 1);
                    tris.Add(n);
                    tris.Add(n + i + 1);
                    tris.Add(n + i);
                }
                else
                {
                    tris.Add(0);
                    tris.Add(i + 1);
                    tris.Add(i);
                    tris.Add(n);
                    tris.Add(n + i);
                    tris.Add(n + i + 1);
                }
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 fi = verts[i];
                Vector3 fj = verts[j];
                Vector3 bi = verts[n + i];
                Vector3 bj = verts[n + j];
                float edgeLen = (fj - fi).magnitude;
                int s = verts.Count;
                verts.Add(fi);
                verts.Add(fj);
                verts.Add(bj);
                verts.Add(bi);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(edgeLen * 0.72f, 0f));
                uvs.Add(new Vector2(edgeLen * 0.72f, thickness * 0.72f));
                uvs.Add(new Vector2(0f, thickness * 0.72f));
                if (!flip)
                {
                    tris.Add(s);
                    tris.Add(s + 2);
                    tris.Add(s + 1);
                    tris.Add(s);
                    tris.Add(s + 3);
                    tris.Add(s + 2);
                }
                else
                {
                    tris.Add(s);
                    tris.Add(s + 1);
                    tris.Add(s + 2);
                    tris.Add(s);
                    tris.Add(s + 2);
                    tris.Add(s + 3);
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
        private void ApplyOpenState()
        {
            _hoverActive = false;
            _mf.sharedMesh = _openMesh;
            _mr.enabled = false;
            _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _mc.sharedMesh = null;
            _mc.convex = true;
            _mc.isTrigger = true;
            _mc.sharedMesh = _openMesh;
        }
        private void ApplySolidState(Material mat)
        {
            _hoverActive = false;
            RebuildSolidMesh();
            _mf.sharedMesh = _solidMesh;
            if (mat != null) _mr.sharedMaterial = mat;
            _mr.enabled = true;
            _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            _mc.sharedMesh = null;
            _mc.isTrigger = false;
            _mc.convex = false;
            _mc.sharedMesh = _solidMesh;
        }
        public void SetHoverHighlight(bool active, Material ghostMat)
        {
            if (IsFilled) return;
            if (_hoverActive == active) return;
            _hoverActive = active;
            if (active && ghostMat != null)
            {
                _mf.sharedMesh = _openMesh;
                _mr.sharedMaterial = ghostMat;
                _mr.enabled = true;
            }
            else
            {
                _mr.enabled = false;
            }
        }
        public bool AddClay(int steps, Material rawClayMat)
        {
            if (IsThatch || FilledClay >= RequiredClay || steps <= 0) return false;
            FilledClay = Mathf.Min(RequiredClay, FilledClay + steps);
            CureState = ClayCureState.RawWet;
            ApplySolidState(rawClayMat);
            return true;
        }
        public bool ApplyPlaster(Material plasteredMat)
        {
            if (!IsFullClay || CureState != ClayCureState.RawWet) return false;
            CureState = ClayCureState.Plastered;
            if (plasteredMat != null) _mr.sharedMaterial = plasteredMat;
            return true;
        }
        public bool ApplyLimePlaster(Material limeMat)
        {
            if (!IsFullClay || CureState == ClayCureState.LimeCoated) return false;
            CureState = ClayCureState.LimeCoated;
            if (limeMat != null) _mr.sharedMaterial = limeMat;
            return true;
        }
        public bool ApplyFire(Material firedMat)
        {
            if (!IsFullClay || CureState == ClayCureState.Fired) return false;
            CureState = ClayCureState.Fired;
            if (firedMat != null) _mr.sharedMaterial = firedMat;
            return true;
        }
        public bool ApplyThatch(Material thatchMat)
        {
            if (IsFilled) return false;
            IsThatch = true;
            CureState = ClayCureState.RawWet;
            ApplySolidState(thatchMat);
            return true;
        }
        public bool StripFill(out ItemType returnedItem, out int returnedCount)
        {
            returnedItem = ItemType.None;
            returnedCount = 0;
            if (!IsFilled) return false;
            if (IsThatch)
            {
                returnedItem = ItemType.PalmLeaf;
                returnedCount = 2;
                IsThatch = false;
            }
            else
            {
                returnedItem = ItemType.RawClay;
                returnedCount = FilledClay;
                FilledClay = 0;
            }
            CureState = ClayCureState.RawWet;
            ApplyOpenState();
            return true;
        }
        public string GetPromptText()
        {
            int sides = LoopNodes.Count;
            if (IsThatch) return $"Пальмовая кровля ({sides} угл.) — [X] Снять листья";
            if (!IsFilled) return $"Грань каркаса ({sides} угл.) [0/{RequiredClay} глины] — [ПКМ] Глина / Лист";
            if (!IsFullClay) return $"Грань каркаса ({sides} угл.) [{FilledClay}/{RequiredClay} глины] — [ПКМ] Добавить глину | [X] Снять";
            string st = CureState == ClayCureState.LimeCoated ? "Белая известь" : (CureState == ClayCureState.Fired ? "Обожжена" : (CureState == ClayCureState.Plastered ? "Обмазана" : "Сырая"));
            return $"Глиняная грань ({sides} угл., {st}) — [ЛКМ] Размазать / Факел | [X] Снять";
        }
        private void OnDestroy()
        {
            if (_openMesh != null) Destroy(_openMesh);
            if (_solidMesh != null) Destroy(_solidMesh);
        }
    }
    public class FreeformFrameSystem : MonoBehaviour
    {
        public static FreeformFrameSystem Instance { get; private set; }
        private static readonly float[] PentagonPitches = { -90f, -63.4349f, -31.7175f, 0f, 31.7175f, 63.4349f, 90f };
        private BuildingPlacementSystem _bsys;
        private readonly List<FrameNode> _nodes = new List<FrameNode>();
        private readonly List<FrameBeam> _beams = new List<FrameBeam>();
        private readonly List<FrameFacePanel> _faces = new List<FrameFacePanel>();
        private readonly Dictionary<string, FrameFacePanel> _faceMap = new Dictionary<string, FrameFacePanel>();
        private Transform _root;
        private int _nextNodeId = 1;
        private bool _isStretching;
        private Vector3 _startPos;
        private Vector3 _endPos;
        private float _airLength = 1.5f;
        private FrameAngleSnapMode _angleSnapMode = FrameAngleSnapMode.Free;
        private GameObject _nodeGhost;
        private GameObject _beamGhost;
        private FrameFacePanel _hoveredFace;
        private Material _stickMat;
        private Material _bambooMat;
        private Material _logMat;
        private Material _jointMat;
        private Material _thatchMat;
        public bool IsStretching => _isStretching;
        public bool IsPreviewActive => (_nodeGhost != null && _nodeGhost.activeSelf) || (_beamGhost != null && _beamGhost.activeSelf);
        public FrameAngleSnapMode AngleSnapMode => _angleSnapMode;
        public float CurrentStretchLength => _isStretching ? Vector3.Distance(_startPos, _endPos) : _airLength;
        public int NodeCount => _nodes.Count;
        public int BeamCount => _beams.Count;
        public int FaceCount => _faces.Count;
        public Material ThatchMaterial
        {
            get
            {
                EnsureMaterials();
                return _thatchMat;
            }
        }
        public static bool IsFramePoleItem(ItemType item)
        {
            return item == ItemType.Stick || item == ItemType.BambooWood || item == ItemType.TimberLog;
        }
        public static float GetPoleRadius(ItemType item)
        {
            return item switch
            {
                ItemType.TimberLog => 0.082f,
                ItemType.BambooWood => 0.048f,
                _ => 0.036f
            };
        }
        public static float GetPoleMaxLength(ItemType item)
        {
            return item switch
            {
                ItemType.TimberLog => 4.0f,
                ItemType.BambooWood => 3.4f,
                _ => 2.6f
            };
        }
        private void Awake()
        {
            Instance = this;
            if (_bsys == null) _bsys = GetComponent<BuildingPlacementSystem>();
            EnsureRoot();
            EnsureMaterials();
        }
        public void BindBuildingSystem(BuildingPlacementSystem bsys)
        {
            _bsys = bsys;
            EnsureMaterials();
        }
        private void EnsureRoot()
        {
            if (_root != null) return;
            var go = new GameObject("FreeformFramesRoot");
            go.transform.SetParent(null);
            _root = go.transform;
        }
        private void EnsureMaterials()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_stickMat == null) _stickMat = MakeLitMat(sh, new Color(0.45f, 0.31f, 0.19f, 1f), 0.18f);
            if (_bambooMat == null) _bambooMat = MakeLitMat(sh, new Color(0.70f, 0.61f, 0.37f, 1f), 0.30f);
            if (_logMat == null) _logMat = MakeLitMat(sh, new Color(0.32f, 0.22f, 0.14f, 1f), 0.14f);
            if (_jointMat == null) _jointMat = MakeLitMat(sh, new Color(0.56f, 0.45f, 0.28f, 1f), 0.12f);
            if (_thatchMat == null) _thatchMat = MakeLitMat(sh, new Color(0.46f, 0.44f, 0.22f, 1f), 0.10f);
        }
        private static Material MakeLitMat(Shader sh, Color col, float smoothness)
        {
            var m = new Material(sh);
            m.SetColor("_BaseColor", col);
            m.color = col;
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }
        private Material GetPoleMat(ItemType item)
        {
            EnsureMaterials();
            return item switch
            {
                ItemType.TimberLog => _logMat,
                ItemType.BambooWood => _bambooMat,
                _ => _stickMat
            };
        }
        private void EnsureGhosts()
        {
            if (_bsys == null) _bsys = FindAnyObjectByType<BuildingPlacementSystem>();
            Material validMat = _bsys != null ? _bsys.GhostValidMaterial : null;
            if (_nodeGhost == null)
            {
                _nodeGhost = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _nodeGhost.name = "FrameNodeGhost";
                var c = _nodeGhost.GetComponent<Collider>();
                if (c != null) Destroy(c);
                var r = _nodeGhost.GetComponent<Renderer>();
                if (validMat != null) r.sharedMaterial = validMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _nodeGhost.transform.localScale = Vector3.one * 0.18f;
                _nodeGhost.SetActive(false);
            }
            if (_beamGhost == null)
            {
                _beamGhost = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _beamGhost.name = "FrameBeamGhost";
                var c = _beamGhost.GetComponent<Collider>();
                if (c != null) Destroy(c);
                var r = _beamGhost.GetComponent<Renderer>();
                if (validMat != null) r.sharedMaterial = validMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _beamGhost.SetActive(false);
            }
        }
        public void AdjustAirLength(float delta)
        {
            _airLength = Mathf.Clamp(_airLength + delta, 0.5f, 4.0f);
        }
        public string GetAngleSnapLabel()
        {
            return _angleSnapMode switch
            {
                FrameAngleSnapMode.Deg15 => "Шаг 15°",
                FrameAngleSnapMode.Pentagon36 => "Додекаэдр 36°",
                _ => "Свободно"
            };
        }
        public void HandleSecondaryClick(IPlayerInteractor player)
        {
            if (_isStretching)
            {
                _isStretching = false;
                HideGhosts();
                if (player != null && player.Tutorial != null) player.Tutorial.ShowToast("Растяжка балки отменена", false);
                return;
            }
            _angleSnapMode = (FrameAngleSnapMode)(((int)_angleSnapMode + 1) % 3);
            if (player != null && player.Tutorial != null)
            {
                player.Tutorial.ShowToast($"Угол каркаса: {GetAngleSnapLabel()}", false);
            }
        }
        public void RefreshPreview(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null)
            {
                HideAll();
                return;
            }
            ItemType item = player.ActiveItem;
            if (IsFramePoleItem(item))
            {
                ClearHoverFace();
                EnsureGhosts();
                float maxLen = GetPoleMaxLength(item);
                Vector3 target = ResolveTargetPoint(aimOrigin, aimDir, _isStretching, _startPos, maxLen);
                _endPos = target;
                Material validMat = _bsys != null ? _bsys.GhostValidMaterial : null;
                Material invalidMat = _bsys != null ? _bsys.GhostInvalidMaterial : null;
                _nodeGhost.transform.position = target;
                _nodeGhost.GetComponent<Renderer>().sharedMaterial = validMat;
                _nodeGhost.SetActive(true);
                if (_isStretching)
                {
                    Vector3 diff = target - _startPos;
                    float len = diff.magnitude;
                    bool valid = len >= 0.35f && len <= maxLen + 0.05f && !HasBeamBetweenPositions(_startPos, target);
                    float rad = GetPoleRadius(item);
                    _beamGhost.transform.position = (_startPos + target) * 0.5f;
                    _beamGhost.transform.rotation = len > 0.01f ? Quaternion.FromToRotation(Vector3.up, diff / len) : Quaternion.identity;
                    _beamGhost.transform.localScale = new Vector3(rad * 2.1f, Mathf.Max(0.05f, len * 0.5f), rad * 2.1f);
                    _beamGhost.GetComponent<Renderer>().sharedMaterial = valid ? validMat : invalidMat;
                    _beamGhost.SetActive(true);
                }
                else
                {
                    _beamGhost.SetActive(false);
                }
                return;
            }
            HideGhosts();
            if (item == ItemType.RawClay || item == ItemType.PlasterMix || item == ItemType.PalmLeaf)
            {
                FrameFacePanel hitFace = RaycastFace(aimOrigin, aimDir, 5.2f);
                if (hitFace != null && !hitFace.IsFilled)
                {
                    if (_hoveredFace != hitFace)
                    {
                        ClearHoverFace();
                        _hoveredFace = hitFace;
                        Material validMat = _bsys != null ? _bsys.GhostValidMaterial : null;
                        _hoveredFace.SetHoverHighlight(true, validMat);
                    }
                    return;
                }
            }
            ClearHoverFace();
        }
        public bool HandlePrimaryClick(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            ItemType item = player.ActiveItem;
            if (!IsFramePoleItem(item)) return false;
            if (player.Inventory.GetCount(item) <= 0)
            {
                if (player.Tutorial != null) player.Tutorial.ShowToast("Нет жердей для каркаса!", true);
                return false;
            }
            float maxLen = GetPoleMaxLength(item);
            Vector3 target = ResolveTargetPoint(aimOrigin, aimDir, _isStretching, _startPos, maxLen);
            if (!_isStretching)
            {
                _startPos = target;
                _endPos = target;
                _isStretching = true;
                return true;
            }
            float len = Vector3.Distance(_startPos, target);
            if (len < 0.35f)
            {
                _isStretching = false;
                HideGhosts();
                return false;
            }
            if (len > maxLen + 0.05f)
            {
                if (player.Tutorial != null) player.Tutorial.ShowToast($"Слишком длинно (макс. {maxLen:F1}м)", true);
                return false;
            }
            FrameBeam beam = PlaceBeamBetweenPoints(_startPos, target, item);
            if (beam == null)
            {
                if (player.Tutorial != null) player.Tutorial.ShowToast("Здесь уже есть балка", true);
                return false;
            }
            player.Inventory.RemoveItem(item, 1);
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop((_startPos + target) * 0.5f);
            _startPos = beam.NodeB.Position;
            if (player.Inventory.GetCount(item) <= 0) _isStretching = false;
            return true;
        }
        public Vector3 ResolveTargetPoint(Vector3 aimOrigin, Vector3 aimDir, bool stretching, Vector3 startPos, float maxLen)
        {
            Vector3 dirNorm = aimDir.normalized;
            FrameNode snapNode = FindNodeNearRay(aimOrigin, dirNorm, stretching ? maxLen + 0.3f : 5.8f, 0.42f, stretching ? startPos : Vector3.positiveInfinity);
            if (snapNode != null) return snapNode.Position;
            if (TryRaycastSolidSkippingPickups(aimOrigin, dirNorm, 5.5f, out RaycastHit hit))
            {
                var hitBeam = hit.collider.GetComponentInParent<FrameBeam>();
                if (hitBeam != null)
                {
                    Vector3 proj = ProjectOntoSegment(hit.point, hitBeam.NodeA.Position, hitBeam.NodeB.Position);
                    if (!stretching || Vector3.Distance(startPos, proj) <= maxLen + 0.25f) return proj;
                }
                if (!stretching) return hit.point;
                if (Vector3.Distance(startPos, hit.point) <= maxLen + 0.05f) return hit.point;
            }
            if (!stretching) return aimOrigin + dirNorm * 2.2f;
            float dist = Mathf.Clamp(_airLength, 0.5f, maxLen);
            Vector3 rawDir = (aimOrigin + dirNorm * 3.0f - startPos);
            if (rawDir.sqrMagnitude < 0.001f) rawDir = dirNorm;
            rawDir.Normalize();
            Vector3 snappedDir = ApplyAngleSnap(rawDir);
            return startPos + snappedDir * dist;
        }
        private Vector3 ApplyAngleSnap(Vector3 dir)
        {
            if (_angleSnapMode == FrameAngleSnapMode.Free) return dir;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
            if (_angleSnapMode == FrameAngleSnapMode.Deg15)
            {
                yaw = Mathf.Round(yaw / 15f) * 15f;
                pitch = Mathf.Round(pitch / 15f) * 15f;
            }
            else
            {
                yaw = Mathf.Round(yaw / 36f) * 36f;
                float bestP = PentagonPitches[0];
                float bestD = Mathf.Abs(pitch - bestP);
                for (int i = 1; i < PentagonPitches.Length; i++)
                {
                    float d = Mathf.Abs(pitch - PentagonPitches[i]);
                    if (d < bestD)
                    {
                        bestD = d;
                        bestP = PentagonPitches[i];
                    }
                }
                pitch = bestP;
            }
            float yr = yaw * Mathf.Deg2Rad;
            float pr = pitch * Mathf.Deg2Rad;
            float cp = Mathf.Cos(pr);
            return new Vector3(Mathf.Sin(yr) * cp, Mathf.Sin(pr), Mathf.Cos(yr) * cp).normalized;
        }
        private FrameNode FindNodeNearRay(Vector3 origin, Vector3 dir, float maxDist, float threshold, Vector3 excludePos)
        {
            FrameNode best = null;
            float bestPerp = threshold;
            for (int i = 0; i < _nodes.Count; i++)
            {
                Vector3 np = _nodes[i].Position;
                if (excludePos.x < 100000f && Vector3.Distance(np, excludePos) < 0.16f) continue;
                Vector3 toN = np - origin;
                float proj = Vector3.Dot(toN, dir);
                if (proj < 0.25f || proj > maxDist) continue;
                float perp = (toN - dir * proj).magnitude;
                if (perp < bestPerp)
                {
                    bestPerp = perp;
                    best = _nodes[i];
                }
            }
            return best;
        }
        private bool HasBeamBetweenPositions(Vector3 a, Vector3 b)
        {
            FrameNode na = FindExistingNode(a, 0.18f);
            FrameNode nb = FindExistingNode(b, 0.18f);
            if (na == null || nb == null || na == nb) return false;
            return AreConnected(na, nb);
        }
        private FrameNode FindExistingNode(Vector3 pos, float tol)
        {
            float tolSq = tol * tol;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if ((_nodes[i].Position - pos).sqrMagnitude <= tolSq) return _nodes[i];
            }
            return null;
        }
        private static bool AreConnected(FrameNode a, FrameNode b)
        {
            for (int i = 0; i < a.Edges.Count; i++)
            {
                if (a.Edges[i].OtherNode(a) == b) return true;
            }
            return false;
        }
        public FrameBeam PlaceBeamBetweenPoints(Vector3 aPos, Vector3 bPos, ItemType item)
        {
            if (Vector3.Distance(aPos, bPos) < 0.25f) return null;
            EnsureRoot();
            EnsureMaterials();
            FrameNode na = GetOrCreateNode(aPos, item);
            FrameNode nb = GetOrCreateNode(bPos, item);
            if (na == nb || AreConnected(na, nb)) return null;
            FrameBeam beam = CreateBeamObject(na, nb, item);
            DetectNewFacesForEdge(na, nb);
            if (!IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote && IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive) IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastFrameBeam(na.Position, nb.Position, item);
            return beam;
        }
        private FrameNode GetOrCreateNode(Vector3 pos, ItemType splitFallbackItem)
        {
            FrameNode existing = FindExistingNode(pos, 0.18f);
            if (existing != null) return existing;
            for (int i = 0; i < _beams.Count; i++)
            {
                FrameBeam bm = _beams[i];
                Vector3 proj = ProjectOntoSegment(pos, bm.NodeA.Position, bm.NodeB.Position);
                if (Vector3.Distance(proj, pos) < 0.16f
                    && Vector3.Distance(proj, bm.NodeA.Position) > 0.22f
                    && Vector3.Distance(proj, bm.NodeB.Position) > 0.22f)
                {
                    return SplitBeamAtPoint(bm, proj, splitFallbackItem);
                }
            }
            return CreateNode(pos);
        }
        private FrameNode CreateNode(Vector3 pos)
        {
            var node = new FrameNode { Id = _nextNodeId++, Position = pos };
            var joint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            joint.name = $"FrameJoint_{node.Id}";
            joint.transform.SetParent(_root, false);
            joint.transform.position = pos;
            joint.transform.localScale = Vector3.one * 0.115f;
            var jc = joint.GetComponent<Collider>();
            if (jc != null) Destroy(jc);
            joint.GetComponent<Renderer>().sharedMaterial = _jointMat;
            node.JointVisual = joint;
            _nodes.Add(node);
            return node;
        }
        private FrameNode SplitBeamAtPoint(FrameBeam oldBeam, Vector3 splitPos, ItemType fallbackItem)
        {
            FrameNode a = oldBeam.NodeA;
            FrameNode b = oldBeam.NodeB;
            ItemType origItem = oldBeam.SourceItem != ItemType.None ? oldBeam.SourceItem : fallbackItem;
            RemoveFacesContainingEdge(a, b);
            a.Edges.Remove(oldBeam);
            b.Edges.Remove(oldBeam);
            _beams.Remove(oldBeam);
            Destroy(oldBeam.gameObject);
            FrameNode mid = CreateNode(splitPos);
            FrameBeam b1 = CreateBeamObject(a, mid, origItem);
            FrameBeam b2 = CreateBeamObject(mid, b, origItem);
            DetectNewFacesForEdge(b1.NodeA, b1.NodeB);
            DetectNewFacesForEdge(b2.NodeA, b2.NodeB);
            return mid;
        }
        private FrameBeam CreateBeamObject(FrameNode a, FrameNode b, ItemType item)
        {
            var go = new GameObject($"FrameBeam_{a.Id}_{b.Id}");
            go.transform.SetParent(_root, false);
            var beam = go.AddComponent<FrameBeam>();
            beam.NodeA = a;
            beam.NodeB = b;
            beam.SourceItem = item;
            beam.Radius = GetPoleRadius(item);
            beam.Owner = this;
            beam.BuildGeometry(GetPoleMat(item));
            a.Edges.Add(beam);
            b.Edges.Add(beam);
            _beams.Add(beam);
            return beam;
        }
        private void DetectNewFacesForEdge(FrameNode startA, FrameNode startB)
        {
            var path = new List<FrameNode>(8) { startB };
            var visited = new HashSet<FrameNode> { startB };
            DfsCycles(startB, startA, path, visited);
        }
        private void DfsCycles(FrameNode current, FrameNode target, List<FrameNode> path, HashSet<FrameNode> visited)
        {
            if (path.Count >= 8) return;
            for (int i = 0; i < current.Edges.Count; i++)
            {
                FrameNode next = current.Edges[i].OtherNode(current);
                if (next == target)
                {
                    if (path.Count >= 2)
                    {
                        var cycle = new List<FrameNode>(path.Count + 1) { target };
                        for (int k = 0; k < path.Count; k++) cycle.Add(path[k]);
                        TryCreateFaceFromCycle(cycle);
                    }
                    continue;
                }
                if (visited.Contains(next)) continue;
                visited.Add(next);
                path.Add(next);
                DfsCycles(next, target, path, visited);
                path.RemoveAt(path.Count - 1);
                visited.Remove(next);
            }
        }
        private void TryCreateFaceFromCycle(List<FrameNode> cycle)
        {
            int n = cycle.Count;
            if (n < 3 || n > 8) return;
            string key = BuildCanonicalKey(cycle);
            if (_faceMap.ContainsKey(key)) return;
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 2; j < n; j++)
                {
                    if (i == 0 && j == n - 1) continue;
                    if (AreConnected(cycle[i], cycle[j])) return;
                }
            }
            Vector3 centroid = Vector3.zero;
            float avgEdge = 0f;
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = cycle[i].Position;
                Vector3 p1 = cycle[(i + 1) % n].Position;
                centroid += p0;
                avgEdge += Vector3.Distance(p0, p1);
                normal.x += (p0.y - p1.y) * (p0.z + p1.z);
                normal.y += (p0.z - p1.z) * (p0.x + p1.x);
                normal.z += (p0.x - p1.x) * (p0.y + p1.y);
            }
            centroid /= n;
            avgEdge /= n;
            if (normal.sqrMagnitude < 0.0001f) return;
            normal.Normalize();
            float maxDist = 0f;
            for (int i = 0; i < n; i++)
            {
                float d = Mathf.Abs(Vector3.Dot(cycle[i].Position - centroid, normal));
                if (d > maxDist) maxDist = d;
            }
            float tol = Mathf.Max(0.22f, avgEdge * 0.16f);
            if (maxDist > tol) return;
            float polyArea = 0f;
            for (int i = 1; i < n - 1; i++)
            {
                polyArea += Vector3.Cross(cycle[i].Position - cycle[0].Position, cycle[i + 1].Position - cycle[0].Position).magnitude * 0.5f;
            }
            if (polyArea < 0.08f) return;
            EnsureRoot();
            var go = new GameObject($"FrameFace_{key}");
            go.transform.SetParent(_root, false);
            go.transform.position = centroid;
            var panel = go.AddComponent<FrameFacePanel>();
            panel.Initialize(cycle, centroid, normal, polyArea, key, this);
            _faces.Add(panel);
            _faceMap[key] = panel;
        }
        private static string BuildCanonicalKey(List<FrameNode> cycle)
        {
            var ids = new int[cycle.Count];
            for (int i = 0; i < cycle.Count; i++) ids[i] = cycle[i].Id;
            System.Array.Sort(ids);
            return string.Join("_", ids);
        }
        private void RemoveFacesContainingEdge(FrameNode a, FrameNode b)
        {
            for (int i = _faces.Count - 1; i >= 0; i--)
            {
                if (_faces[i].ContainsEdge(a, b))
                {
                    var f = _faces[i];
                    if (_hoveredFace == f) _hoveredFace = null;
                    _faceMap.Remove(f.CanonicalKey);
                    _faces.RemoveAt(i);
                    Destroy(f.gameObject);
                }
            }
        }
        public void RemoveBeam(FrameBeam beam)
        {
            if (beam == null) return;
            FrameNode a = beam.NodeA;
            FrameNode b = beam.NodeB;
            RemoveFacesContainingEdge(a, b);
            if (a != null) a.Edges.Remove(beam);
            if (b != null) b.Edges.Remove(beam);
            _beams.Remove(beam);
            Destroy(beam.gameObject);
            CleanupOrphanNode(a);
            CleanupOrphanNode(b);
            if (_isStretching && a != null && Vector3.Distance(_startPos, a.Position) < 0.05f && a.Edges.Count == 0) _isStretching = false;
        }
        private void CleanupOrphanNode(FrameNode node)
        {
            if (node == null || node.Edges.Count > 0) return;
            if (node.JointVisual != null) Destroy(node.JointVisual);
            _nodes.Remove(node);
        }
        public void ClearAll()
        {
            _isStretching = false;
            _hoveredFace = null;
            for (int i = _faces.Count - 1; i >= 0; i--) if (_faces[i] != null) Destroy(_faces[i].gameObject);
            for (int i = _beams.Count - 1; i >= 0; i--) if (_beams[i] != null) Destroy(_beams[i].gameObject);
            for (int i = _nodes.Count - 1; i >= 0; i--) if (_nodes[i].JointVisual != null) Destroy(_nodes[i].JointVisual);
            _faces.Clear();
            _faceMap.Clear();
            _beams.Clear();
            _nodes.Clear();
            _nextNodeId = 1;
            HideGhosts();
        }
        public void ExportState(List<SavedFrameNodeData> nodes, List<SavedFrameBeamData> beams, List<SavedFrameFaceData> faces)
        {
            if (nodes != null)
            {
                for (int i = 0; i < _nodes.Count; i++)
                {
                    var n = _nodes[i];
                    if (n == null) continue;
                    nodes.Add(new SavedFrameNodeData { Id = n.Id, X = n.Position.x, Y = n.Position.y, Z = n.Position.z });
                }
            }
            if (beams != null)
            {
                for (int i = 0; i < _beams.Count; i++)
                {
                    var b = _beams[i];
                    if (b == null || b.NodeA == null || b.NodeB == null) continue;
                    beams.Add(new SavedFrameBeamData { NodeAId = b.NodeA.Id, NodeBId = b.NodeB.Id, SourceItem = (int)b.SourceItem });
                }
            }
            if (faces != null)
            {
                for (int i = 0; i < _faces.Count; i++)
                {
                    var f = _faces[i];
                    if (f == null || !f.IsFilled) continue;
                    faces.Add(new SavedFrameFaceData { Key = f.CanonicalKey, FilledClay = f.FilledClay, IsThatch = f.IsThatch, CureState = (int)f.CureState });
                }
            }
        }
        public void ImportState(List<SavedFrameNodeData> nodes, List<SavedFrameBeamData> beams, List<SavedFrameFaceData> faces)
        {
            ClearAll();
            if (nodes == null || nodes.Count == 0 || beams == null || beams.Count == 0) return;
            EnsureRoot();
            EnsureMaterials();
            var idMap = new Dictionary<int, FrameNode>(nodes.Count);
            var faceKeyRemap = new Dictionary<int, int>(nodes.Count);
            for (int i = 0; i < nodes.Count; i++)
            {
                var nd = nodes[i];
                var created = CreateNode(new Vector3(nd.X, nd.Y, nd.Z));
                idMap[nd.Id] = created;
                faceKeyRemap[nd.Id] = created.Id;
            }
            for (int i = 0; i < beams.Count; i++)
            {
                var bd = beams[i];
                if (!idMap.TryGetValue(bd.NodeAId, out var na) || !idMap.TryGetValue(bd.NodeBId, out var nb)) continue;
                if (na == nb || AreConnected(na, nb)) continue;
                CreateBeamObject(na, nb, (ItemType)bd.SourceItem);
                DetectNewFacesForEdge(na, nb);
            }
            if (faces == null || faces.Count == 0) return;
            for (int i = 0; i < faces.Count; i++)
            {
                var fd = faces[i];
                if (string.IsNullOrEmpty(fd.Key)) continue;
                string remappedKey = RemapCanonicalKey(fd.Key, faceKeyRemap);
                if (!_faceMap.TryGetValue(remappedKey, out var panel) || panel == null) continue;
                if (fd.IsThatch)
                {
                    panel.ApplyThatch(ThatchMaterial);
                }
                else if (fd.FilledClay > 0)
                {
                    Material rawMat = _bsys != null ? _bsys.RawClayMaterial : null;
                    panel.AddClay(fd.FilledClay, rawMat);
                    var cs = (ClayCureState)fd.CureState;
                    if (cs == ClayCureState.Plastered && _bsys != null) panel.ApplyPlaster(_bsys.PlasteredMaterial);
                    else if (cs == ClayCureState.Fired && _bsys != null) panel.ApplyFire(_bsys.FiredMaterial);
                    else if (cs == ClayCureState.LimeCoated && _bsys != null) panel.ApplyLimePlaster(_bsys.LimePlasterMaterial);
                }
            }
        }
        private static string RemapCanonicalKey(string oldKey, Dictionary<int, int> map)
        {
            string[] parts = oldKey.Split('_');
            var ids = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i], out int oldId) && map.TryGetValue(oldId, out int newId)) ids[i] = newId;
                else ids[i] = oldId;
            }
            System.Array.Sort(ids);
            return string.Join("_", ids);
        }
        public FrameFacePanel RaycastFace(Vector3 origin, Vector3 dir, float maxDist)
        {
            var hits = Physics.RaycastAll(origin, dir, maxDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float bestSolid = float.MaxValue;
            float bestFace = float.MaxValue;
            FrameFacePanel found = null;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.GetComponentInParent<WorldPickupItem>() != null) continue;
                var face = hits[i].collider.GetComponentInParent<FrameFacePanel>();
                if (face != null)
                {
                    if (hits[i].distance < bestFace)
                    {
                        bestFace = hits[i].distance;
                        found = face;
                    }
                    continue;
                }
                if (hits[i].collider.isTrigger) continue;
                if (hits[i].distance < bestSolid) bestSolid = hits[i].distance;
            }
            if (found != null && bestFace <= bestSolid + 0.15f) return found;
            return null;
        }
        private static bool TryRaycastSolidSkippingPickups(Vector3 origin, Vector3 dir, float maxDist, out RaycastHit bestHit)
        {
            var hits = Physics.RaycastAll(origin, dir, maxDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bestHit = default;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.GetComponentInParent<WorldPickupItem>() != null) continue;
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    bestHit = hits[i];
                    found = true;
                }
            }
            return found;
        }
        private static Vector3 ProjectOntoSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
            return a + ab * t;
        }
        public void HideAll()
        {
            HideGhosts();
            ClearHoverFace();
        }
        private void HideGhosts()
        {
            if (_nodeGhost != null) _nodeGhost.SetActive(false);
            if (_beamGhost != null) _beamGhost.SetActive(false);
        }
        private void ClearHoverFace()
        {
            if (_hoveredFace != null)
            {
                _hoveredFace.SetHoverHighlight(false, null);
                _hoveredFace = null;
            }
        }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
