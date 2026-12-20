using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Character;
using IndusBuilder.Inventory;
namespace IndusBuilder.Character
{
    public class PlayerRagdollCorpse : MonoBehaviour
    {
        private float _age;
        private float _lifetime = 18f;
        private bool _sinking;
        private float _sinkElapsed;
        private readonly List<Rigidbody> _bodies = new List<Rigidbody>();
        public int BodyCount => _bodies.Count;
        public bool IsSinking => _sinking;
        public static PlayerRagdollCorpse Spawn(GameObject survivorPrefab, Vector3 pos, float yaw, string appearancePayload, Vector3 hitImpulse, float lifetimeSeconds = 18f)
        {
            if (survivorPrefab == null) return null;
            var root = new GameObject("PlayerRagdollCorpse");
            root.layer = 2;
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var model = Instantiate(survivorPrefab, root.transform);
            model.name = "SurvivorModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
            SetLayerRecursive(root.transform, 2);
            var corpse = root.AddComponent<PlayerRagdollCorpse>();
            corpse._lifetime = Mathf.Max(2f, lifetimeSeconds);
            corpse.ApplyAppearance(model.transform, appearancePayload);
            corpse.BuildRagdollPhysics(model.transform, hitImpulse);
            return corpse;
        }
        private static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i), layer);
        }
        private void ApplyAppearance(Transform modelRoot, string payload)
        {
            var clothMap = new (ItemType item, string name)[]
            {
                (ItemType.ClothLeafHat, "Cloth_Head_LeafHat"),
                (ItemType.ClothDesertTurban, "Cloth_Head_DesertTurban"),
                (ItemType.ClothFurHood, "Cloth_Head_FurHood"),
                (ItemType.ClothIronHelm, "Cloth_Head_IronHelm"),
                (ItemType.ClothFiberVest, "Cloth_Torso_FiberVest"),
                (ItemType.ClothHideCoat, "Cloth_Torso_HideCoat"),
                (ItemType.ClothBambooArmor, "Cloth_Torso_BambooArmor"),
                (ItemType.ClothIronCuirass, "Cloth_Torso_IronCuirass"),
                (ItemType.ClothWraps, "Cloth_Legs_ClothWraps"),
                (ItemType.ClothHidePants, "Cloth_Legs_HidePants"),
                (ItemType.ClothIronGreaves, "Cloth_Legs_IronGreaves"),
                (ItemType.ClothSandals, "Cloth_Feet_Sandals"),
                (ItemType.ClothFurBoots, "Cloth_Feet_FurBoots"),
                (ItemType.ClothIronBoots, "Cloth_Feet_IronBoots"),
                (ItemType.ClothBambooPack, "Cloth_Back_BambooPack"),
                (ItemType.ClothHidePack, "Cloth_Back_HidePack")
            };
            string[] hairNames = { "Survivor_Hair_Short", "Survivor_Hair_Long", "Survivor_Hair_Mohawk", "Survivor_Hair_Bun" };
            string[] beardNames = { "Survivor_Beard_Stubble", "Survivor_Beard_Full", "Survivor_Beard_Mustache" };
            var clothByItem = new Dictionary<ItemType, GameObject>();
            var hairNodes = new GameObject[4];
            var beardNodes = new GameObject[3];
            var hairRends = new List<Renderer>();
            var beardRends = new List<Renderer>();
            Renderer bodyRend = null, browsRend = null, eyesRend = null, loinRend = null;
            var all = modelRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var tr = all[i];
                string n = tr.name;
                var rr = tr.GetComponent<Renderer>();
                for (int m = 0; m < clothMap.Length; m++)
                {
                    if (n.Contains(clothMap[m].name) && !clothByItem.ContainsKey(clothMap[m].item))
                    {
                        clothByItem[clothMap[m].item] = tr.gameObject;
                        tr.gameObject.SetActive(false);
                        break;
                    }
                }
                for (int h = 0; h < hairNames.Length; h++)
                {
                    if (n.Contains(hairNames[h]) && hairNodes[h] == null)
                    {
                        hairNodes[h] = tr.gameObject;
                        if (rr != null) hairRends.Add(rr);
                    }
                }
                for (int b = 0; b < beardNames.Length; b++)
                {
                    if (n.Contains(beardNames[b]) && beardNodes[b] == null)
                    {
                        beardNodes[b] = tr.gameObject;
                        if (rr != null) beardRends.Add(rr);
                    }
                }
                if (n.Contains("Survivor_Body") && bodyRend == null) bodyRend = rr;
                else if (n.Contains("Survivor_Brows") && browsRend == null) browsRend = rr;
                else if (n.Contains("Survivor_Eyes") && eyesRend == null) eyesRend = rr;
                else if (n.Contains("Survivor_BaseLoincloth") && loinRend == null) loinRend = rr;
            }
            if (string.IsNullOrEmpty(payload)) return;
            string[] p = payload.Split(',');
            if (p.Length < 13) return;
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            int skin = int.TryParse(p[0], out int v0) ? v0 : 2;
            int hair = int.TryParse(p[1], out int v1) ? v1 : 0;
            int beard = int.TryParse(p[2], out int v2) ? v2 : 0;
            int hCol = int.TryParse(p[3], out int v3) ? v3 : 0;
            int eCol = int.TryParse(p[4], out int v4) ? v4 : 0;
            int lCol = int.TryParse(p[5], out int v5) ? v5 : 0;
            float hSc = float.TryParse(p[6], System.Globalization.NumberStyles.Float, ic, out float f6) ? Mathf.Clamp(f6, 0.90f, 1.12f) : 1f;
            float bSc = float.TryParse(p[7], System.Globalization.NumberStyles.Float, ic, out float f7) ? Mathf.Clamp(f7, 0.88f, 1.16f) : 1f;
            Color sc = CharacterAppearanceManager.SkinTones[Mathf.Clamp(skin, 0, CharacterAppearanceManager.SkinTones.Length - 1)];
            Color hc = CharacterAppearanceManager.HairColors[Mathf.Clamp(hCol, 0, CharacterAppearanceManager.HairColors.Length - 1)];
            Color ec = CharacterAppearanceManager.EyeColors[Mathf.Clamp(eCol, 0, CharacterAppearanceManager.EyeColors.Length - 1)];
            Color lc = CharacterAppearanceManager.LoinclothColors[Mathf.Clamp(lCol, 0, CharacterAppearanceManager.LoinclothColors.Length - 1)];
            for (int i = 0; i < hairNodes.Length; i++) if (hairNodes[i] != null) hairNodes[i].SetActive(i == hair);
            for (int i = 0; i < beardNodes.Length; i++) if (beardNodes[i] != null) beardNodes[i].SetActive(i == beard - 1);
            TintRenderer(bodyRend, sc);
            TintRenderer(browsRend, hc);
            for (int i = 0; i < hairRends.Count; i++) TintRenderer(hairRends[i], hc);
            for (int i = 0; i < beardRends.Count; i++) TintRenderer(beardRends[i], hc);
            TintRenderer(eyesRend, ec);
            TintRenderer(loinRend, lc);
            modelRoot.localScale = new Vector3(bSc, hSc, bSc);
            for (int i = 8; i < 13; i++)
            {
                if (int.TryParse(p[i], out int itemId) && itemId > 0)
                {
                    if (clothByItem.TryGetValue((ItemType)itemId, out var go) && go != null) go.SetActive(true);
                }
            }
        }
        private static void TintRenderer(Renderer r, Color col)
        {
            if (r == null) return;
            Material m = r.material;
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
        }
        private void BuildRagdollPhysics(Transform modelRoot, Vector3 hitImpulse)
        {
            var bones = new Dictionary<string, Transform>();
            var all = modelRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name;
                if (!bones.ContainsKey(n)) bones[n] = all[i];
            }
            if (!bones.TryGetValue("Hips", out Transform hips))
            {
                var rb = gameObject.AddComponent<Rigidbody>();
                rb.mass = 70f;
                var bc = gameObject.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.45f, 1.72f, 0.30f);
                bc.center = new Vector3(0f, 0.86f, 0f);
                rb.AddForce(hitImpulse + Vector3.up * 1.6f, ForceMode.Impulse);
                rb.AddTorque(new Vector3(Random.Range(-18f, 18f), Random.Range(-8f, 8f), Random.Range(-18f, 18f)), ForceMode.Impulse);
                _bodies.Add(rb);
                return;
            }
            var hipsRb = AddBoneBox(hips, new Vector3(0.28f, 0.18f, 0.20f), 16f);
            Rigidbody chestRb = hipsRb;
            if (bones.TryGetValue("Chest", out Transform chest))
            {
                chestRb = AddBoneBox(chest, new Vector3(0.32f, 0.28f, 0.22f), 18f);
                AddJoint(chest, hipsRb, 35f, 30f, 25f);
            }
            if (bones.TryGetValue("Head", out Transform head))
            {
                AddBoneSphere(head, 0.12f, 5f);
                AddJoint(head, chestRb, 45f, 35f, 30f);
            }
            AddLimbChain(bones, "UpperArm_L", "Forearm_L", chestRb, 0.055f, 0.26f, 0.045f, 0.24f, 4f, 3f);
            AddLimbChain(bones, "UpperArm_R", "Forearm_R", chestRb, 0.055f, 0.26f, 0.045f, 0.24f, 4f, 3f);
            AddLimbChain(bones, "Thigh_L", "Shin_L", hipsRb, 0.075f, 0.38f, 0.058f, 0.36f, 9f, 6f);
            AddLimbChain(bones, "Thigh_R", "Shin_R", hipsRb, 0.075f, 0.38f, 0.058f, 0.36f, 9f, 6f);
            Vector3 push = hitImpulse.sqrMagnitude > 0.01f ? hitImpulse.normalized * 3.8f : -transform.forward * 2.8f;
            hipsRb.AddForce(push + Vector3.up * 1.6f, ForceMode.Impulse);
            hipsRb.AddTorque(new Vector3(Random.Range(-10f, 10f), Random.Range(-6f, 6f), Random.Range(-10f, 10f)), ForceMode.Impulse);
            chestRb.AddForce(push * 1.2f, ForceMode.Impulse);
        }
        private void AddLimbChain(Dictionary<string, Transform> bones, string upperName, string lowerName, Rigidbody parentRb, float uRad, float uLen, float lRad, float lLen, float uMass, float lMass)
        {
            if (!bones.TryGetValue(upperName, out Transform upper)) return;
            var uRb = AddBoneCapsule(upper, uRad, uLen, uMass);
            AddJoint(upper, parentRb, 70f, 45f, 35f);
            if (!bones.TryGetValue(lowerName, out Transform lower)) return;
            AddBoneCapsule(lower, lRad, lLen, lMass);
            AddJoint(lower, uRb, 85f, 20f, 20f);
        }
        private Rigidbody AddBoneBox(Transform bone, Vector3 size, float mass)
        {
            bone.gameObject.layer = 2;
            var rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.45f;
            rb.angularDamping = 0.9f;
            rb.maxDepenetrationVelocity = 3f;
            var bc = bone.gameObject.AddComponent<BoxCollider>();
            bc.size = size;
            bc.center = new Vector3(0f, size.y * 0.45f, 0f);
            _bodies.Add(rb);
            return rb;
        }
        private Rigidbody AddBoneSphere(Transform bone, float radius, float mass)
        {
            bone.gameObject.layer = 2;
            var rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.45f;
            rb.angularDamping = 0.9f;
            var sc = bone.gameObject.AddComponent<SphereCollider>();
            sc.radius = radius;
            sc.center = new Vector3(0f, radius * 0.9f, 0f);
            _bodies.Add(rb);
            return rb;
        }
        private Rigidbody AddBoneCapsule(Transform bone, float radius, float height, float mass)
        {
            bone.gameObject.layer = 2;
            var rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.4f;
            rb.angularDamping = 0.8f;
            var cap = bone.gameObject.AddComponent<CapsuleCollider>();
            cap.radius = radius;
            cap.height = Mathf.Max(radius * 2f + 0.02f, height);
            cap.direction = 1;
            cap.center = new Vector3(0f, cap.height * 0.45f, 0f);
            _bodies.Add(rb);
            return rb;
        }
        private static void AddJoint(Transform bone, Rigidbody connected, float swing1, float swing2, float twist)
        {
            var j = bone.gameObject.AddComponent<CharacterJoint>();
            j.connectedBody = connected;
            j.enablePreprocessing = false;
            j.lowTwistLimit = new SoftJointLimit { limit = -twist };
            j.highTwistLimit = new SoftJointLimit { limit = twist };
            j.swing1Limit = new SoftJointLimit { limit = swing1 };
            j.swing2Limit = new SoftJointLimit { limit = swing2 };
        }
        public void ForceExpireForTest()
        {
            _age = _lifetime + 0.01f;
        }
        private void Update()
        {
            if (!_sinking)
            {
                _age += Time.deltaTime;
                if (_age >= _lifetime)
                {
                    _sinking = true;
                    _sinkElapsed = 0f;
                    for (int i = 0; i < _bodies.Count; i++)
                    {
                        if (_bodies[i] == null) continue;
                        _bodies[i].isKinematic = true;
                        _bodies[i].detectCollisions = false;
                    }
                }
            }
            else
            {
                _sinkElapsed += Time.deltaTime;
                transform.position -= Vector3.up * (Time.deltaTime * 0.65f);
                if (_sinkElapsed >= 1.4f) Destroy(gameObject);
            }
        }
    }
}
