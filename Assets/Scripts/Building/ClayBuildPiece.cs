using System.Collections;
using UnityEngine;
using IndusBuilder.Core;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.Building
{
    public enum BuildPieceKind
    {
        Brick = 0,
        WallBlock = 1,
        Slab = 2,
        Stairs = 3,
        Pillar = 4,
        Arch = 5,
        ThatchRoof = 6,
        WoodBeam = 7,
        WindowWall = 8
    }
    public enum ClayCureState
    {
        RawWet = 0,
        Plastered = 1,
        Fired = 2,
        LimeCoated = 3
    }
    public class ClayBuildPiece : MonoBehaviour
    {
        [SerializeField] private BuildPieceKind _kind = BuildPieceKind.WallBlock;
        [SerializeField] private ClayCureState _cureState = ClayCureState.RawWet;
        [SerializeField] private Vector3 _boundsSize = new Vector3(1f, 0.65f, 0.34f);
        public BuildPieceKind Kind => _kind;
        public ClayCureState CureState => _cureState;
        public Vector3 BoundsSize => _boundsSize;
        public float Stability { get; private set; } = 1f;
        public bool HasCollapsed { get; private set; }
        public void Configure(BuildPieceKind kind, Vector3 boundsSize, Material initialMat)
        {
            _kind = kind;
            _boundsSize = boundsSize;
            _cureState = ClayCureState.RawWet;
            Stability = 1f;
            HasCollapsed = false;
            if (initialMat != null) ApplyMaterial(initialMat);
        }
        public float RecalculateStability(bool triggerCollapse = true)
        {
            if (HasCollapsed) return 0f;
            Vector3 bottomCenter = transform.position + Vector3.up * 0.05f;
            bool groundBelow = false;
            var underHits = Physics.RaycastAll(bottomCenter, Vector3.down, 0.28f);
            for (int i = 0; i < underHits.Length; i++)
            {
                var c = underHits[i].collider;
                if (c.GetComponentInParent<ClayBuildPiece>() == this) continue;
                if (c.GetComponentInParent<VoxelChunk>() != null || c.GetComponentInParent<StickFramePiece>() != null || c.GetComponentInParent<FrameBeam>() != null)
                {
                    groundBelow = true;
                    break;
                }
                var fpBelow = c.GetComponentInParent<FrameFacePanel>();
                if (fpBelow != null && fpBelow.IsFilled)
                {
                    groundBelow = true;
                    break;
                }
                var belowPiece = c.GetComponentInParent<ClayBuildPiece>();
                if (belowPiece != null && !belowPiece.HasCollapsed && belowPiece.Stability >= 0.4f)
                {
                    groundBelow = true;
                    break;
                }
            }
            if (groundBelow)
            {
                Stability = 1f;
                return Stability;
            }
            float maxSide = 0f;
            bool hasStickNeighbor = false;
            Vector3 mid = transform.position + Vector3.up * (_boundsSize.y * 0.5f);
            float checkR = Mathf.Max(_boundsSize.x, _boundsSize.z) * 0.85f + 0.42f;
            var near = Physics.OverlapSphere(mid, checkR);
            for (int i = 0; i < near.Length; i++)
            {
                var col = near[i];
                var sf = col.GetComponentInParent<StickFramePiece>();
                if (sf != null || col.GetComponentInParent<FrameBeam>() != null)
                {
                    hasStickNeighbor = true;
                    break;
                }
                var fpSide = col.GetComponentInParent<FrameFacePanel>();
                if (fpSide != null && fpSide.IsFilled)
                {
                    hasStickNeighbor = true;
                    break;
                }
                var nb = col.GetComponentInParent<ClayBuildPiece>();
                if (nb == null || nb == this || nb.HasCollapsed) continue;
                if (Mathf.Abs(nb.transform.position.y - transform.position.y) < 0.75f && nb.Stability > maxSide)
                {
                    maxSide = nb.Stability;
                }
            }
            if (hasStickNeighbor)
            {
                Stability = 0.85f;
            }
            else
            {
                Stability = Mathf.Max(0f, maxSide - 0.55f);
            }
            if (triggerCollapse && Stability < 0.25f)
            {
                HasCollapsed = true;
                var tut = Object.FindAnyObjectByType<TutorialManager>();
                if (tut != null) tut.ShowToast("Конструкция обрушилась — нужен каркас из палок [Q]!", true);
                if (Application.isPlaying) StartCoroutine(CollapseRoutine());
                else DestroyImmediate(gameObject);
            }
            return Stability;
        }
        public static void RecalculateNearby(Vector3 center, float radius)
        {
            var cols = Physics.OverlapSphere(center, radius);
            var list = new System.Collections.Generic.HashSet<ClayBuildPiece>();
            for (int i = 0; i < cols.Length; i++)
            {
                var p = cols[i].GetComponentInParent<ClayBuildPiece>();
                if (p != null && !p.HasCollapsed) list.Add(p);
            }
            foreach (var p in list)
            {
                p.RecalculateStability(true);
            }
        }
        private IEnumerator CollapseRoutine()
        {
            var cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 18f;
            rb.AddTorque(Random.insideUnitSphere * 12f, ForceMode.Impulse);
            yield return new WaitForSeconds(0.65f);
            WorldPickupItem.SpawnDrop(ItemType.RawClay, 2, transform.position + Vector3.up * 0.2f, Random.insideUnitSphere * 0.8f + Vector3.up * 1.1f);
            Destroy(gameObject);
        }
        public bool ApplyPlaster(Material plasteredMat)
        {
            if (_cureState != ClayCureState.RawWet) return false;
            _cureState = ClayCureState.Plastered;
            if (plasteredMat != null) ApplyMaterial(plasteredMat);
            return true;
        }
        public bool ApplyLimePlaster(Material limeMat)
        {
            if (_cureState == ClayCureState.LimeCoated) return false;
            _cureState = ClayCureState.LimeCoated;
            if (limeMat != null) ApplyMaterial(limeMat);
            return true;
        }
        public bool ApplyFire(Material firedMat)
        {
            if (_cureState == ClayCureState.Fired) return false;
            _cureState = ClayCureState.Fired;
            if (firedMat != null) ApplyMaterial(firedMat);
            return true;
        }
        public void RestoreCureState(ClayCureState state, Material mat)
        {
            _cureState = state;
            if (mat != null) ApplyMaterial(mat);
        }
        private void ApplyMaterial(Material mat)
        {
            var renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = mat;
            }
        }
        public ItemType GetItemType()
        {
            return _kind switch
            {
                BuildPieceKind.Brick => ItemType.ClayBrick,
                BuildPieceKind.WallBlock => ItemType.ClayWallBlock,
                BuildPieceKind.Slab => ItemType.ClaySlab,
                BuildPieceKind.Stairs => ItemType.ClayStairs,
                BuildPieceKind.Pillar => ItemType.ClayPillar,
                BuildPieceKind.Arch => ItemType.ClayArch,
                BuildPieceKind.ThatchRoof => ItemType.ThatchRoof,
                BuildPieceKind.WoodBeam => ItemType.WoodBeam,
                BuildPieceKind.WindowWall => ItemType.WindowWall,
                _ => ItemType.ClayWallBlock
            };
        }
        public string GetDisplayName()
        {
            return _kind switch
            {
                BuildPieceKind.Brick => "Глиняный кирпич",
                BuildPieceKind.WallBlock => "Блок стены",
                BuildPieceKind.Slab => "Глиняная плита",
                BuildPieceKind.Stairs => "Ступеньки",
                BuildPieceKind.Pillar => "Глиняный столб",
                BuildPieceKind.Arch => "Глиняная арка",
                BuildPieceKind.ThatchRoof => "Соломенная крыша",
                BuildPieceKind.WoodBeam => "Деревянная балка",
                BuildPieceKind.WindowWall => "Оконный проём",
                _ => "Постройка"
            };
        }
        public string GetPromptText()
        {
            string state = _cureState switch
            {
                ClayCureState.RawWet => "Сырой",
                ClayCureState.Plastered => "Обмазан",
                ClayCureState.Fired => "Обожжён",
                ClayCureState.LimeCoated => "Белая известь",
                _ => string.Empty
            };
            return $"{GetDisplayName()} ({state}, прочн. {Mathf.RoundToInt(Stability * 100f)}%) — [X] Разобрать";
        }
    }
}