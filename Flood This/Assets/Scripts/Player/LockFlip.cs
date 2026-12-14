using UnityEngine;

namespace Player
{
    /// <summary>Keeps a child (such as the HUD) facing the same way when its parent flips.</summary>
    public class LockFlip : MonoBehaviour
    {
        private Vector3 _initialLocalScale;
        private Transform _parent;

        private void Start()
        {
            _parent = transform.parent;
            _initialLocalScale = transform.localScale;
        }

        private void LateUpdate()
        {
            if (_parent == null) return;

            var signFix = _parent.lossyScale.x >= 0 ? 1f : -1f;
            transform.localScale = new Vector3(_initialLocalScale.x * signFix, _initialLocalScale.y, _initialLocalScale.z);
        }
    }
}
