using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Core;
using IndusBuilder.Inventory;
using IndusBuilder.Player;

namespace IndusBuilder.Building
{
    public enum CampStationKind
    {
        Workbench = 0,
        Campfire = 1,
        ClayKiln = 2,
        StorageChest = 3,
        StandingTorch = 4,
        LeafBedroll = 5
    }
    public class CampStationPiece : MonoBehaviour
    {
        private static readonly List<CampStationPiece> ActiveStations = new List<CampStationPiece>();
        private static Material _fireParticleMat;
        private static Mesh _fireCubeMesh;
        [SerializeField] private CampStationKind _kind = CampStationKind.Workbench;
        [SerializeField] private Vector3 _boundsSize = new Vector3(1.2f, 0.85f, 0.8f);
        private readonly List<ItemSlotData> _storedItems = new List<ItemSlotData>();
        private bool _isLit;
        private float _fuelTimer;
        private float _charcoalTimer;
        private int _kilnMode;
        private float _kilnTimer;
        private int _kilnReadyCount;
        private ItemType _kilnReadyItem = ItemType.None;
        private int _kilnReadyBonus;
        private float _cookTimer;
        private ItemType _cookReadyItem = ItemType.None;
        private float _bedHealCooldown;
        private float _noiseSeed;
        private Light _fireLight;
        private ParticleSystem _fireFx;
        private AudioSource _fireAudio;
        private GameObject _glowChild;
        public CampStationKind Kind => _kind;
        public Vector3 BoundsSize => _boundsSize;
        public bool IsLit => _isLit || _kilnTimer > 0f;
        public int StoredCount => _storedItems.Count;
        public static bool IsNearWorkbench(Vector3 pos, float maxDist = 8.5f)
        {
            float sq = maxDist * maxDist;
            for (int i = 0; i < ActiveStations.Count; i++)
            {
                var s = ActiveStations[i];
                if (s == null || s._kind != CampStationKind.Workbench) continue;
                if ((s.transform.position - pos).sqrMagnitude <= sq) return true;
            }
            return false;
        }
        public static float GetWarmthBonusAt(Vector3 pos)
        {
            float best = 0f;
            for (int i = 0; i < ActiveStations.Count; i++)
            {
                var s = ActiveStations[i];
                if (s == null || !s.IsLit) continue;
                float d = Vector3.Distance(s.transform.position, pos);
                if (s._kind == CampStationKind.Campfire && d < 7.5f)
                {
                    best = Mathf.Max(best, Mathf.Lerp(26f, 0f, d / 7.5f));
                }
                else if (s._kind == CampStationKind.ClayKiln && d < 6.0f)
                {
                    best = Mathf.Max(best, Mathf.Lerp(22f, 0f, d / 6.0f));
                }
                else if (s._kind == CampStationKind.StandingTorch && d < 4.5f)
                {
                    best = Mathf.Max(best, Mathf.Lerp(10f, 0f, d / 4.5f));
                }
            }
            return best;
        }
        public static bool IsNearFireSource(Vector3 pos, float maxDist = 3.5f)
        {
            float sq = maxDist * maxDist;
            for (int i = 0; i < ActiveStations.Count; i++)
            {
                var s = ActiveStations[i];
                if (s == null || !s.IsLit) continue;
                if ((s.transform.position - pos).sqrMagnitude <= sq) return true;
            }
            return false;
        }
        private void OnEnable()
        {
            if (!ActiveStations.Contains(this)) ActiveStations.Add(this);
        }
        private void OnDisable()
        {
            ActiveStations.Remove(this);
        }
        public void Configure(CampStationKind kind, Vector3 boundsSize)
        {
            _kind = kind;
            _boundsSize = boundsSize;
            _noiseSeed = Random.Range(0f, 100f);
            FindGlowChild();
            if (kind == CampStationKind.Campfire || kind == CampStationKind.ClayKiln || kind == CampStationKind.StandingTorch)
            {
                EnsureFireVisuals();
            }
            if (kind == CampStationKind.StandingTorch)
            {
                _isLit = true;
                _fuelTimer = 600f;
            }
            else if (kind == CampStationKind.Campfire)
            {
                _fuelTimer = 180f;
            }
            SyncFireVisuals();
        }
        private void FindGlowChild()
        {
            var trs = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                if (trs[i].name == "EmberGlow" || trs[i].name == "FireGlow")
                {
                    _glowChild = trs[i].gameObject;
                    break;
                }
            }
        }
        private static Material GetFireMaterial()
        {
            if (_fireParticleMat != null) return _fireParticleMat;
            _fireParticleMat = IndusBuilder.Player.ToolController.CreateSafeMaterial(true, new Color(1.0f, 0.56f, 0.14f, 1f));
            return _fireParticleMat;
        }
        private static Mesh GetFireCubeMesh()
        {
            if (_fireCubeMesh != null) return _fireCubeMesh;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _fireCubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            return _fireCubeMesh;
        }
        private void EnsureFireVisuals()
        {
            Vector3 localOff = _kind == CampStationKind.ClayKiln
                ? new Vector3(0f, 0.34f, 0.45f)
                : (_kind == CampStationKind.StandingTorch ? new Vector3(0f, 0.88f, 0f) : new Vector3(0f, 0.28f, 0f));
            if (_fireLight == null)
            {
                var lgo = new GameObject("StationFireLight");
                lgo.transform.SetParent(transform, false);
                lgo.transform.localPosition = localOff + Vector3.up * 0.22f;
                _fireLight = lgo.AddComponent<Light>();
                _fireLight.type = LightType.Point;
                _fireLight.color = new Color(1.0f, 0.62f, 0.24f, 1f);
                _fireLight.range = _kind == CampStationKind.StandingTorch ? 9.5f : (_kind == CampStationKind.Campfire ? 12.5f : 8.5f);
                _fireLight.intensity = 0f;
                _fireLight.enabled = false;
            }
            if (_fireFx == null)
            {
                var pgo = new GameObject("StationFireFX");
                pgo.transform.SetParent(transform, false);
                pgo.transform.localPosition = localOff;
                _fireFx = pgo.AddComponent<ParticleSystem>();
                var main = _fireFx.main;
                main.playOnAwake = false;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.55f);
                main.startSize = _kind == CampStationKind.StandingTorch
                    ? new ParticleSystem.MinMaxCurve(0.032f, 0.068f)
                    : new ParticleSystem.MinMaxCurve(0.055f, 0.115f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.72f, 0.18f, 1f), new Color(0.95f, 0.30f, 0.06f, 1f));
                main.gravityModifier = -0.35f;
                var em = _fireFx.emission;
                em.rateOverTime = _kind == CampStationKind.StandingTorch ? 14f : 22f;
                var shape = _fireFx.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = _kind == CampStationKind.StandingTorch ? 18f : 26f;
                shape.radius = _kind == CampStationKind.StandingTorch ? 0.04f : 0.14f;
                pgo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var pr = pgo.GetComponent<ParticleSystemRenderer>();
                pr.renderMode = ParticleSystemRenderMode.Mesh;
                pr.mesh = GetFireCubeMesh();
                pr.sharedMaterial = GetFireMaterial();
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (_fireAudio == null && _kind != CampStationKind.StandingTorch && JungleAudioManager.Instance != null && JungleAudioManager.Instance.FireCrackleClip != null)
            {
                _fireAudio = gameObject.AddComponent<AudioSource>();
                _fireAudio.clip = JungleAudioManager.Instance.FireCrackleClip;
                _fireAudio.loop = true;
                _fireAudio.spatialBlend = 1f;
                _fireAudio.minDistance = 2f;
                _fireAudio.maxDistance = 14f;
                _fireAudio.volume = 0.42f;
            }
        }
        private void SyncFireVisuals()
        {
            bool lit = IsLit;
            if (_glowChild != null) _glowChild.SetActive(lit);
            if (_fireLight != null) _fireLight.enabled = lit;
            if (_fireFx != null)
            {
                if (lit && !_fireFx.isPlaying) _fireFx.Play();
                else if (!lit && _fireFx.isPlaying) _fireFx.Stop();
            }
            if (_fireAudio != null)
            {
                if (lit && !_fireAudio.isPlaying && Application.isPlaying) _fireAudio.Play();
                else if (!lit && _fireAudio.isPlaying) _fireAudio.Stop();
            }
        }
        private void Update()
        {
            if (_bedHealCooldown > 0f) _bedHealCooldown = Mathf.Max(0f, _bedHealCooldown - Time.deltaTime);
            if (IsLit)
            {
                if (_fireLight != null)
                {
                    float n = Mathf.PerlinNoise(Time.time * 7.5f, _noiseSeed);
                    float baseI = _kind == CampStationKind.StandingTorch ? 2.4f : (_kind == CampStationKind.Campfire ? 3.2f : 2.1f);
                    _fireLight.intensity = baseI + (n - 0.5f) * 1.1f;
                }
                if (_kind == CampStationKind.Campfire)
                {
                    _fuelTimer -= Time.deltaTime;
                    _charcoalTimer += Time.deltaTime;
                    if (_cookTimer > 0f)
                    {
                        _cookTimer -= Time.deltaTime;
                        if (_cookTimer <= 0f)
                        {
                            _cookTimer = 0f;
                            _kilnReadyItem = _cookReadyItem;
                            _kilnReadyCount = 1;
                            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                            BroadcastNetState();
                        }
                    }
                    if (_charcoalTimer >= 18f)
                    {
                        _charcoalTimer = 0f;
                        if (_cookTimer <= 0f && (_kilnReadyItem == ItemType.None || _kilnReadyItem == ItemType.Charcoal) && _kilnReadyCount < 6)
                        {
                            _kilnReadyItem = ItemType.Charcoal;
                            _kilnReadyCount++;
                            BroadcastNetState();
                        }
                    }
                    if (_fuelTimer <= 0f)
                    {
                        _fuelTimer = 0f;
                        _isLit = false;
                        SyncFireVisuals();
                        BroadcastNetState();
                    }
                }
                else if (_kind == CampStationKind.ClayKiln && _kilnTimer > 0f)
                {
                    _kilnTimer -= Time.deltaTime;
                    if (_kilnTimer <= 0f)
                    {
                        _kilnTimer = 0f;
                        if (_kilnMode == 1)
                        {
                            _kilnReadyItem = ItemType.ClayBrick;
                            _kilnReadyCount = 8;
                            _kilnReadyBonus = 0;
                        }
                        else if (_kilnMode == 3)
                        {
                            _kilnReadyItem = ItemType.IronIngot;
                            _kilnReadyCount = 2;
                            _kilnReadyBonus = 0;
                        }
                        else
                        {
                            _kilnReadyItem = ItemType.Quicklime;
                            _kilnReadyCount = 4;
                            _kilnReadyBonus = 0;
                        }
                        _kilnMode = 0;
                        SyncFireVisuals();
                        BroadcastNetState();
                    }
                }
            }
        }
        public string ExportNetState()
        {
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new System.Text.StringBuilder(160);
            sb.Append(_isLit ? "1" : "0").Append(',')
                .Append(_fuelTimer.ToString("F1", ic)).Append(',')
                .Append(_kilnMode).Append(',')
                .Append(_kilnTimer.ToString("F1", ic)).Append(',')
                .Append((int)_kilnReadyItem).Append(',')
                .Append(_kilnReadyCount).Append(',')
                .Append(_cookTimer.ToString("F1", ic)).Append(',')
                .Append((int)_cookReadyItem).Append(',')
                .Append(_charcoalTimer.ToString("F1", ic)).Append('|');
            for (int i = 0; i < _storedItems.Count; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append((int)_storedItems[i].Item).Append(':').Append(_storedItems[i].Count).Append(':').Append(_storedItems[i].Durability.ToString("F1", ic));
            }
            return sb.ToString();
        }
        public void ApplyNetState(string payload)
        {
            if (string.IsNullOrEmpty(payload)) return;
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            string[] parts = payload.Split('|');
            string[] f = parts[0].Split(',');
            if (f.Length >= 9)
            {
                _isLit = f[0] == "1";
                float.TryParse(f[1], System.Globalization.NumberStyles.Float, ic, out _fuelTimer);
                int.TryParse(f[2], out _kilnMode);
                float.TryParse(f[3], System.Globalization.NumberStyles.Float, ic, out _kilnTimer);
                if (int.TryParse(f[4], out int kr)) _kilnReadyItem = (ItemType)kr;
                int.TryParse(f[5], out _kilnReadyCount);
                float.TryParse(f[6], System.Globalization.NumberStyles.Float, ic, out _cookTimer);
                if (int.TryParse(f[7], out int cr)) _cookReadyItem = (ItemType)cr;
                float.TryParse(f[8], System.Globalization.NumberStyles.Float, ic, out _charcoalTimer);
            }
            if (parts.Length >= 2)
            {
                _storedItems.Clear();
                if (!string.IsNullOrEmpty(parts[1]))
                {
                    string[] items = parts[1].Split(';');
                    for (int i = 0; i < items.Length; i++)
                    {
                        string[] s = items[i].Split(':');
                        if (s.Length < 2) continue;
                        if (int.TryParse(s[0], out int it) && int.TryParse(s[1], out int cnt))
                        {
                            float dur = s.Length >= 3 && float.TryParse(s[2], System.Globalization.NumberStyles.Float, ic, out float dv) ? dv : 0f;
                            _storedItems.Add(new ItemSlotData { Item = (ItemType)it, Count = cnt, Durability = dur });
                        }
                    }
                }
            }
            SyncFireVisuals();
        }
        private void BroadcastNetState()
        {
            if (IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote || !IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive) return;
            IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastStationState(transform.position, ExportNetState());
        }
        public void SetLit(bool lit)
        {
            _isLit = lit;
            if (lit && _fuelTimer < 15f) _fuelTimer = 180f;
            SyncFireVisuals();
        }
        public float FuelTimer => _fuelTimer;
        public List<ItemSlotData> ExportChestItems()
        {
            return new List<ItemSlotData>(_storedItems);
        }
        public void RestoreStationState(bool lit, float fuel, List<ItemSlotData> items)
        {
            _isLit = lit;
            _fuelTimer = Mathf.Max(0f, fuel);
            _storedItems.Clear();
            if (items != null) _storedItems.AddRange(items);
            SyncFireVisuals();
        }
        public void ExportProcessState(out int kilnMode, out float kilnTimer, out int kilnReadyItem, out int kilnReadyCount, out float cookTimer, out int cookReadyItem, out float charcoalTimer)
        {
            kilnMode = _kilnMode;
            kilnTimer = _kilnTimer;
            kilnReadyItem = (int)_kilnReadyItem;
            kilnReadyCount = _kilnReadyCount;
            cookTimer = _cookTimer;
            cookReadyItem = (int)_cookReadyItem;
            charcoalTimer = _charcoalTimer;
        }
        public void RestoreProcessState(int kilnMode, float kilnTimer, int kilnReadyItem, int kilnReadyCount, float cookTimer, int cookReadyItem, float charcoalTimer)
        {
            _kilnMode = kilnMode;
            _kilnTimer = Mathf.Max(0f, kilnTimer);
            _kilnReadyItem = (ItemType)kilnReadyItem;
            _kilnReadyCount = Mathf.Max(0, kilnReadyCount);
            _cookTimer = Mathf.Max(0f, cookTimer);
            _cookReadyItem = (ItemType)cookReadyItem;
            _charcoalTimer = Mathf.Max(0f, charcoalTimer);
            SyncFireVisuals();
        }
        public void ForceStartKilnBricks()
        {
            if (_kind != CampStationKind.ClayKiln) return;
            _kilnMode = 1;
            _kilnTimer = 10f;
            SyncFireVisuals();
        }
        public void ForceStartKilnIron()
        {
            if (_kind != CampStationKind.ClayKiln) return;
            _kilnMode = 3;
            _kilnTimer = 12f;
            SyncFireVisuals();
        }
        public void ForceFinishKilnForTest()
        {
            if (_kind != CampStationKind.ClayKiln || _kilnTimer <= 0f) return;
            _kilnTimer = 0.001f;
        }
        public ItemType KilnReadyItem => _kilnReadyItem;
        public int KilnReadyCount => _kilnReadyCount;
        public bool Interact(IPlayerInteractor player)
        {
            bool changed = InteractInternal(player);
            if (changed && _kind != CampStationKind.Workbench && _kind != CampStationKind.LeafBedroll) BroadcastNetState();
            return changed;
        }
        private bool InteractInternal(IPlayerInteractor player)
        {
            if (player == null || player.Inventory == null) return false;
            switch (_kind)
            {
                case CampStationKind.Workbench:
                {
                    var rig = Object.FindAnyObjectByType<PlayerRigSwitcher>();
                    if (rig != null) rig.SetMenuMode(UiMenuMode.Crafting);
                    else if (player.Tutorial != null) player.Tutorial.ShowToast("Верстак активен — открыт продвинутый крафт [Q]", false);
                    return true;
                }
                case CampStationKind.Campfire:
                {
                    if (_cookTimer <= 0f && _kilnReadyCount > 0 && _kilnReadyItem != ItemType.None)
                    {
                        int left = player.Inventory.AddItem(_kilnReadyItem, _kilnReadyCount);
                        _kilnReadyCount = left;
                        if (left == 0)
                        {
                            _kilnReadyItem = ItemType.None;
                            _cookReadyItem = ItemType.None;
                        }
                        if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                        return true;
                    }
                    if (_isLit && _cookTimer <= 0f)
                    {
                        ItemType raw = (player.ActiveItem == ItemType.RawMeat || player.ActiveItem == ItemType.RawFish)
                            ? player.ActiveItem
                            : (player.Inventory.GetCount(ItemType.RawMeat) > 0 ? ItemType.RawMeat : (player.Inventory.GetCount(ItemType.RawFish) > 0 ? ItemType.RawFish : ItemType.None));
                        if (raw != ItemType.None && (player.ActiveItem == raw || player.ActiveItem == ItemType.None))
                        {
                            player.Inventory.RemoveItem(raw, 1);
                            _cookReadyItem = raw == ItemType.RawMeat ? ItemType.CookedMeat : ItemType.CookedFish;
                            _kilnReadyItem = _cookReadyItem;
                            _kilnReadyCount = 0;
                            _cookTimer = 4.0f;
                            if (player.Tutorial != null) player.Tutorial.ShowToast("Жарка началась (4 с)", false);
                            return true;
                        }
                    }
                    if (_cookTimer > 0f)
                    {
                        if (player.Tutorial != null) player.Tutorial.ShowToast($"Жарка: {Mathf.CeilToInt(_cookTimer)} с", false);
                        return false;
                    }
                    if (!_isLit && player.Inventory.GetCount(ItemType.Stick) > 0 && _fuelTimer < 60f)
                    {
                        player.Inventory.RemoveItem(ItemType.Stick, 1);
                        _fuelTimer += 120f;
                    }
                    _isLit = !_isLit;
                    if (_isLit && _fuelTimer <= 0f) _fuelTimer = 120f;
                    SyncFireVisuals();
                    if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(transform.position);
                    return true;
                }
                case CampStationKind.LeafBedroll:
                {
                    player.Inventory.SetRespawnPoint(transform.position + Vector3.up * 0.35f);
                    var atm = Object.FindAnyObjectByType<IndusBuilder.World.DayNightAtmosphere>();
                    if (atm != null && (atm.TimeOfDay < 6.5f || atm.TimeOfDay >= 18.5f))
                    {
                        atm.SetTimeConfig(7.0f, true);
                        if (!IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote && IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive) IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastWorldTime(7.0f);
                        player.Inventory.WarmUp(36.6f, 25f);
                        if (player.Tutorial != null) player.Tutorial.ShowToast("Доброе утро! Вы отдохнули и согрелись", false);
                    }
                    else
                    {
                        if (_bedHealCooldown <= 0f)
                        {
                            player.Inventory.WarmUp(36.6f, 10f);
                            _bedHealCooldown = 60f;
                            if (player.Tutorial != null) player.Tutorial.ShowToast("Точка возрождения установлена (+10 HP)", false);
                        }
                        else if (player.Tutorial != null)
                        {
                            player.Tutorial.ShowToast($"Точка возрождения установлена (отдых через {Mathf.CeilToInt(_bedHealCooldown)} с)", false);
                        }
                    }
                    return true;
                }
                case CampStationKind.ClayKiln:
                {
                    if (_kilnReadyCount > 0 && _kilnReadyItem != ItemType.None)
                    {
                        int left = player.Inventory.AddItem(_kilnReadyItem, _kilnReadyCount);
                        if (_kilnReadyBonus > 0)
                        {
                            player.Inventory.AddItem(ItemType.Charcoal, _kilnReadyBonus);
                            _kilnReadyBonus = 0;
                        }
                        _kilnReadyCount = left;
                        if (left == 0) _kilnReadyItem = ItemType.None;
                        if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                        return true;
                    }
                    if (_kilnTimer > 0f)
                    {
                        if (player.Tutorial != null) player.Tutorial.ShowToast($"Обжиг: {Mathf.CeilToInt(_kilnTimer)} с", false);
                        return false;
                    }
                    bool hasSulfur = player.Inventory.GetCount(ItemType.SulfurPowder) >= 1;
                    bool hasCharcoal = player.Inventory.GetCount(ItemType.Charcoal) >= 1;
                    bool useIron = player.Inventory.GetCount(ItemType.IronOre) >= 3 && (player.ActiveItem == ItemType.IronOre || player.Inventory.GetCount(ItemType.RawClay) < 4);
                    bool useLime = !useIron && player.Inventory.GetCount(ItemType.Limestone) >= 3 && player.ActiveItem == ItemType.Limestone;
                    bool useClay = !useIron && !useLime && player.Inventory.GetCount(ItemType.RawClay) >= 4;
                    bool useLimeFallback = !useIron && !useLime && !useClay && player.Inventory.GetCount(ItemType.Limestone) >= 3;
                    if (!useIron && !useLime && !useClay && !useLimeFallback)
                    {
                        if (player.Tutorial != null) player.Tutorial.ShowToast("Нужно 4 глины, 3 известняка или 3 железной руды", true);
                        return false;
                    }
                    if (!hasSulfur && !hasCharcoal)
                    {
                        if (player.Tutorial != null) player.Tutorial.ShowToast("Для печи нужен древесный уголь или порох", true);
                        return false;
                    }
                    bool fastFuel = hasSulfur;
                    player.Inventory.RemoveItem(fastFuel ? ItemType.SulfurPowder : ItemType.Charcoal, 1);
                    if (useIron)
                    {
                        player.Inventory.RemoveItem(ItemType.IronOre, 3);
                        _kilnMode = 3;
                        _kilnTimer = fastFuel ? 6f : 12f;
                        SyncFireVisuals();
                        if (player.Tutorial != null) player.Tutorial.ShowToast($"Плавка железа началась ({Mathf.RoundToInt(_kilnTimer)} с)", false);
                        return true;
                    }
                    if (useLime || useLimeFallback)
                    {
                        player.Inventory.RemoveItem(ItemType.Limestone, 3);
                        _kilnMode = 2;
                        _kilnTimer = fastFuel ? 5f : 10f;
                        SyncFireVisuals();
                        return true;
                    }
                    player.Inventory.RemoveItem(ItemType.RawClay, 4);
                    _kilnMode = 1;
                    _kilnTimer = fastFuel ? 5f : 10f;
                    SyncFireVisuals();
                    if (player.Tutorial != null) player.Tutorial.ShowToast($"Обжиг кирпичей начался ({Mathf.RoundToInt(_kilnTimer)} с)", false);
                    return true;
                }
                case CampStationKind.StorageChest:
                {
                    if (!player.Inventory.ActiveHotbarSlot.IsEmpty && _storedItems.Count < 12)
                    {
                        if (player.Inventory.TryRemoveActiveSlot(out ItemSlotData slot))
                        {
                            _storedItems.Add(slot);
                            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                            return true;
                        }
                    }
                    if (_storedItems.Count > 0)
                    {
                        var last = _storedItems[_storedItems.Count - 1];
                        int left = player.Inventory.AddItem(last.Item, last.Count);
                        if (left <= 0)
                        {
                            _storedItems.RemoveAt(_storedItems.Count - 1);
                            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                            return true;
                        }
                        last.Count = left;
                        _storedItems[_storedItems.Count - 1] = last;
                    }
                    return false;
                }
                case CampStationKind.StandingTorch:
                {
                    _isLit = !_isLit;
                    SyncFireVisuals();
                    if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(transform.position);
                    return true;
                }
            }
            return false;
        }
        public ItemType GetItemType()
        {
            return _kind switch
            {
                CampStationKind.Workbench => ItemType.Workbench,
                CampStationKind.Campfire => ItemType.Campfire,
                CampStationKind.ClayKiln => ItemType.ClayKiln,
                CampStationKind.StorageChest => ItemType.StorageChest,
                CampStationKind.StandingTorch => ItemType.ResinTorch,
                CampStationKind.LeafBedroll => ItemType.LeafBedroll,
                _ => ItemType.None
            };
        }
        private void DropContents()
        {
            for (int i = 0; i < _storedItems.Count; i++)
            {
                WorldPickupItem.SpawnDrop(_storedItems[i].Item, _storedItems[i].Count, transform.position + Vector3.up * 0.45f, Random.insideUnitSphere * 0.7f + Vector3.up * 1.1f);
            }
            _storedItems.Clear();
            if (_kilnReadyCount > 0 && _kilnReadyItem != ItemType.None)
            {
                WorldPickupItem.SpawnDrop(_kilnReadyItem, _kilnReadyCount, transform.position + Vector3.up * 0.45f, Random.insideUnitSphere * 0.7f + Vector3.up * 1.1f);
                _kilnReadyCount = 0;
            }
        }
        public void Dismantle(IPlayerInteractor player)
        {
            DropContents();
            ItemType t = GetItemType();
            if (t != ItemType.None)
            {
                if (player != null && player.Inventory != null)
                {
                    int left = player.Inventory.AddItem(t, 1);
                    if (left > 0) WorldPickupItem.SpawnDrop(t, 1, transform.position + Vector3.up * 0.35f, Vector3.up * 1.2f);
                }
                else
                {
                    WorldPickupItem.SpawnDrop(t, 1, transform.position + Vector3.up * 0.35f, Vector3.up * 1.2f);
                }
            }
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop(transform.position);
            Destroy(gameObject);
        }
        public void CollapseUndermined()
        {
            DropContents();
            ItemType drop = _kind switch
            {
                CampStationKind.Workbench => ItemType.TimberLog,
                CampStationKind.Campfire => ItemType.Stone,
                CampStationKind.ClayKiln => ItemType.RawClay,
                CampStationKind.StorageChest => ItemType.BambooWood,
                CampStationKind.LeafBedroll => ItemType.PalmLeaf,
                _ => ItemType.ResinTorch
            };
            int cnt = _kind == CampStationKind.StandingTorch ? 1 : 2;
            WorldPickupItem.SpawnDrop(drop, cnt, transform.position + Vector3.up * 0.3f, Random.insideUnitSphere * 0.6f + Vector3.up * 1.0f);
            var tut = Object.FindAnyObjectByType<TutorialManager>();
            if (tut != null) tut.ShowToast("Станция обрушилась — подкопана опора", true);
            Destroy(gameObject);
        }
        public string GetPromptText(ItemType activeItem)
        {
            return _kind switch
            {
                CampStationKind.Workbench => "Верстак — [E] Открыть крафт | [X] Разобрать",
                CampStationKind.Campfire => _cookTimer > 0f
                    ? $"Костёр — жарка ({Mathf.CeilToInt(_cookTimer)} с)"
                    : (_kilnReadyCount > 0
                        ? $"Костёр — [E] Забрать {(ItemRegistry.Get(_kilnReadyItem)?.DisplayName ?? "готовое")} (×{_kilnReadyCount}) | [X] Разобрать"
                        : (_isLit ? "Костёр (горит) — [E] Жарить мясо/рыбу или потушить | [X] Разобрать" : "Костёр — [E] Зажечь | [X] Разобрать")),
                CampStationKind.LeafBedroll => "Шалаш-лежанка — [E] Отдохнуть / точка возрождения | [X] Разобрать",
                CampStationKind.ClayKiln => _kilnReadyCount > 0
                    ? $"Глиняная печь — [E] Забрать {(ItemRegistry.Get(_kilnReadyItem)?.DisplayName ?? "готовое")} (×{_kilnReadyCount}) | [X] Разобрать"
                    : (_kilnTimer > 0f ? $"Глиняная печь — обжиг ({Mathf.CeilToInt(_kilnTimer)} с)" : "Глиняная печь — [E] 4 глины / 3 известняка / 3 руды | [X] Разобрать"),
                CampStationKind.StorageChest => activeItem != ItemType.None && _storedItems.Count < 12
                    ? $"Плетёный сундук [{_storedItems.Count}/12] — [E] Положить | [X] Разобрать"
                    : $"Плетёный сундук [{_storedItems.Count}/12] — [E] Забрать | [X] Разобрать",
                CampStationKind.StandingTorch => _isLit ? "Факел (горит) — [E] Потушить | [X] Забрать" : "Факел — [E] Зажечь | [X] Забрать",
                _ => string.Empty
            };
        }
    }
}
