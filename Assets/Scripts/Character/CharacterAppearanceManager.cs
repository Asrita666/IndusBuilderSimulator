using System;
using UnityEngine;
namespace IndusBuilder.Character
{
    public class CharacterAppearanceManager : MonoBehaviour
    {
        private const string Prefix = "IndusChar_";
        public static CharacterAppearanceManager Instance { get; private set; }
        public static readonly string[] HairStyleLabels = { "Короткая", "Длинные", "Ирокез", "Пучок", "Лысый" };
        public static readonly string[] BeardStyleLabels = { "Нет", "Щетина", "Густая", "Усы" };
        public static readonly Color[] SkinTones =
        {
            new Color(0.95f, 0.84f, 0.74f, 1f),
            new Color(0.86f, 0.71f, 0.58f, 1f),
            new Color(0.76f, 0.58f, 0.44f, 1f),
            new Color(0.64f, 0.45f, 0.32f, 1f),
            new Color(0.49f, 0.33f, 0.23f, 1f),
            new Color(0.35f, 0.23f, 0.16f, 1f)
        };
        public static readonly Color[] HairColors =
        {
            new Color(0.11f, 0.08f, 0.06f, 1f),
            new Color(0.24f, 0.16f, 0.10f, 1f),
            new Color(0.46f, 0.30f, 0.17f, 1f),
            new Color(0.64f, 0.51f, 0.32f, 1f),
            new Color(0.44f, 0.17f, 0.10f, 1f),
            new Color(0.56f, 0.55f, 0.53f, 1f)
        };
        public static readonly Color[] EyeColors =
        {
            new Color(0.20f, 0.13f, 0.08f, 1f),
            new Color(0.36f, 0.24f, 0.12f, 1f),
            new Color(0.26f, 0.40f, 0.26f, 1f),
            new Color(0.24f, 0.38f, 0.52f, 1f),
            new Color(0.38f, 0.41f, 0.44f, 1f)
        };
        public static readonly Color[] LoinclothColors =
        {
            new Color(0.31f, 0.24f, 0.16f, 1f),
            new Color(0.26f, 0.32f, 0.20f, 1f),
            new Color(0.38f, 0.20f, 0.16f, 1f),
            new Color(0.22f, 0.26f, 0.34f, 1f),
            new Color(0.48f, 0.43f, 0.34f, 1f)
        };
        public string PlayerName { get; set; } = "Строитель";
        public int SkinToneIndex { get; set; } = 2;
        public int HairStyleIndex { get; set; }
        public int BeardStyleIndex { get; set; }
        public int HairColorIndex { get; set; }
        public int EyeColorIndex { get; set; }
        public int LoinclothColorIndex { get; set; }
        public float HeightScale { get; set; } = 1.0f;
        public float BuildScale { get; set; } = 1.0f;
        public Color SkinColor => SkinTones[Mathf.Clamp(SkinToneIndex, 0, SkinTones.Length - 1)];
        public Color HairColor => HairColors[Mathf.Clamp(HairColorIndex, 0, HairColors.Length - 1)];
        public Color EyeColor => EyeColors[Mathf.Clamp(EyeColorIndex, 0, EyeColors.Length - 1)];
        public Color LoinclothColor => LoinclothColors[Mathf.Clamp(LoinclothColorIndex, 0, LoinclothColors.Length - 1)];
        public event Action OnAppearanceChanged;
        public static CharacterAppearanceManager EnsureExists()
        {
            if (Instance != null) return Instance;
            Instance = FindAnyObjectByType<CharacterAppearanceManager>();
            if (Instance != null) return Instance;
            var go = new GameObject("CharacterAppearanceManager");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            Instance = go.AddComponent<CharacterAppearanceManager>();
            return Instance;
        }
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Load();
        }
        public void Load()
        {
            PlayerName = PlayerPrefs.GetString(Prefix + "Name", "Строитель");
            if (string.IsNullOrWhiteSpace(PlayerName)) PlayerName = "Строитель";
            SkinToneIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Skin", 2), 0, SkinTones.Length - 1);
            HairStyleIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Hair", 0), 0, HairStyleLabels.Length - 1);
            BeardStyleIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Beard", 0), 0, BeardStyleLabels.Length - 1);
            HairColorIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "HairCol", 0), 0, HairColors.Length - 1);
            EyeColorIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "EyeCol", 0), 0, EyeColors.Length - 1);
            LoinclothColorIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "LoinCol", 0), 0, LoinclothColors.Length - 1);
            HeightScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Height", 1.0f), 0.92f, 1.08f);
            BuildScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Build", 1.0f), 0.90f, 1.14f);
            ApplyAll(false);
        }
        public void Save()
        {
            PlayerPrefs.SetString(Prefix + "Name", string.IsNullOrWhiteSpace(PlayerName) ? "Строитель" : PlayerName.Trim());
            PlayerPrefs.SetInt(Prefix + "Skin", Mathf.Clamp(SkinToneIndex, 0, SkinTones.Length - 1));
            PlayerPrefs.SetInt(Prefix + "Hair", Mathf.Clamp(HairStyleIndex, 0, HairStyleLabels.Length - 1));
            PlayerPrefs.SetInt(Prefix + "Beard", Mathf.Clamp(BeardStyleIndex, 0, BeardStyleLabels.Length - 1));
            PlayerPrefs.SetInt(Prefix + "HairCol", Mathf.Clamp(HairColorIndex, 0, HairColors.Length - 1));
            PlayerPrefs.SetInt(Prefix + "EyeCol", Mathf.Clamp(EyeColorIndex, 0, EyeColors.Length - 1));
            PlayerPrefs.SetInt(Prefix + "LoinCol", Mathf.Clamp(LoinclothColorIndex, 0, LoinclothColors.Length - 1));
            PlayerPrefs.SetFloat(Prefix + "Height", Mathf.Clamp(HeightScale, 0.92f, 1.08f));
            PlayerPrefs.SetFloat(Prefix + "Build", Mathf.Clamp(BuildScale, 0.90f, 1.14f));
            PlayerPrefs.Save();
        }
        public void ApplyAll(bool saveToDisk = true)
        {
            if (IndusBuilder.Networking.CoopNetworkManager.Instance != null && !string.IsNullOrWhiteSpace(PlayerName))
            {
                IndusBuilder.Networking.CoopNetworkManager.Instance.LocalPlayerName = PlayerName.Trim();
            }
            if (saveToDisk) Save();
            OnAppearanceChanged?.Invoke();
        }
        public void Randomize()
        {
            SkinToneIndex = UnityEngine.Random.Range(0, SkinTones.Length);
            HairStyleIndex = UnityEngine.Random.Range(0, HairStyleLabels.Length);
            BeardStyleIndex = UnityEngine.Random.Range(0, BeardStyleLabels.Length);
            HairColorIndex = UnityEngine.Random.Range(0, HairColors.Length);
            EyeColorIndex = UnityEngine.Random.Range(0, EyeColors.Length);
            LoinclothColorIndex = UnityEngine.Random.Range(0, LoinclothColors.Length);
            HeightScale = UnityEngine.Random.Range(0.94f, 1.07f);
            BuildScale = UnityEngine.Random.Range(0.92f, 1.12f);
            ApplyAll(true);
        }
        public void ResetDefaults()
        {
            PlayerName = "Строитель";
            SkinToneIndex = 2;
            HairStyleIndex = 0;
            BeardStyleIndex = 0;
            HairColorIndex = 0;
            EyeColorIndex = 0;
            LoinclothColorIndex = 0;
            HeightScale = 1.0f;
            BuildScale = 1.0f;
            ApplyAll(true);
        }
    }
}
