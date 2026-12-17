using UnityEngine;
using IndusBuilder.Core;
using IndusBuilder.Player;

namespace IndusBuilder.Building
{
    public class ClayMixPit : MonoBehaviour
    {
        [SerializeField] private int _rawClayStored;
        [SerializeField] private float _waterStored;
        [SerializeField] private float _mixedPlasterReady;
        [SerializeField] private Transform _clayFillVisual;
        [SerializeField] private Transform _waterFillVisual;
        public int RawClayStored => _rawClayStored;
        public float WaterStored => _waterStored;
        public float MixedPlasterReady => _mixedPlasterReady;
        public void AddRawClay(int amount)
        {
            if (amount <= 0) return;
            _rawClayStored += amount;
            TryMix();
            UpdateVisuals();
        }
        public void AddWater(float liters)
        {
            if (liters <= 0f) return;
            _waterStored += liters;
            TryMix();
            UpdateVisuals();
        }
        private void TryMix()
        {
            while (_rawClayStored >= 2 && _waterStored >= 0.5f)
            {
                _rawClayStored -= 2;
                _waterStored -= 0.5f;
                _mixedPlasterReady += 4.0f;
            }
        }
        public float TakePlaster(float requested)
        {
            float taken = Mathf.Min(_mixedPlasterReady, requested);
            _mixedPlasterReady -= taken;
            UpdateVisuals();
            return taken;
        }
        public bool Interact(IPlayerInteractor player)
        {
            bool changed = false;
            float beforePlaster = _mixedPlasterReady;
            if (player.RawClayCount > 0)
            {
                int give = Mathf.Min(player.RawClayCount, 4);
                player.RawClayCount -= give;
                AddRawClay(give);
                changed = true;
            }
            if (player.WaterInJug > 0.05f)
            {
                AddWater(player.WaterInJug);
                player.WaterInJug = 0f;
                changed = true;
            }
            if (_mixedPlasterReady > 0.1f && player.PlasterClayAmount < 16f)
            {
                float space = 16f - player.PlasterClayAmount;
                float took = TakePlaster(space);
                player.PlasterClayAmount += took;
                changed = true;
                if (player.Tutorial != null && took > 0.1f) player.Tutorial.NotifyPlasterMixed();
            }
            else if (player.Tutorial != null && _mixedPlasterReady > beforePlaster)
            {
                player.Tutorial.NotifyPlasterMixed();
            }
            return changed;
        }
        public string GetPromptText()
        {
            return $"Яма замеса [Глина:{_rawClayStored} Вода:{_waterStored:F1}л Раствор:{_mixedPlasterReady:F1}]";
        }
        public void SetVisualRefs(Transform clayFill, Transform waterFill)
        {
            _clayFillVisual = clayFill;
            _waterFillVisual = waterFill;
            UpdateVisuals();
        }
        private void UpdateVisuals()
        {
            if (_clayFillVisual != null)
            {
                float h = Mathf.Clamp01(_rawClayStored * 0.12f + _mixedPlasterReady * 0.08f);
                _clayFillVisual.gameObject.SetActive(h > 0.01f);
                _clayFillVisual.localScale = new Vector3(1f, Mathf.Max(0.1f, h), 1f);
            }
            if (_waterFillVisual != null)
            {
                float wh = Mathf.Clamp01(_waterStored * 0.4f);
                _waterFillVisual.gameObject.SetActive(wh > 0.01f);
                _waterFillVisual.localScale = new Vector3(1f, Mathf.Max(0.05f, wh), 1f);
            }
        }
    }
}
