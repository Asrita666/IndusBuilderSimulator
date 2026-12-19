using System;
using UnityEngine;

namespace IndusBuilder.Core
{
    public class TutorialManager : MonoBehaviour
    {
        public static readonly string[] StepTitles =
        {
            "1. Выкопайте яму и добудьте глину",
            "2. Наберите воды из ручья",
            "3. Слепите кирпичи в форме",
            "4. Сложите стену и обмажьте раствором",
            "5. Обожгите постройку факелом",
            "6. Проложите акведук и наполните бассейн"
        };
        private static readonly string[] StepHints =
        {
            "Возьмите [1] Палку или [2] Лопату и копайте мягкий дёрн/глину на поляне (ЛКМ, ПКМ — ровный срез).",
            "Выберите [4] Кувшин, спуститесь к реке и нажмите [E] или ЛКМ.",
            "Скрафтите форму для кирпичей [Q], поставьте её на землю и засыпьте глину [E].",
            "Ставьте глиняные блоки/плиты (ЛКМ, [R] — поворот) и обмазывайте корзиной раствора.",
            "Возьмите факел и зажмите ЛКМ по стенам или формам для ускоренной сушки и обжига.",
            "Выберите жёлоб и ставьте сегменты (ЛКМ) от реки к краю вашей ямы."
        };
        private int _stepIndex;
        private int _clayDugProgress;
        private bool _waterScooped;
        private bool _plasterMixed;
        private int _plasteredVoxels;
        private int _firedVoxels;
        private bool _poolFilled;
        private bool _isVisible = true;
        private string _activeToast = string.Empty;
        private float _toastTimer;
        private bool _toastIsWarning;
        public int CurrentStepIndex => _stepIndex;
        public int TotalSteps => StepTitles.Length;
        public bool IsFinished => _stepIndex >= StepTitles.Length;
        public bool IsVisible => _isVisible;
        public string ActiveToast => _toastTimer > 0f ? _activeToast : string.Empty;
        public bool IsToastWarning => _toastIsWarning;
        public string CurrentStepTitle => IsFinished ? "Все основы освоены!" : StepTitles[_stepIndex];
        public string CurrentStepHint => IsFinished ? "Стройте свой глиняный дом и бассейн в долине." : StepHints[_stepIndex];
        public float CurrentProgress01
        {
            get
            {
                return _stepIndex switch
                {
                    0 => Mathf.Clamp01(_clayDugProgress / 8f),
                    1 => _waterScooped ? 1f : 0f,
                    2 => _plasterMixed ? 1f : 0f,
                    3 => Mathf.Clamp01(_plasteredVoxels / 20f),
                    4 => Mathf.Clamp01(_firedVoxels / 8f),
                    5 => _poolFilled ? 1f : 0f,
                    _ => 1f
                };
            }
        }
        public string ProgressLabel
        {
            get
            {
                return _stepIndex switch
                {
                    0 => $"{Mathf.Min(_clayDugProgress, 8)} / 8",
                    1 => _waterScooped ? "1 / 1" : "0 / 1",
                    2 => _plasterMixed ? "1 / 1" : "0 / 1",
                    3 => $"{Mathf.Min(_plasteredVoxels, 20)} / 20",
                    4 => $"{Mathf.Min(_firedVoxels, 8)} / 8",
                    5 => _poolFilled ? "1 / 1" : "0 / 1",
                    _ => "Готово"
                };
            }
        }
        private void Update()
        {
            if (_toastTimer > 0f) _toastTimer = Mathf.Max(0f, _toastTimer - Time.deltaTime);
        }
        public void ToggleVisible()
        {
            _isVisible = !_isVisible;
        }
        public void ShowToast(string message, bool isWarning = false)
        {
            if (string.IsNullOrEmpty(message)) return;
            _activeToast = message;
            _toastIsWarning = isWarning;
            _toastTimer = 2.8f;
        }
        public void NotifyDigClay(int rawClayHarvested)
        {
            if (rawClayHarvested <= 0) return;
            _clayDugProgress += rawClayHarvested;
            if (_stepIndex == 0 && _clayDugProgress >= 8) AdvanceStep(1);
        }
        public void NotifyWaterScooped()
        {
            _waterScooped = true;
            if (_stepIndex == 1) AdvanceStep(2);
        }
        public void NotifyPlasterMixed()
        {
            _plasterMixed = true;
            if (_stepIndex == 2) AdvanceStep(3);
        }
        public void NotifyPlastered(int voxels)
        {
            if (voxels <= 0) return;
            _plasteredVoxels += voxels;
            if (_stepIndex == 3 && _plasteredVoxels >= 20) AdvanceStep(4);
        }
        public void NotifyFired(int voxels)
        {
            if (voxels <= 0) return;
            _firedVoxels += voxels;
            if (_stepIndex == 4 && _firedVoxels >= 8) AdvanceStep(5);
        }
        public void NotifyPoolUpdated(int cells)
        {
            if (cells >= 8)
            {
                _poolFilled = true;
                if (_stepIndex == 5) AdvanceStep(6);
            }
        }
        private void AdvanceStep(int nextIndex)
        {
            _stepIndex = Mathf.Max(_stepIndex, nextIndex);
            if (IsFinished) ShowToast("Обучение завершено! Свободное строительство открыто.", false);
            else ShowToast($"Этап выполнен: {StepTitles[_stepIndex]}", false);
        }
    }
}
