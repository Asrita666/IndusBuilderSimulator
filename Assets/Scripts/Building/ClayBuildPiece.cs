using UnityEngine;
using IndusBuilder.Inventory;

namespace IndusBuilder.Building
{
    public enum BuildPieceKind
    {
        Brick = 0,
        WallBlock = 1,
        Slab = 2,
        Stairs = 3,
        Pillar = 4,
        Arch = 5
    }
    public enum ClayCureState
    {
        RawWet = 0,
        Plastered = 1,
        Fired = 2
    }
    public class ClayBuildPiece : MonoBehaviour
    {
        [SerializeField] private BuildPieceKind _kind = BuildPieceKind.WallBlock;
        [SerializeField] private ClayCureState _cureState = ClayCureState.RawWet;
        [SerializeField] private Vector3 _boundsSize = new Vector3(1f, 0.65f, 0.34f);
        public BuildPieceKind Kind => _kind;
        public ClayCureState CureState => _cureState;
        public Vector3 BoundsSize => _boundsSize;
        public void Configure(BuildPieceKind kind, Vector3 boundsSize, Material initialMat)
        {
            _kind = kind;
            _boundsSize = boundsSize;
            _cureState = ClayCureState.RawWet;
            if (initialMat != null) ApplyMaterial(initialMat);
        }
        public bool ApplyPlaster(Material plasteredMat)
        {
            if (_cureState != ClayCureState.RawWet) return false;
            _cureState = ClayCureState.Plastered;
            if (plasteredMat != null) ApplyMaterial(plasteredMat);
            return true;
        }
        public bool ApplyFire(Material firedMat)
        {
            if (_cureState == ClayCureState.Fired) return false;
            _cureState = ClayCureState.Fired;
            if (firedMat != null) ApplyMaterial(firedMat);
            return true;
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
                _ => string.Empty
            };
            return $"{GetDisplayName()} ({state}) — [X] Разобрать";
        }
    }
}