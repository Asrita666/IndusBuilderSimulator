using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IndusBuilder.Core;
using IndusBuilder.Player;

namespace IndusBuilder.UI
{
    public class SurvivalHudController : MonoBehaviour
    {
        [SerializeField] private PlayerRigSwitcher _player;
        [SerializeField] private TextMeshProUGUI _statusText;
        [SerializeField] private TextMeshProUGUI _hintText;
        public void Configure(PlayerRigSwitcher player, TextMeshProUGUI statusText, TextMeshProUGUI hintText)
        {
            _player = player;
            _statusText = statusText;
            _hintText = hintText;
        }
        private void Update()
        {
            if (_player == null) return;
            if (_statusText != null)
            {
                string toolName = _player.ActiveTool switch
                {
                    PlayerToolType.DiggingStick => "1. Палка-копалка",
                    PlayerToolType.BambooShovel => "2. Бамбуковая лопата",
                    PlayerToolType.ClayBasket => _player.BasketMode == ClayBasketMode.AddClay ? "3. Корзина [Лепка глины]" : "3. Корзина [Обмазка стен]",
                    PlayerToolType.ClayJug => "4. Глиняный кувшин",
                    PlayerToolType.ResinTorch => "5. Смоляной факел (Обжиг)",
                    PlayerToolType.BambooTrough => "6. Бамбуковый жёлоб",
                    _ => "Инструмент"
                };
                _statusText.text = $"{toolName}\nСырая глина: {_player.RawClayCount}  |  Раствор: {_player.PlasterClayAmount:F1}  |  Вода: {_player.WaterInJug:F1}/{_player.MaxJugWater:F0} л";
            }
            if (_hintText != null)
            {
                _hintText.text = _player.ContextHint;
            }
        }
    }
}
