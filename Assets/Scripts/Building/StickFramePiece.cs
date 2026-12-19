using UnityEngine;
using IndusBuilder.Inventory;

namespace IndusBuilder.Building
{
    public enum StickFrameKind
    {
        Wall = 0,
        Roof = 1
    }
    public class StickFramePiece : MonoBehaviour
    {
        [SerializeField] private StickFrameKind _kind = StickFrameKind.Wall;
        [SerializeField] private Vector3 _boundsSize = new Vector3(1.0f, 1.30f, 0.24f);
        [SerializeField] private Transform _clayFill;
        private int _clayFillSteps;
        private ClayCureState _cureState = ClayCureState.RawWet;
        public StickFrameKind Kind => _kind;
        public Vector3 BoundsSize => _boundsSize;
        public int ClayFillSteps => _clayFillSteps;
        public bool IsFull => _clayFillSteps >= 3;
        public ClayCureState CureState => _cureState;
        public void Configure(StickFrameKind kind, Vector3 boundsSize, Material rawClayMat)
        {
            _kind = kind;
            _boundsSize = boundsSize;
            _clayFillSteps = 0;
            _cureState = ClayCureState.RawWet;
            if (_clayFill == null)
            {
                var all = GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == "ClayFill")
                    {
                        _clayFill = all[i];
                        break;
                    }
                }
            }
            if (_clayFill != null && rawClayMat != null)
            {
                var r = _clayFill.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = rawClayMat;
            }
            UpdateFillVisual();
        }
        public bool AddClay(int steps = 1)
        {
            if (_clayFillSteps >= 3 || steps <= 0) return false;
            _clayFillSteps = Mathf.Min(3, _clayFillSteps + steps);
            UpdateFillVisual();
            return true;
        }
        public bool ApplyPlaster(Material plasteredMat)
        {
            if (_clayFillSteps < 3 || _cureState != ClayCureState.RawWet) return false;
            _cureState = ClayCureState.Plastered;
            if (_clayFill != null && plasteredMat != null)
            {
                var r = _clayFill.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = plasteredMat;
            }
            return true;
        }
        public bool ApplyLimePlaster(Material limeMat)
        {
            if (_clayFillSteps < 3 || _cureState == ClayCureState.LimeCoated) return false;
            _cureState = ClayCureState.LimeCoated;
            if (_clayFill != null && limeMat != null)
            {
                var r = _clayFill.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = limeMat;
            }
            return true;
        }
        public bool ApplyFire(Material firedMat)
        {
            if (_clayFillSteps < 3 || _cureState == ClayCureState.Fired) return false;
            _cureState = ClayCureState.Fired;
            if (_clayFill != null && firedMat != null)
            {
                var r = _clayFill.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = firedMat;
            }
            return true;
        }
        public void RestoreState(int fillSteps, ClayCureState cure, Material mat)
        {
            _clayFillSteps = Mathf.Clamp(fillSteps, 0, 3);
            _cureState = cure;
            if (_clayFill != null && mat != null)
            {
                var r = _clayFill.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mat;
            }
            UpdateFillVisual();
        }
        public ItemType GetItemType()
        {
            return _kind == StickFrameKind.Wall ? ItemType.StickFrameWall : ItemType.StickFrameRoof;
        }
        public string GetPromptText()
        {
            string title = _kind == StickFrameKind.Wall ? "Каркас стены" : "Каркас крыши";
            if (_clayFillSteps < 3) return $"{title} [{_clayFillSteps}/3 глины] — [ПКМ] Заполнить глиной | [X] Убрать";
            string st = _cureState == ClayCureState.LimeCoated ? "Белая известь" : (_cureState == ClayCureState.Fired ? "Обожжён" : (_cureState == ClayCureState.Plastered ? "Обмазан" : "Заполнен"));
            return $"{title} ({st}) — [ЛКМ] Размазать | [X] Разобрать";
        }
        private void UpdateFillVisual()
        {
            if (_clayFill == null) return;
            bool show = _clayFillSteps > 0;
            _clayFill.gameObject.SetActive(show);
            if (!show) return;
            float sy = _clayFillSteps == 1 ? 0.34f : (_clayFillSteps == 2 ? 0.68f : 1.0f);
            _clayFill.localScale = new Vector3(1f, sy, 1f);
        }
    }
}