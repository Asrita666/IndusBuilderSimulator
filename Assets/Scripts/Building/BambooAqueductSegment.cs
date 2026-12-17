using UnityEngine;

namespace IndusBuilder.Building
{
    public class BambooAqueductSegment : MonoBehaviour
    {
        [SerializeField] private float _segmentLength = 2.0f;
        [SerializeField] private GameObject _waterStreamVisual;
        private bool _hasWaterFlow;
        public float SegmentLength => _segmentLength;
        public bool HasWaterFlow => _hasWaterFlow;
        public Vector3 InletWorldPos => transform.position - transform.forward * (_segmentLength * 0.48f) + Vector3.up * 0.04f;
        public Vector3 OutletWorldPos => transform.position + transform.forward * (_segmentLength * 0.48f) + Vector3.up * 0.01f;
        public void SetWaterFlow(bool active)
        {
            _hasWaterFlow = active;
            if (_waterStreamVisual != null && _waterStreamVisual.activeSelf != active)
            {
                _waterStreamVisual.SetActive(active);
            }
        }
        public void SetWaterStreamVisual(GameObject streamGo)
        {
            _waterStreamVisual = streamGo;
            if (_waterStreamVisual != null) _waterStreamVisual.SetActive(_hasWaterFlow);
        }
    }
}
