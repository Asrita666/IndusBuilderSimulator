using TMPro;
using UnityEngine;

namespace IndusBuilder.Networking
{
    public class RemotePlayerAvatar : MonoBehaviour
    {
        public string PeerId;
        public string DisplayName = "Игрок";
        private Vector3 _targetPos;
        private float _targetYaw;
        private TextMeshPro _nameTag;
        private Transform _headObj;
        public void Setup(string peerId, string displayName)
        {
            PeerId = peerId;
            DisplayName = string.IsNullOrEmpty(displayName) ? "Игрок" : displayName;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.56f, 0.72f, 0.42f);
            Destroy(body.GetComponent<Collider>());
            var br = body.GetComponent<Renderer>();
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var bm = new Material(sh);
            bm.color = new Color(0.28f, 0.46f, 0.54f, 1f);
            br.sharedMaterial = bm;
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.66f, 0f);
            head.transform.localScale = Vector3.one * 0.34f;
            Destroy(head.GetComponent<Collider>());
            var hm = new Material(sh);
            hm.color = new Color(0.76f, 0.58f, 0.44f, 1f);
            head.GetComponent<Renderer>().sharedMaterial = hm;
            _headObj = head.transform;
            var tagGo = new GameObject("NameTag");
            tagGo.transform.SetParent(transform, false);
            tagGo.transform.localPosition = new Vector3(0f, 2.08f, 0f);
            _nameTag = tagGo.AddComponent<TextMeshPro>();
            _nameTag.text = DisplayName;
            _nameTag.fontSize = 2.4f;
            _nameTag.alignment = TextAlignmentOptions.Center;
            _nameTag.color = new Color(0.95f, 0.93f, 0.88f, 1f);
        }
        public void ApplyNetState(Vector3 pos, float yaw, string name)
        {
            _targetPos = pos;
            _targetYaw = yaw;
            if (!string.IsNullOrEmpty(name) && name != DisplayName)
            {
                DisplayName = name;
                if (_nameTag != null) _nameTag.text = name;
            }
        }
        private void Update()
        {
            transform.position = Vector3.Lerp(transform.position, _targetPos, Time.deltaTime * 12f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _targetYaw, 0f), Time.deltaTime * 12f);
            if (_nameTag != null && Camera.main != null)
            {
                _nameTag.transform.rotation = Quaternion.LookRotation(_nameTag.transform.position - Camera.main.transform.position, Vector3.up);
            }
        }
    }
}
