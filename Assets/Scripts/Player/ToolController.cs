using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Building;
using IndusBuilder.Core;
using IndusBuilder.Inventory;
using IndusBuilder.Networking;
using IndusBuilder.VoxelWorld;
using IndusBuilder.World;

namespace IndusBuilder.Player
{
    public class ToolController : MonoBehaviour
    {
        [SerializeField] private GameObject[] _toolPrefabs = new GameObject[15];
        [SerializeField] private AqueductManager _aqueductManager;
        [SerializeField] private BuildingPlacementSystem _buildingSystem;
        [SerializeField] private Transform _waterSourcePoint;
        private readonly GameObject[] _spawnedModels = new GameObject[15];
        private readonly Dictionary<ItemType, GameObject> _heldGenericModels = new Dictionary<ItemType, GameObject>();
        private static Material _genericHeldFallbackMat;
        private Transform _bucketFillVisual;
        private Light _torchLight;
        private ParticleSystem _torchParticles;
        private bool _torchLit;
        private float _torchBurnAccum;
        private float _torchNoiseSeed;
        private static Material _torchFxMat;
        private static Mesh _torchCubeMesh;
        private Transform _handAnchor;
        public bool IsTorchLit => _torchLit;
        private FirstPersonHandAnimator _handAnim;
        private PlayerToolType _currentTool;
        private ItemType _currentItem = ItemType.None;
        private int _dirtAccum;
        private int _clayAccum;
        private int _sandAccum;
        private int _claySmearCharge;
        private int _limeSmearCharge;
        private DesktopPlayerController _cachedDpc;
        private PlayerRigSwitcher _cachedRig;
        public void Configure(GameObject[] toolPrefabs, AqueductManager aqueductManager, Transform waterSourcePoint)
        {
            _toolPrefabs = toolPrefabs;
            _aqueductManager = aqueductManager;
            _waterSourcePoint = waterSourcePoint;
        }
        public void BindBuildingSystem(BuildingPlacementSystem buildingSystem)
        {
            _buildingSystem = buildingSystem;
        }
        public void BindHandAnchor(Transform handAnchor)
        {
            _handAnchor = handAnchor;
            RebuildHandModels();
            SelectItem(_currentItem);
        }
        public void BindHandAnimator(FirstPersonHandAnimator anim)
        {
            _handAnim = anim;
            if (_handAnim != null)
            {
                _handAnim.EnsureArmsBuilt();
                _handAnchor = _handAnim.ToolMount;
                RebuildHandModels();
                SelectItem(_currentItem);
                _handAnim.SetHeldTool(ResolveToolIndex(_currentItem) >= 0);
            }
        }
        private static int ResolveToolIndex(ItemType item)
        {
            return item switch
            {
                ItemType.DiggingStick => (int)PlayerToolType.DiggingStick,
                ItemType.BambooShovel => (int)PlayerToolType.BambooShovel,
                ItemType.ClayBasket => (int)PlayerToolType.ClayBasket,
                ItemType.ClayJug => (int)PlayerToolType.ClayJug,
                ItemType.ResinTorch => (int)PlayerToolType.ResinTorch,
                ItemType.BambooTrough => (int)PlayerToolType.BambooTrough,
                ItemType.StoneAxe => (int)PlayerToolType.StoneAxe,
                ItemType.ClayBucket => (int)PlayerToolType.ClayBucket,
                ItemType.FlintAxe => (int)PlayerToolType.FlintAxe,
                ItemType.StonePickaxe => (int)PlayerToolType.StonePickaxe,
                ItemType.PlasterTrowel => (int)PlayerToolType.PlasterTrowel,
                ItemType.BambooSpear => (int)PlayerToolType.BambooSpear,
                ItemType.IronAxe => (int)PlayerToolType.IronAxe,
                ItemType.IronPickaxe => (int)PlayerToolType.IronPickaxe,
                ItemType.IronSpear => (int)PlayerToolType.IronSpear,
                _ => -1
            };
        }
        public GameObject GetToolPrefab(ItemType item)
        {
            int idx = ResolveToolIndex(item);
            if (idx >= 0 && _toolPrefabs != null && idx < _toolPrefabs.Length) return _toolPrefabs[idx];
            return null;
        }
        private void RebuildHandModels()
        {
            if (_handAnchor == null) return;
            _heldGenericModels.Clear();
            for (int c = _handAnchor.childCount - 1; c >= 0; c--)
            {
                var ch = _handAnchor.GetChild(c).gameObject;
                if (Application.isPlaying) Destroy(ch);
                else DestroyImmediate(ch);
            }
            for (int i = 0; i < _spawnedModels.Length; i++)
            {
                _spawnedModels[i] = null;
                if (_toolPrefabs != null && i < _toolPrefabs.Length && _toolPrefabs[i] != null)
                {
                    var go = Instantiate(_toolPrefabs[i], _handAnchor);
                    go.transform.localPosition = new Vector3(0.015f, -0.02f, 0.03f);
                    go.transform.localRotation = Quaternion.Euler(10f, 180f, 0f);
                    go.transform.localScale = i == (int)PlayerToolType.BambooTrough ? Vector3.one * 0.25f : Vector3.one * 0.62f;
                    if (i == (int)PlayerToolType.StoneAxe)
                    {
                        go.transform.localPosition = new Vector3(0.024f, -0.15f, -0.015f);
                        go.transform.localRotation = Quaternion.Euler(14f, -18f, 6f);
                        go.transform.localScale = Vector3.one * 0.72f;
                    }
                    else if (i == (int)PlayerToolType.FlintAxe)
                    {
                        go.transform.localPosition = new Vector3(0.024f, -0.08f, -0.015f);
                        go.transform.localRotation = Quaternion.Euler(-14f, 162f, -6f);
                        go.transform.localScale = Vector3.one * 0.72f;
                    }
                    else if (i == (int)PlayerToolType.StonePickaxe)
                    {
                        go.transform.localPosition = new Vector3(0.022f, -0.10f, -0.01f);
                        go.transform.localRotation = Quaternion.Euler(-14f, 166f, -5f);
                        go.transform.localScale = Vector3.one * 0.74f;
                    }
                    else if (i == (int)PlayerToolType.PlasterTrowel)
                    {
                        go.transform.localPosition = new Vector3(0.018f, -0.03f, 0.03f);
                        go.transform.localRotation = Quaternion.Euler(-24f, 168f, -4f);
                        go.transform.localScale = Vector3.one * 0.85f;
                    }
                    else if (i == (int)PlayerToolType.BambooSpear)
                    {
                        go.transform.localPosition = new Vector3(0.016f, -0.01f, 0.045f);
                        go.transform.localRotation = Quaternion.Euler(78f, -6f, 2f);
                        go.transform.localScale = Vector3.one * 0.86f;
                    }
                    else if (i == (int)PlayerToolType.IronAxe)
                    {
                        go.transform.localPosition = new Vector3(0.024f, -0.14f, -0.015f);
                        go.transform.localRotation = Quaternion.Euler(14f, -18f, 6f);
                        go.transform.localScale = Vector3.one * 0.78f;
                    }
                    else if (i == (int)PlayerToolType.IronPickaxe)
                    {
                        go.transform.localPosition = new Vector3(0.022f, -0.10f, -0.01f);
                        go.transform.localRotation = Quaternion.Euler(14f, -14f, 5f);
                        go.transform.localScale = Vector3.one * 0.80f;
                    }
                    else if (i == (int)PlayerToolType.IronSpear)
                    {
                        go.transform.localPosition = new Vector3(0.016f, -0.01f, 0.045f);
                        go.transform.localRotation = Quaternion.Euler(78f, -6f, 2f);
                        go.transform.localScale = Vector3.one * 0.90f;
                    }
                    else if (i == (int)PlayerToolType.BambooShovel)
                    {
                        go.transform.localPosition = new Vector3(0.020f, -0.02f, 0.02f);
                        go.transform.localRotation = Quaternion.Euler(34f, -8f, 4f);
                        go.transform.localScale = Vector3.one * 0.84f;
                    }
                    else if (i == (int)PlayerToolType.DiggingStick)
                    {
                        Quaternion stickRot = Quaternion.Euler(-24f, -8f, 4f);
                        float stickScale = 0.72f;
                        go.transform.localRotation = stickRot;
                        go.transform.localScale = Vector3.one * stickScale;
                        go.transform.localPosition = -(stickRot * new Vector3(0f, 0.56f * stickScale, 0f)) + new Vector3(0.008f, -0.005f, 0.005f);
                    }
                    else if (i == (int)PlayerToolType.ResinTorch)
                    {
                        go.transform.localPosition = new Vector3(0.008f, -0.10f, 0.008f);
                        go.transform.localRotation = Quaternion.Euler(16f, 0f, -4f);
                        go.transform.localScale = Vector3.one * 0.68f;
                    }
                    else if (i == (int)PlayerToolType.ClayJug)
                    {
                        go.transform.localPosition = new Vector3(0.005f, -0.04f, 0.015f);
                        go.transform.localRotation = Quaternion.Euler(8f, 90f, 0f);
                        go.transform.localScale = Vector3.one * 0.68f;
                    }
                    else if (i == (int)PlayerToolType.ClayBasket)
                    {
                        go.transform.localPosition = new Vector3(0.005f, -0.05f, 0.015f);
                        go.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                        go.transform.localScale = Vector3.one * 0.62f;
                    }
                    else if (i == (int)PlayerToolType.ClayBucket)
                    {
                        go.transform.localPosition = new Vector3(0.014f, -0.015f, 0.010f);
                        go.transform.localRotation = Quaternion.Euler(6f, 0f, -3f);
                        go.transform.localScale = Vector3.one * 0.68f;
                        foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                        {
                            if (tr.name == "BucketFill")
                            {
                                _bucketFillVisual = tr;
                                tr.gameObject.SetActive(false);
                                break;
                            }
                        }
                    }
                    foreach (var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (i == (int)PlayerToolType.ResinTorch)
                    {
                        _torchNoiseSeed = Random.Range(0f, 100f);
                        var lgo = new GameObject("TorchFlameLight");
                        lgo.transform.SetParent(go.transform, false);
                        lgo.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                        _torchLight = lgo.AddComponent<Light>();
                        _torchLight.type = LightType.Point;
                        _torchLight.color = new Color(1.0f, 0.62f, 0.24f, 1f);
                        _torchLight.range = 10.5f;
                        _torchLight.intensity = 2.6f;
                        _torchLight.enabled = _torchLit;
                        var pgo = new GameObject("TorchFlameFX");
                        pgo.transform.SetParent(go.transform, false);
                        pgo.transform.localPosition = new Vector3(0f, 0.70f, 0f);
                        pgo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                        _torchParticles = pgo.AddComponent<ParticleSystem>();
                        var main = _torchParticles.main;
                        main.playOnAwake = false;
                        main.loop = true;
                        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.52f);
                        main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);
                        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
                        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.74f, 0.20f, 1f), new Color(0.95f, 0.30f, 0.06f, 1f));
                        main.gravityModifier = -0.35f;
                        var em = _torchParticles.emission;
                        em.rateOverTime = 16f;
                        var shape = _torchParticles.shape;
                        shape.shapeType = ParticleSystemShapeType.Cone;
                        shape.angle = 20f;
                        shape.radius = 0.032f;
                        var pr = pgo.GetComponent<ParticleSystemRenderer>();
                        pr.renderMode = ParticleSystemRenderMode.Mesh;
                        if (_torchCubeMesh == null)
                        {
                            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            _torchCubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                            Destroy(tmp);
                        }
                        if (_torchFxMat == null)
                        {
                            _torchFxMat = CreateSafeMaterial(true, new Color(1.0f, 0.58f, 0.16f, 1f));
                        }
                        pr.mesh = _torchCubeMesh;
                        pr.sharedMaterial = _torchFxMat;
                        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    go.SetActive(false);
                    _spawnedModels[i] = go;
                }
            }
        }
        public void SelectTool(PlayerToolType tool)
        {
            _currentTool = tool;
            for (int i = 0; i < _spawnedModels.Length; i++)
            {
                if (_spawnedModels[i] != null) _spawnedModels[i].SetActive(i == (int)tool);
            }
        }
        public void SelectItem(ItemType item)
        {
            bool changed = item != _currentItem;
            _currentItem = item;
            if (_handAnim != null)
            {
                _handAnim.EnsureArmsBuilt();
                if (_handAnchor != _handAnim.ToolMount)
                {
                    _handAnchor = _handAnim.ToolMount;
                    RebuildHandModels();
                }
            }
            int toolIdx = ResolveToolIndex(item);
            if (toolIdx >= 0) _currentTool = (PlayerToolType)toolIdx;
            GameObject activeGeneric = null;
            if (toolIdx < 0 && item != ItemType.None && _handAnchor != null)
            {
                activeGeneric = GetOrCreateGenericHeldModel(item);
            }
            if (_handAnchor != null)
            {
                for (int c = 0; c < _handAnchor.childCount; c++)
                {
                    var childGo = _handAnchor.GetChild(c).gameObject;
                    bool keep = toolIdx >= 0 ? _spawnedModels[toolIdx] == childGo : (activeGeneric != null && activeGeneric == childGo);
                    childGo.SetActive(keep);
                }
            }
            for (int i = 0; i < _spawnedModels.Length; i++)
            {
                if (_spawnedModels[i] != null) _spawnedModels[i].SetActive(i == toolIdx);
            }
            foreach (var kv in _heldGenericModels)
            {
                if (kv.Value != null) kv.Value.SetActive(activeGeneric != null && kv.Value == activeGeneric);
            }
            if (_handAnim != null)
            {
                _handAnim.SetHeldTool(item != ItemType.None);
                if (changed && item != ItemType.None && Application.isPlaying)
                {
                    _handAnim.TriggerAction(HandActionType.Equip);
                }
            }
        }
        private GameObject GetOrCreateGenericHeldModel(ItemType item)
        {
            if (_heldGenericModels.TryGetValue(item, out var existing) && existing != null) return existing;
            if (_handAnchor == null) return null;
            if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
            GameObject prefab = ItemRegistry.GetDropPrefab(item);
            if (prefab == null && _buildingSystem != null) prefab = _buildingSystem.GetPrefab(item);
            var holder = new GameObject($"Held_{item}");
            holder.transform.SetParent(_handAnchor, false);
            GameObject vis;
            if (prefab != null)
            {
                vis = Instantiate(prefab, holder.transform);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.identity;
                vis.transform.localScale = Vector3.one;
            }
            else
            {
                bool boxShape = ItemRegistry.IsPlaceableBuildItem(item) || item == ItemType.ClayBrick || item == ItemType.ClayWallBlock || item == ItemType.WoodBeam || item == ItemType.Stick || item == ItemType.BambooWood;
                vis = GameObject.CreatePrimitive(boxShape ? PrimitiveType.Cube : PrimitiveType.Sphere);
                vis.transform.SetParent(holder.transform, false);
                vis.transform.localScale = boxShape ? new Vector3(0.18f, 0.14f, 0.22f) : Vector3.one * 0.16f;
                var mr = vis.GetComponent<Renderer>();
                if (mr != null)
                {
                    var mat = CreateSafeMaterial(false, GetItemTintColor(item));
                    mr.sharedMaterial = mat;
                }
            }
            foreach (var col in vis.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            foreach (var rb in vis.GetComponentsInChildren<Rigidbody>(true))
            {
                if (Application.isPlaying) Destroy(rb);
                else DestroyImmediate(rb);
            }
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            bool elongated = item == ItemType.Stick || item == ItemType.BambooWood || item == ItemType.TimberLog || item == ItemType.WoodBeam;
            Bounds b = ComputeLocalMeshBounds(holder.transform);
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float targetSize = elongated ? 0.36f : (ItemRegistry.IsPlaceableBuildItem(item) ? 0.26f : 0.20f);
            if (maxDim > 0.001f)
            {
                float s = Mathf.Clamp(targetSize / maxDim, 0.05f, 3.0f);
                vis.transform.localScale *= s;
                b = ComputeLocalMeshBounds(holder.transform);
            }
            vis.transform.localPosition -= b.center;
            holder.transform.localPosition = elongated ? new Vector3(0.015f, 0.025f, 0.045f) : new Vector3(0.012f, 0.015f, 0.035f);
            holder.transform.localRotation = elongated ? Quaternion.Euler(28f, -18f, 6f) : Quaternion.Euler(8f, -20f, 4f);
            holder.SetActive(false);
            _heldGenericModels[item] = holder;
            return holder;
        }
        public static Bounds ComputeLocalMeshBounds(Transform root)
        {
            var mfs = root.GetComponentsInChildren<MeshFilter>(true);
            Bounds b = new Bounds(Vector3.zero, Vector3.one * 0.16f);
            bool init = false;
            Matrix4x4 w2l = root.worldToLocalMatrix;
            for (int i = 0; i < mfs.Length; i++)
            {
                if (mfs[i] == null || mfs[i].sharedMesh == null) continue;
                var mb = mfs[i].sharedMesh.bounds;
                Matrix4x4 m = w2l * mfs[i].transform.localToWorldMatrix;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3(sx, sy, sz));
                            Vector3 p = m.MultiplyPoint3x4(corner);
                            if (!init)
                            {
                                b = new Bounds(p, Vector3.zero);
                                init = true;
                            }
                            else b.Encapsulate(p);
                        }
                    }
                }
            }
            return b;
        }
        public static Material CreateSafeMaterial(bool unlit, Color col)
        {
            Shader sh = unlit
                ? (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default"))
                : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default"));
            Material m;
            if (sh != null)
            {
                m = new Material(sh);
            }
            else
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var tr = tmp.GetComponent<Renderer>();
                m = tr != null && tr.sharedMaterial != null ? new Material(tr.sharedMaterial) : new Material(Shader.Find("Hidden/InternalErrorShader"));
                if (Application.isPlaying) Object.Destroy(tmp);
                else Object.DestroyImmediate(tmp);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
            return m;
        }
        public static Color GetItemTintColor(ItemType item)
        {
            return item switch
            {
                ItemType.RawClay => new Color(0.62f, 0.32f, 0.18f, 1f),
                ItemType.PlasterMix => new Color(0.58f, 0.39f, 0.24f, 1f),
                ItemType.LimePlaster => new Color(0.90f, 0.89f, 0.85f, 1f),
                ItemType.Dirt => new Color(0.32f, 0.23f, 0.15f, 1f),
                ItemType.Sand => new Color(0.80f, 0.70f, 0.48f, 1f),
                ItemType.Stone => new Color(0.46f, 0.47f, 0.48f, 1f),
                ItemType.IronOre => new Color(0.56f, 0.33f, 0.22f, 1f),
                ItemType.IronIngot => new Color(0.62f, 0.66f, 0.70f, 1f),
                ItemType.SulfurOre => new Color(0.82f, 0.72f, 0.22f, 1f),
                ItemType.Charcoal => new Color(0.14f, 0.14f, 0.15f, 1f),
                ItemType.PalmLeaf => new Color(0.34f, 0.52f, 0.20f, 1f),
                ItemType.RawMeat => new Color(0.72f, 0.24f, 0.22f, 1f),
                ItemType.CookedMeat => new Color(0.44f, 0.24f, 0.14f, 1f),
                ItemType.RawFish => new Color(0.56f, 0.64f, 0.70f, 1f),
                ItemType.TropicalBerry => new Color(0.66f, 0.16f, 0.24f, 1f),
                _ => new Color(0.60f, 0.45f, 0.28f, 1f)
            };
        }
        private void Update()
        {
            if (!Application.isPlaying) return;
            bool torchHeldAndLit = _currentItem == ItemType.ResinTorch && _torchLit && _torchLight != null;
            if (torchHeldAndLit)
            {
                if (_cachedDpc == null) _cachedDpc = Object.FindAnyObjectByType<DesktopPlayerController>();
                if (_cachedDpc != null && VoxelWorldManager.IsUnderwater(_cachedDpc.transform.position.x, _cachedDpc.transform.position.z) && _cachedDpc.transform.position.y < VoxelWorldManager.WaterLevelY - 0.1f)
                {
                    _torchLit = false;
                    if (_cachedRig == null) _cachedRig = Object.FindAnyObjectByType<PlayerRigSwitcher>();
                    if (_cachedRig != null && _cachedRig.Tutorial != null) _cachedRig.Tutorial.ShowToast("Факел погас в воде", true);
                    torchHeldAndLit = false;
                }
            }
            if (_torchLight != null) _torchLight.enabled = torchHeldAndLit;
            if (_torchParticles != null)
            {
                if (torchHeldAndLit && !_torchParticles.isPlaying) _torchParticles.Play();
                else if (!torchHeldAndLit && _torchParticles.isPlaying) _torchParticles.Stop();
            }
            if (torchHeldAndLit)
            {
                float n = Mathf.PerlinNoise(Time.time * 8.2f, _torchNoiseSeed);
                _torchLight.intensity = 2.2f + n * 1.15f;
                _torchBurnAccum += Time.deltaTime * 0.55f;
                if (_torchBurnAccum >= 2.0f)
                {
                    _torchBurnAccum -= 2.0f;
                    if (_cachedRig == null) _cachedRig = Object.FindAnyObjectByType<PlayerRigSwitcher>();
                    if (_cachedRig != null)
                    {
                        ConsumeToolDurability(_cachedRig, 2.0f);
                        if (_cachedRig.ActiveItem != ItemType.ResinTorch) _torchLit = false;
                    }
                }
            }
        }
        public bool ToggleTorchIgnite(IPlayerInteractor player)
        {
            if (_currentItem != ItemType.ResinTorch) return false;
            _torchLit = !_torchLit;
            if (_torchLight != null) _torchLight.enabled = _torchLit;
            if (_torchParticles != null)
            {
                if (_torchLit) _torchParticles.Play();
                else _torchParticles.Stop();
            }
            if (_handAnim != null && !_handAnim.IsActionBusy) _handAnim.TriggerAction(HandActionType.TorchSweep);
            if (player != null && player.Tutorial != null)
            {
                player.Tutorial.ShowToast(_torchLit ? "Факел зажжён" : "Факел потушен", false);
            }
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(transform.position);
            return true;
        }
        public bool TryPlantTorch(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null || player.ActiveItem != ItemType.ResinTorch) return false;
            if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
            if (_buildingSystem == null) return false;
            if (!TryRaycastTerrain(aimOrigin, aimDir, 4.5f, out RaycastHit hit) || hit.normal.y < 0.45f) return false;
            var go = _buildingSystem.SpawnStandingTorch(hit.point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            if (go == null) return false;
            player.Inventory.RemoveItem(ItemType.ResinTorch, 1);
            _torchLit = false;
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(hit.point);
            if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastPlaceStandingTorch(hit.point, go.transform.eulerAngles.y);
            return true;
        }
        public bool RequestClayPlace(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return ExecuteClayPlace(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            return _handAnim.TriggerAction(HandActionType.SculptClay, () => ExecuteClayPlace(player, aimOrigin, aimDir));
        }
        public bool RequestClaySmear(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return ExecuteClaySmear(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            return _handAnim.TriggerAction(HandActionType.SmearClay, () => ExecuteClaySmear(player, aimOrigin, aimDir));
        }
        public bool ExecuteClayPlace(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            ItemType clayItem = player.Inventory.GetCount(ItemType.PlasterMix) > 0 ? ItemType.PlasterMix : ItemType.RawClay;
            if (player.Inventory.GetCount(clayItem) <= 0)
            {
                return false;
            }
            if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
            if (FreeformFrameSystem.Instance != null)
            {
                var hitFace = FreeformFrameSystem.Instance.RaycastFace(aimOrigin, aimDir, 5.2f);
                if (hitFace != null && !hitFace.IsThatch && !hitFace.IsFullClay)
                {
                    if (hitFace.AddClay(1, _buildingSystem != null ? _buildingSystem.RawClayMaterial : null))
                    {
                        player.Inventory.RemoveItem(clayItem, 1);
                        if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(hitFace.Centroid);
                        if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastFrameFace(hitFace.Centroid, 1);
                        return true;
                    }
                    return false;
                }
            }
            if (!Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 5.2f)) return false;
            var frame = hit.collider.GetComponentInParent<StickFramePiece>();
            if (frame != null)
            {
                if (frame.AddClay(1))
                {
                    player.Inventory.RemoveItem(clayItem, 1);
                    if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(hit.point);
                    if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastPieceMod(frame.transform.position, 1);
                    return true;
                }
                return false;
            }
            var mold = hit.collider.GetComponentInParent<ClayMoldStation>();
            if (mold != null) return mold.Interact(player);
            if (player.VoxelWorld == null) return false;
            Vector3 placePos = hit.point + hit.normal * 0.14f;
            float baseGround = VoxelWorldManager.EvaluateTerrainHeight(placePos.x, placePos.z);
            bool isPatchingHole = placePos.y <= baseGround + 0.18f;
            bool touchesStructure = false;
            var nearCols = Physics.OverlapSphere(placePos, 0.95f);
            for (int i = 0; i < nearCols.Length; i++)
            {
                if (nearCols[i].GetComponentInParent<StickFramePiece>() != null
                    || nearCols[i].GetComponentInParent<FrameBeam>() != null
                    || nearCols[i].GetComponentInParent<ClayBuildPiece>() != null)
                {
                    touchesStructure = true;
                    break;
                }
            }
            if (!isPatchingHole && !touchesStructure)
            {
                return false;
            }
            var res = player.VoxelWorld.ApplyOp(new VoxelOp(placePos, 0.40f, 0.95f, VoxelOpMode.AddClay, VoxelMaterialType.RawClay));
            if (res.ModifiedVoxels > 0)
            {
                player.Inventory.RemoveItem(clayItem, 1);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(placePos);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastVoxelOp(placePos, 0.40f, 0.95f, VoxelOpMode.AddClay, VoxelMaterialType.RawClay);
                return true;
            }
            return false;
        }
        private static void ConsumeToolDurability(IPlayerInteractor player, float wear)
        {
            if (player == null || player.Inventory == null) return;
            if (player.Inventory.DamageActiveTool(wear, out string brokenName))
            {
                if (player.Tutorial != null) player.Tutorial.ShowToast($"Инструмент сломался: {brokenName}", true);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayToolBreak(player.HandAnchor != null ? player.HandAnchor.position : Vector3.zero);
            }
        }
        public bool RequestPlantTorch(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return TryPlantTorch(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            return _handAnim.TriggerAction(HandActionType.PlaceBuild, () => TryPlantTorch(player, aimOrigin, aimDir));
        }
        public bool RequestConsumeEdible(IPlayerInteractor player)
        {
            if (player == null || player.Inventory == null || !ItemRegistry.IsEdibleItem(player.ActiveItem)) return false;
            ItemType item = player.ActiveItem;
            if (_handAnim == null) return player.Inventory.ConsumeEdible(item);
            if (_handAnim.IsActionBusy) return false;
            return _handAnim.TriggerAction(HandActionType.Consume, () => player.Inventory.ConsumeEdible(item));
        }
        public bool RequestPlaceBuild(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            bool ok = ExecutePrimary(player, aimOrigin, aimDir);
            if (ok && _handAnim != null && !_handAnim.IsActionBusy) _handAnim.TriggerAction(HandActionType.PlaceBuild);
            return ok;
        }
        public bool RequestThatchPlace(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return ExecuteThatchPlace(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            return _handAnim.TriggerAction(HandActionType.PlaceBuild, () => ExecuteThatchPlace(player, aimOrigin, aimDir));
        }
        public bool RequestDumpClump(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return DumpMergedClump(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            return _handAnim.TriggerAction(HandActionType.PlaceBuild, () => DumpMergedClump(player, aimOrigin, aimDir));
        }
        public bool RequestDirtPlace(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return ExecuteDirtPlace(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            return _handAnim.TriggerAction(HandActionType.PlaceBuild, () => ExecuteDirtPlace(player, aimOrigin, aimDir));
        }
        public bool ExecuteDirtPlace(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null || player.VoxelWorld == null) return false;
            if (player.Inventory.GetCount(ItemType.Dirt) <= 0) return false;
            if (!TryRaycastTerrain(aimOrigin, aimDir, 5.2f, out RaycastHit hit)) return false;
            Vector3 placePos = hit.point + hit.normal * 0.14f;
            var res = player.VoxelWorld.ApplyOp(new VoxelOp(placePos, 0.44f, 0.95f, VoxelOpMode.AddClay, VoxelMaterialType.Topsoil));
            if (res.ModifiedVoxels > 0)
            {
                player.Inventory.RemoveItem(ItemType.Dirt, 1);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(placePos);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastVoxelOp(placePos, 0.44f, 0.95f, VoxelOpMode.AddClay, VoxelMaterialType.Topsoil);
                return true;
            }
            return false;
        }
        public bool RequestTrowelLime(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return ExecuteTrowelLime(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            return _handAnim.TriggerAction(HandActionType.TrowelSmear, () => ExecuteTrowelLime(player, aimOrigin, aimDir));
        }
        public bool ExecuteTrowelLime(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            if (!Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 5.4f)) return false;
            if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
            if (_buildingSystem == null) return false;
            if (_limeSmearCharge <= 0)
            {
                if (player.Inventory.GetCount(ItemType.LimePlaster) <= 0)
                {
                    return false;
                }
                player.Inventory.RemoveItem(ItemType.LimePlaster, 1);
                _limeSmearCharge = 6;
            }
            bool didWork = false;
            var hitFace = hit.collider.GetComponentInParent<FrameFacePanel>();
            if (hitFace != null && hitFace.IsFullClay) didWork = hitFace.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
            var frame = hit.collider.GetComponentInParent<StickFramePiece>();
            if (!didWork && frame != null && frame.IsFull) didWork = frame.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
            var piece = hit.collider.GetComponentInParent<ClayBuildPiece>();
            if (!didWork && piece != null) didWork = piece.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
            if (didWork)
            {
                _limeSmearCharge--;
                ConsumeToolDurability(player, 1.2f);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(hit.point);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive)
                {
                    if (hitFace != null && hitFace.IsFullClay) CoopNetworkManager.Instance.BroadcastFrameFace(hitFace.Centroid, 4);
                    else if (frame != null) CoopNetworkManager.Instance.BroadcastPieceMod(frame.transform.position, 3);
                    else if (piece != null) CoopNetworkManager.Instance.BroadcastPieceMod(piece.transform.position, 3);
                }
                return true;
            }
            return false;
        }
        public bool RequestLimeSmear(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return ExecuteLimeSmear(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            return _handAnim.TriggerAction(HandActionType.SmearClay, () => ExecuteLimeSmear(player, aimOrigin, aimDir));
        }
        public bool ExecuteLimeSmear(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            if (!Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 5.2f)) return false;
            if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
            if (_buildingSystem == null) return false;
            if (_limeSmearCharge <= 0)
            {
                if (player.Inventory.GetCount(ItemType.LimePlaster) <= 0)
                {
                    return false;
                }
                player.Inventory.RemoveItem(ItemType.LimePlaster, 1);
                _limeSmearCharge = 3;
            }
            bool didWork = false;
            var hitFace = hit.collider.GetComponentInParent<FrameFacePanel>();
            if (hitFace != null && hitFace.IsFullClay) didWork = hitFace.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
            var frame = hit.collider.GetComponentInParent<StickFramePiece>();
            if (!didWork && frame != null && frame.IsFull) didWork = frame.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
            var piece = hit.collider.GetComponentInParent<ClayBuildPiece>();
            if (!didWork && piece != null) didWork = piece.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
            if (didWork)
            {
                _limeSmearCharge--;
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(hit.point);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive)
                {
                    if (hitFace != null && hitFace.IsFullClay) CoopNetworkManager.Instance.BroadcastFrameFace(hitFace.Centroid, 4);
                    else if (frame != null) CoopNetworkManager.Instance.BroadcastPieceMod(frame.transform.position, 3);
                    else if (piece != null) CoopNetworkManager.Instance.BroadcastPieceMod(piece.transform.position, 3);
                }
                return true;
            }
            return false;
        }
        public bool ExecuteClaySmear(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            if (!Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 5.2f)) return false;
            if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
            if (_claySmearCharge <= 0)
            {
                ItemType clayItem = player.Inventory.GetCount(ItemType.PlasterMix) > 0 ? ItemType.PlasterMix : ItemType.RawClay;
                if (player.Inventory.GetCount(clayItem) <= 0)
                {
                    return false;
                }
                player.Inventory.RemoveItem(clayItem, 1);
                _claySmearCharge = player.ActiveItem == ItemType.PlasterTrowel ? 6 : 3;
            }
            bool didWork = false;
            var hitFace = hit.collider.GetComponentInParent<FrameFacePanel>();
            if (hitFace != null && hitFace.IsFullClay && _buildingSystem != null)
            {
                didWork = hitFace.ApplyPlaster(_buildingSystem.PlasteredMaterial);
            }
            var frame = hit.collider.GetComponentInParent<StickFramePiece>();
            if (!didWork && frame != null && frame.IsFull && _buildingSystem != null)
            {
                didWork = frame.ApplyPlaster(_buildingSystem.PlasteredMaterial);
            }
            var piece = hit.collider.GetComponentInParent<ClayBuildPiece>();
            if (!didWork && piece != null && _buildingSystem != null)
            {
                didWork = piece.ApplyPlaster(_buildingSystem.PlasteredMaterial);
            }
            if (!didWork && player.VoxelWorld != null)
            {
                var res = player.VoxelWorld.ApplyOp(new VoxelOp(hit.point, 0.52f, 0.95f, VoxelOpMode.Plaster, VoxelMaterialType.PlasteredClay));
                didWork = res.PlasteredVoxels > 0;
            }
            if (didWork)
            {
                _claySmearCharge--;
                if (player.ActiveItem == ItemType.PlasterTrowel) ConsumeToolDurability(player, 1.2f);
                else if (player.ActiveItem == ItemType.ClayBasket) ConsumeToolDurability(player, 1.0f);
                if (player.Tutorial != null) player.Tutorial.NotifyPlastered(4);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive)
                {
                    if (hitFace != null && hitFace.IsFullClay) CoopNetworkManager.Instance.BroadcastFrameFace(hitFace.Centroid, 3);
                    else if (frame != null && frame.IsFull) CoopNetworkManager.Instance.BroadcastPieceMod(frame.transform.position, 2);
                    else if (piece != null) CoopNetworkManager.Instance.BroadcastPieceMod(piece.transform.position, 2);
                    else CoopNetworkManager.Instance.BroadcastVoxelOp(hit.point, 0.52f, 0.95f, VoxelOpMode.Plaster, VoxelMaterialType.PlasteredClay);
                }
                return true;
            }
            return false;
        }
        public bool RequestPrimary(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return ExecutePrimary(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            HandActionType action = ResolvePrimaryAction(player, aimOrigin, aimDir);
            if (action == HandActionType.None) return false;
            if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastSwing(action);
            return _handAnim.TriggerAction(action, () => PerformPrimaryImpact(player, aimOrigin, aimDir));
        }
        private HandActionType ResolvePrimaryAction(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            float reach = player.ActiveItem == ItemType.IronSpear ? 5.4f : (player.ActiveItem == ItemType.BambooSpear ? 4.9f : 4.6f);
            if (Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, reach))
            {
                var remotePlayer = hit.collider.GetComponentInParent<RemotePlayerAvatar>();
                if (remotePlayer != null)
                {
                    return ItemRegistry.IsSpearItem(player.ActiveItem) ? HandActionType.SpearThrust : (ItemRegistry.IsAxeItem(player.ActiveItem) ? HandActionType.AxeChop : HandActionType.BareHandGather);
                }
                var tree = hit.collider.GetComponentInParent<HarvestableTree>();
                if (tree != null)
                {
                    if (!ItemRegistry.IsAxeItem(player.ActiveItem))
                    {
                        return HandActionType.None;
                    }
                    return HandActionType.AxeChop;
                }
                var animal = hit.collider.GetComponentInParent<WildlifeAgent>();
                if (animal != null)
                {
                    return ItemRegistry.IsSpearItem(player.ActiveItem) ? HandActionType.SpearThrust : (ItemRegistry.IsAxeItem(player.ActiveItem) ? HandActionType.AxeChop : HandActionType.BareHandGather);
                }
                var node = hit.collider.GetComponentInParent<HarvestableResourceNode>();
                if (node != null)
                {
                    if (node.IsOreNode)
                    {
                        if (!ItemRegistry.IsPickaxeItem(player.ActiveItem))
                        {
                            return HandActionType.None;
                        }
                        return HandActionType.RockMine;
                    }
                    if (node.Kind == ResourceNodeKind.Boulder)
                    {
                        if (!ItemRegistry.IsRockTool(player.ActiveItem))
                        {
                            return HandActionType.None;
                        }
                        return HandActionType.RockMine;
                    }
                    if (ItemRegistry.IsSpearItem(player.ActiveItem)) return HandActionType.SpearThrust;
                    return ItemRegistry.IsAxeItem(player.ActiveItem) ? HandActionType.AxeChop : HandActionType.BareHandGather;
                }
            }
            if (ItemRegistry.IsEdibleItem(player.ActiveItem)) return HandActionType.Consume;
            return player.ActiveItem switch
            {
                ItemType.StoneAxe => HandActionType.AxeChop,
                ItemType.FlintAxe => HandActionType.AxeChop,
                ItemType.IronAxe => HandActionType.AxeChop,
                ItemType.StonePickaxe => HandActionType.RockMine,
                ItemType.IronPickaxe => HandActionType.RockMine,
                ItemType.PlasterTrowel => HandActionType.TrowelSmear,
                ItemType.BambooSpear => HandActionType.SpearThrust,
                ItemType.IronSpear => HandActionType.SpearThrust,
                ItemType.BambooShovel => HandActionType.DigShovel,
                ItemType.DiggingStick => HandActionType.DigStick,
                ItemType.ClayBasket => HandActionType.SculptClay,
                ItemType.PlasterMix => HandActionType.SculptClay,
                ItemType.ClayJug => IsNearWaterPoint(aimOrigin + aimDir * 2.2f) ? HandActionType.ScoopWater : HandActionType.Consume,
                ItemType.ResinTorch => HandActionType.TorchSweep,
                ItemType.BambooTrough => HandActionType.PlaceBuild,
                ItemType.ClayBucket => HandActionType.ScoopWater,
                _ => HandActionType.BareHandGather
            };
        }
        private bool PerformPrimaryImpact(IPlayerInteractor player, Vector3 fallbackOrigin, Vector3 fallbackDir)
        {
            Vector3 origin = fallbackOrigin;
            Vector3 dir = fallbackDir;
            Camera cam = Camera.main;
            if (cam != null)
            {
                origin = cam.transform.position;
                dir = cam.transform.forward;
            }
            return ExecutePrimary(player, origin, dir);
        }
        public bool ExecuteThatchPlace(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            if (player.Inventory.GetCount(ItemType.PalmLeaf) < 2)
            {
                return false;
            }
            if (FreeformFrameSystem.Instance == null) return false;
            var face = FreeformFrameSystem.Instance.RaycastFace(aimOrigin, aimDir, 5.2f);
            if (face == null || face.IsFilled) return false;
            if (face.ApplyThatch(FreeformFrameSystem.Instance.ThatchMaterial))
            {
                player.Inventory.RemoveItem(ItemType.PalmLeaf, 2);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(face.Centroid);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastFrameFace(face.Centroid, 2);
                return true;
            }
            return false;
        }
        public bool ExecutePrimary(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (FreeformFrameSystem.IsFramePoleItem(player.ActiveItem))
            {
                return FreeformFrameSystem.Instance != null && FreeformFrameSystem.Instance.HandlePrimaryClick(player, aimOrigin, aimDir);
            }
            if (ItemRegistry.IsEdibleItem(player.ActiveItem) && player.Inventory != null)
            {
                return player.Inventory.ConsumeEdible(player.ActiveItem);
            }
            if (ItemRegistry.IsPlaceableBuildItem(player.ActiveItem))
            {
                if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
                return _buildingSystem != null && _buildingSystem.TryPlaceCurrent(player, aimOrigin, aimDir);
            }
            if (player.ActiveItem == ItemType.ClayBucket)
            {
                if (Physics.Raycast(aimOrigin, aimDir, out RaycastHit mHit, 5.2f))
                {
                    var mStation = mHit.collider.GetComponentInParent<ClayMoldStation>();
                    if (mStation != null)
                    {
                        bool anyFilled = false;
                        while ((mStation.State == MoldState.Empty || mStation.State == MoldState.Filling) && mStation.Interact(player))
                        {
                            anyFilled = true;
                        }
                        SyncBucketVisual(player.Inventory);
                        return anyFilled;
                    }
                }
                if (!TryRaycastTerrain(aimOrigin, aimDir, 5.2f, out RaycastHit sHit)) return false;
                return ScoopNearbyClumps(player, sHit.point, BuildingPlacementSystem.BucketScoopRadius);
            }
            if (player.VoxelWorld == null) return false;
            RaycastHit hit;
            if (ItemRegistry.IsDigTool(player.ActiveItem))
            {
                if (!TryRaycastTerrain(aimOrigin, aimDir, 5.4f, out hit)) return false;
            }
            else if (!Physics.Raycast(aimOrigin, aimDir, out hit, player.ActiveItem == ItemType.IronSpear ? 5.4f : (player.ActiveItem == ItemType.BambooSpear ? 4.9f : 5.2f)))
            {
                return false;
            }
            var mold = hit.collider.GetComponentInParent<ClayMoldStation>();
            if (mold != null)
            {
                if (player.ActiveItem == ItemType.ResinTorch)
                {
                    if (!_torchLit)
                    {
                        return false;
                    }
                    mold.AccelerateDrying(2.5f);
                    ConsumeToolDurability(player, 2.5f);
                    return true;
                }
                if (player.ActiveItem == ItemType.RawClay || player.ActiveItem == ItemType.PlasterMix || player.ActiveItem == ItemType.ClayBasket)
                {
                    return mold.Interact(player);
                }
            }
            var buildPiece = hit.collider.GetComponentInParent<ClayBuildPiece>();
            if (buildPiece != null)
            {
                if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
                if (player.ActiveItem == ItemType.ClayBasket || player.ActiveItem == ItemType.PlasterMix)
                {
                    if (_buildingSystem == null) return false;
                    return ExecuteClaySmear(player, aimOrigin, aimDir);
                }
                if (player.ActiveItem == ItemType.ResinTorch)
                {
                    if (!_torchLit)
                    {
                        return false;
                    }
                    bool changed = _buildingSystem != null && buildPiece.ApplyFire(_buildingSystem.FiredMaterial);
                    if (changed)
                    {
                        ConsumeToolDurability(player, 2.5f);
                        if (player.Tutorial != null) player.Tutorial.NotifyFired(4);
                        if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastPieceMod(buildPiece.transform.position, 4);
                    }
                    return changed;
                }
            }
            var tree = hit.collider.GetComponentInParent<HarvestableTree>();
            if (tree != null)
            {
                if (!ItemRegistry.IsAxeItem(player.ActiveItem))
                {
                    return false;
                }
                bool isIron = player.ActiveItem == ItemType.IronAxe;
                bool isFlint = player.ActiveItem == ItemType.FlintAxe;
                float dmg = isIron ? 64f : (isFlint ? 42f : 26f);
                tree.TakeChopDamage(dmg, hit.point, aimDir);
                ConsumeToolDurability(player, isIron ? 1.4f : (isFlint ? 1.8f : 2.4f));
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastTreeHit(tree.transform.position, dmg, hit.point, aimDir);
                return true;
            }
            var remoteP = hit.collider.GetComponentInParent<RemotePlayerAvatar>();
            if (remoteP != null)
            {
                float dmg = player.ActiveItem switch
                {
                    ItemType.IronSpear => 34f,
                    ItemType.BambooSpear => 22f,
                    ItemType.IronAxe => 28f,
                    ItemType.FlintAxe => 20f,
                    ItemType.StoneAxe => 16f,
                    ItemType.IronPickaxe => 18f,
                    ItemType.StonePickaxe => 13f,
                    ItemType.BambooShovel => 11f,
                    ItemType.ResinTorch => _torchLit ? 14f : 8f,
                    _ => 7f
                };
                remoteP.PlayHitReaction();
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop(hit.point);
                if (ItemRegistry.IsSpearItem(player.ActiveItem) || ItemRegistry.IsAxeItem(player.ActiveItem) || ItemRegistry.IsPickaxeItem(player.ActiveItem)) ConsumeToolDurability(player, 1.2f);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastPlayerHit(remoteP.PeerId, dmg, aimOrigin, player.ActiveItem);
                return true;
            }
            var animal = hit.collider.GetComponentInParent<WildlifeAgent>();
            if (animal != null)
            {
                float dmg = player.ActiveItem switch
                {
                    ItemType.IronSpear => 62f,
                    ItemType.BambooSpear => 36f,
                    ItemType.IronAxe => 44f,
                    ItemType.FlintAxe => 30f,
                    ItemType.StoneAxe => 22f,
                    _ => 9f
                };
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.Instance != null && CoopNetworkManager.Instance.Role == CoopRole.Client)
                {
                    CoopNetworkManager.Instance.BroadcastAnimalHit(animal.NetId, dmg, aimDir);
                    animal.PlayClientHitRecoil();
                }
                else
                {
                    animal.TakeHit(dmg, aimDir);
                }
                if (ItemRegistry.IsSpearItem(player.ActiveItem) || ItemRegistry.IsAxeItem(player.ActiveItem)) ConsumeToolDurability(player, 1.5f);
                return true;
            }
            var node = hit.collider.GetComponentInParent<HarvestableResourceNode>();
            if (node != null)
            {
                if (!node.TryHarvest(player.ActiveItem, hit.point, aimDir, out _))
                {
                    return false;
                }
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastNodeHit(node.transform.position, player.ActiveItem, hit.point, aimDir);
                if (node.IsRockOrOre) ConsumeToolDurability(player, ItemRegistry.IsPickaxeItem(player.ActiveItem) ? 1.6f : 2.2f);
                else if (ItemRegistry.IsSpearItem(player.ActiveItem)) ConsumeToolDurability(player, 1.0f);
                return true;
            }
            switch (player.ActiveItem)
            {
                case ItemType.DiggingStick:
                case ItemType.BambooShovel:
                case ItemType.StonePickaxe:
                case ItemType.IronPickaxe:
                {
                    if (player.VoxelWorld.CheckDigPermission(hit.point, out string reason) != DigPermission.Allowed)
                    {
                        if (player.Tutorial != null) player.Tutorial.ShowToast(reason, true);
                        return false;
                    }
                    bool isShovel = player.ActiveItem == ItemType.BambooShovel;
                    bool isIronPick = player.ActiveItem == ItemType.IronPickaxe;
                    bool isPick = ItemRegistry.IsPickaxeItem(player.ActiveItem);
                    VoxelOpResult res;
                    if (player.DigMode == ShovelDigMode.FlatCut)
                    {
                        Vector3 half = isIronPick ? new Vector3(0.44f, 0.28f, 0.44f) : (isShovel ? new Vector3(0.46f, 0.28f, 0.46f) : (isPick ? new Vector3(0.38f, 0.26f, 0.38f) : new Vector3(0.30f, 0.20f, 0.30f)));
                        float yaw = _buildingSystem != null ? _buildingSystem.GetDigYaw(aimDir) : Mathf.Round(Mathf.Atan2(aimDir.x, aimDir.z) * Mathf.Rad2Deg / 15f) * 15f;
                        Vector3 boxCenter = hit.point - Vector3.up * 0.18f;
                        float flatStrength = isIronPick ? 1.90f : (isShovel ? 1.85f : (isPick ? 1.75f : 1.35f));
                        res = player.VoxelWorld.ApplyOp(new VoxelOp(boxCenter, half, yaw, flatStrength, VoxelOpMode.DigFlatBox, VoxelMaterialType.Air));
                    }
                    else
                    {
                        float radius = isIronPick ? 0.50f : (isShovel ? 0.52f : (isPick ? 0.44f : 0.36f));
                        float strength = isIronPick ? 1.90f : (isShovel ? 1.75f : (isPick ? 1.70f : 1.30f));
                        Vector3 pos = hit.point - hit.normal * (isShovel || isIronPick ? 0.16f : 0.12f);
                        res = player.VoxelWorld.ApplyOp(new VoxelOp(pos, radius, strength, VoxelOpMode.Dig, VoxelMaterialType.Air));
                    }
                    if (res.ModifiedVoxels > 0)
                    {
                        ConsumeToolDurability(player, isIronPick ? 1.1f : 1.5f);
                        if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(hit.point);
                        StructuralSupportChecker.CheckAround(player.VoxelWorld, hit.point, 2.2f);
                        if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive)
                        {
                            if (player.DigMode == ShovelDigMode.FlatCut)
                            {
                                Vector3 brH = isIronPick ? new Vector3(0.44f, 0.28f, 0.44f) : (isShovel ? new Vector3(0.46f, 0.28f, 0.46f) : (isPick ? new Vector3(0.38f, 0.26f, 0.38f) : new Vector3(0.30f, 0.20f, 0.30f)));
                                float brY = _buildingSystem != null ? _buildingSystem.GetDigYaw(aimDir) : Mathf.Round(Mathf.Atan2(aimDir.x, aimDir.z) * Mathf.Rad2Deg / 15f) * 15f;
                                float brS = isIronPick ? 1.90f : (isShovel ? 1.85f : (isPick ? 1.75f : 1.35f));
                                CoopNetworkManager.Instance.BroadcastVoxelFlatBox(hit.point - Vector3.up * 0.18f, brH, brY, brS);
                            }
                            else
                            {
                                float brR = isIronPick ? 0.50f : (isShovel ? 0.52f : (isPick ? 0.44f : 0.36f));
                                float brS = isIronPick ? 1.90f : (isShovel ? 1.75f : (isPick ? 1.70f : 1.30f));
                                CoopNetworkManager.Instance.BroadcastVoxelOp(hit.point - hit.normal * (isShovel || isIronPick ? 0.16f : 0.12f), brR, brS, VoxelOpMode.Dig, VoxelMaterialType.Air);
                            }
                        }
                    }
                    SpawnExcavatedDrops(res, hit.point + hit.normal * 0.25f, aimOrigin);
                    if (player.Tutorial != null && res.RawClayHarvested > 0) player.Tutorial.NotifyDigClay(res.RawClayHarvested);
                    return res.ModifiedVoxels > 0;
                }
                case ItemType.ClayBasket:
                case ItemType.PlasterMix:
                case ItemType.PlasterTrowel:
                {
                    return ExecuteClaySmear(player, aimOrigin, aimDir);
                }
                case ItemType.ClayJug:
                {
                    return TryUseJug(player, hit.point);
                }
                case ItemType.ResinTorch:
                {
                    if (!_torchLit)
                    {
                        return false;
                    }
                    var face = hit.collider.GetComponentInParent<FrameFacePanel>();
                    if (face != null && _buildingSystem != null && face.ApplyFire(_buildingSystem.FiredMaterial))
                    {
                        ConsumeToolDurability(player, 2.0f);
                        if (player.Tutorial != null) player.Tutorial.NotifyFired(4);
                        if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastFrameFace(face.Centroid, 5);
                        return true;
                    }
                    var frame = hit.collider.GetComponentInParent<StickFramePiece>();
                    if (frame != null && _buildingSystem != null && frame.ApplyFire(_buildingSystem.FiredMaterial))
                    {
                        ConsumeToolDurability(player, 2.0f);
                        if (player.Tutorial != null) player.Tutorial.NotifyFired(4);
                        if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastPieceMod(frame.transform.position, 4);
                        return true;
                    }
                    var res = player.VoxelWorld.ApplyOp(new VoxelOp(hit.point, 0.74f, 1.0f, VoxelOpMode.Fire, VoxelMaterialType.FiredClay));
                    if (res.FiredVoxels > 0)
                    {
                        ConsumeToolDurability(player, 2.0f);
                        if (player.Tutorial != null) player.Tutorial.NotifyFired(res.FiredVoxels);
                        if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastVoxelOp(hit.point, 0.74f, 1.0f, VoxelOpMode.Fire, VoxelMaterialType.FiredClay);
                    }
                    return res.FiredVoxels > 0;
                }
                case ItemType.BambooTrough:
                {
                    if (_aqueductManager != null && player.Inventory != null && player.Inventory.GetCount(ItemType.BambooTrough) > 0)
                    {
                        Vector3 flatForward = new Vector3(aimDir.x, 0f, aimDir.z).normalized;
                        if (_aqueductManager.PlaceSegment(hit.point, flatForward))
                        {
                            player.Inventory.RemoveItem(ItemType.BambooTrough, 1);
                            return true;
                        }
                    }
                    return false;
                }
                default:
                    return false;
            }
        }
        private void SpawnExcavatedDrops(VoxelOpResult res, Vector3 spawnCenter, Vector3 aimOrigin)
        {
            Vector3 toPlayer = (aimOrigin - spawnCenter);
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f) toPlayer.Normalize();
            _dirtAccum += res.DirtHarvested;
            _clayAccum += res.RawClayHarvested;
            _sandAccum += res.SandHarvested;
            EmitDropsForPool(ref _clayAccum, 2, ItemType.RawClay, spawnCenter, toPlayer);
            EmitDropsForPool(ref _sandAccum, 2, ItemType.Sand, spawnCenter, toPlayer);
            EmitDropsForPool(ref _dirtAccum, 2, ItemType.Dirt, spawnCenter, toPlayer);
        }
        private static void EmitDropsForPool(ref int accum, int threshold, ItemType itemType, Vector3 center, Vector3 toPlayer)
        {
            int spawnedThisStrike = 0;
            while (accum >= threshold && spawnedThisStrike < 3)
            {
                accum -= threshold;
                Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.05f, 0.2f), Random.Range(-0.22f, 0.22f));
                Vector3 impulse = Vector3.up * Random.Range(1.8f, 2.9f) + toPlayer * Random.Range(0.4f, 1.1f) + Random.insideUnitSphere * 0.6f;
                WorldPickupItem.SpawnDrop(itemType, 1, center + jitter, impulse);
                spawnedThisStrike++;
            }
        }
        public bool RequestInteract(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            bool ok = ExecuteInteract(player, aimOrigin, aimDir);
            if (ok && _handAnim != null)
            {
                _handAnim.TriggerAction(player.ActiveItem == ItemType.ClayJug ? HandActionType.ScoopWater : HandActionType.Pickup);
            }
            return ok;
        }
        public bool ExecuteInteract(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 4.4f))
            {
                var pickup = hit.collider.GetComponentInParent<WorldPickupItem>();
                if (pickup != null && player.Inventory != null)
                {
                    bool ok = pickup.Collect(player.Inventory);
                    if (ok && JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                    return ok;
                }
                var node = hit.collider.GetComponentInParent<HarvestableResourceNode>();
                if (node != null && !node.IsRockOrOre)
                {
                    return node.TryHarvest(player.ActiveItem, hit.point, aimDir, out _);
                }
                var station = hit.collider.GetComponentInParent<CampStationPiece>();
                if (station != null) return station.Interact(player);
                var door = hit.collider.GetComponentInParent<InteractiveDoorPiece>();
                if (door != null) return door.ToggleDoor();
                var mold = hit.collider.GetComponentInParent<ClayMoldStation>();
                if (mold != null) return mold.Interact(player);
            }
            if (player.ActiveItem == ItemType.ClayBucket)
            {
                Vector3 eCenter = TryRaycastTerrain(aimOrigin, aimDir, 5.2f, out RaycastHit eHit) ? eHit.point : (aimOrigin + aimDir * 1.8f);
                if (ScoopNearbyClumps(player, eCenter, BuildingPlacementSystem.BucketScoopRadius)) return true;
            }
            var nearby = FindClosestPickup(aimOrigin + aimDir * 1.4f, 2.4f);
            if (nearby != null && player.Inventory != null)
            {
                bool ok = nearby.Collect(player.Inventory);
                if (ok && JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                return ok;
            }
            return TryUseJug(player, aimOrigin + aimDir * 2.2f);
        }
        public bool ScoopNearbyClumps(IPlayerInteractor player, Vector3 center, float radius)
        {
            if (player == null || player.Inventory == null) return false;
            var cols = Physics.OverlapSphere(center, radius);
            var seen = new System.Collections.Generic.HashSet<WorldPickupItem>();
            int totalClay = 0;
            int totalDirt = 0;
            int totalSand = 0;
            int totalPlaster = 0;
            for (int i = 0; i < cols.Length; i++)
            {
                var p = cols[i].GetComponentInParent<WorldPickupItem>();
                if (p == null || seen.Contains(p) || !WorldPickupItem.IsMergeableSoil(p.Item)) continue;
                seen.Add(p);
                int cnt = p.Count;
                ItemType tp = p.Item;
                if (p.Collect(player.Inventory))
                {
                    if (tp == ItemType.RawClay) totalClay += cnt;
                    else if (tp == ItemType.Dirt) totalDirt += cnt;
                    else if (tp == ItemType.Sand) totalSand += cnt;
                    else if (tp == ItemType.PlasterMix) totalPlaster += cnt;
                }
            }
            int total = totalClay + totalDirt + totalSand + totalPlaster;
            if (total > 0)
            {
                ConsumeToolDurability(player, 1.0f);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                if (player.Tutorial != null)
                {
                    if (totalClay >= totalDirt && totalClay >= totalSand) player.Tutorial.ShowToast($"Собрано в ведро: Сырая глина x{totalClay}", false);
                    else if (totalDirt >= totalSand) player.Tutorial.ShowToast($"Собрано в ведро: Земля x{totalDirt}", false);
                    else player.Tutorial.ShowToast($"Собрано в ведро: Песок x{totalSand}", false);
                }
                SyncBucketVisual(player.Inventory);
                return true;
            }
            return false;
        }
        public bool DumpMergedClump(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            ItemType dumpType = player.Inventory.GetCount(ItemType.RawClay) > 0 ? ItemType.RawClay : (player.Inventory.GetCount(ItemType.PlasterMix) > 0 ? ItemType.PlasterMix : ItemType.Dirt);
            int avail = player.Inventory.GetCount(dumpType);
            if (avail <= 0) return false;
            int amount = Mathf.Min(avail, 4);
            if (!TryRaycastTerrain(aimOrigin, aimDir, 4.8f, out RaycastHit hit)) return false;
            player.Inventory.RemoveItem(dumpType, amount);
            WorldPickupItem.SpawnDrop(dumpType, amount, hit.point + Vector3.up * 0.16f, Vector3.up * 0.6f);
            SyncBucketVisual(player.Inventory);
            return true;
        }
        public void SyncBucketVisual(PlayerInventory inv)
        {
            if (_bucketFillVisual == null || inv == null) return;
            int total = inv.GetCount(ItemType.RawClay) + inv.GetCount(ItemType.Dirt) + inv.GetCount(ItemType.Sand) + inv.GetCount(ItemType.PlasterMix);
            bool has = total > 0;
            _bucketFillVisual.gameObject.SetActive(has);
            if (has)
            {
                float h = Mathf.Lerp(0.35f, 1.35f, Mathf.Clamp01(total / 12f));
                _bucketFillVisual.localScale = new Vector3(1f, h, 1f);
            }
        }
        private static bool TryRaycastTerrain(Vector3 origin, Vector3 dir, float maxDist, out RaycastHit bestHit)
        {
            var hits = Physics.RaycastAll(origin, dir, maxDist);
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
        public bool TryDismantleOrPickup(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            if (!Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 4.8f)) return false;
            var station = hit.collider.GetComponentInParent<CampStationPiece>();
            if (station != null)
            {
                Vector3 sPos = station.transform.position;
                station.Dismantle(player);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastDismantle(sPos);
                return true;
            }
            var door = hit.collider.GetComponentInParent<InteractiveDoorPiece>();
            if (door != null)
            {
                Vector3 dPos = door.transform.position;
                door.Dismantle(player);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastDismantle(dPos);
                return true;
            }
            var mold = hit.collider.GetComponentInParent<ClayMoldStation>();
            if (mold != null)
            {
                Vector3 mPos = mold.transform.position;
                bool ok = mold.TryPickupEmpty(player);
                if (ok && !CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastDismantle(mPos);
                return ok;
            }
            var hitFace = hit.collider.GetComponentInParent<FrameFacePanel>();
            if (hitFace != null && hitFace.IsFilled)
            {
                if (hitFace.StripFill(out ItemType retItem, out int retCount))
                {
                    if (retItem != ItemType.None && retCount > 0) player.Inventory.AddItem(retItem, retCount);
                    if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                    if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastFrameFace(hitFace.Centroid, 6);
                    return true;
                }
            }
            var beam = hit.collider.GetComponentInParent<FrameBeam>();
            if (beam != null && FreeformFrameSystem.Instance != null)
            {
                Vector3 bPos = beam.transform.position;
                ItemType src = beam.SourceItem;
                FreeformFrameSystem.Instance.RemoveBeam(beam);
                if (src != ItemType.None) player.Inventory.AddItem(src, 1);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                ClayBuildPiece.RecalculateNearby(bPos, 2.4f);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastFrameRemove(bPos);
                return true;
            }
            var frame = hit.collider.GetComponentInParent<StickFramePiece>();
            if (frame != null)
            {
                Vector3 fPos = frame.transform.position;
                player.Inventory.AddItem(frame.GetItemType(), 1);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                Destroy(frame.gameObject);
                ClayBuildPiece.RecalculateNearby(fPos, 2.4f);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastDismantle(fPos);
                return true;
            }
            var piece = hit.collider.GetComponentInParent<ClayBuildPiece>();
            if (piece != null)
            {
                Vector3 pPos = piece.transform.position;
                player.Inventory.AddItem(piece.GetItemType(), 1);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                Destroy(piece.gameObject);
                ClayBuildPiece.RecalculateNearby(pPos, 2.4f);
                if (!CoopNetworkManager.ApplyingRemote && CoopNetworkManager.IsOnlineActive) CoopNetworkManager.Instance.BroadcastDismantle(pPos);
                return true;
            }
            return false;
        }
        private static WorldPickupItem FindClosestPickup(Vector3 center, float radius)
        {
            Collider[] cols = Physics.OverlapSphere(center, radius);
            WorldPickupItem best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < cols.Length; i++)
            {
                var p = cols[i].GetComponentInParent<WorldPickupItem>();
                if (p == null) continue;
                float d = (p.transform.position - center).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }
        private bool IsNearWaterPoint(Vector3 targetPoint)
        {
            return (_waterSourcePoint != null && Vector3.Distance(targetPoint, _waterSourcePoint.position) < 6.5f)
                || VoxelWorldManager.IsUnderwater(targetPoint.x, targetPoint.z)
                || VoxelWorldManager.EvaluateTerrainHeight(targetPoint.x, targetPoint.z) < VoxelWorldManager.WaterLevelY + 0.45f;
        }
        private bool TryUseJug(IPlayerInteractor player, Vector3 targetPoint)
        {
            if (IsNearWaterPoint(targetPoint))
            {
                player.WaterInJug = player.MaxJugWater;
                if (player.Inventory != null) player.Inventory.HydrateAndHeal(35f, 5f);
                if (player.Tutorial != null)
                {
                    player.Tutorial.NotifyWaterScooped();
                    player.Tutorial.ShowToast("Кувшин наполнен водой", false);
                }
                return true;
            }
            if (player.ActiveItem == ItemType.ClayJug && player.WaterInJug >= 1f && player.Inventory != null)
            {
                player.WaterInJug = Mathf.Max(0f, player.WaterInJug - 1f);
                player.Inventory.HydrateAndHeal(32f, 4f);
                ConsumeToolDurability(player, 2.0f);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                if (player.Tutorial != null)
                {
                    player.Tutorial.ShowToast($"Выпит глоток воды ({Mathf.FloorToInt(player.WaterInJug)}/{Mathf.FloorToInt(player.MaxJugWater)})", false);
                }
                return true;
            }
            return false;
        }
    }
}
