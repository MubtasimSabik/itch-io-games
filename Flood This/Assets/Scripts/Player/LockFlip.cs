using UnityEngine;

namespace Player
{
    public class LockFlip : MonoBehaviour
    {
        private Vector3 _initialLocalScale;
        private Transform _parent;

        private void Start()
        {
            var transform1 = transform;
            _parent = transform1.parent;
            _initialLocalScale = transform1.localScale;
        }

        private void LateUpdate()
        {
            //if (_parent = null) return;
        
            float parentX = _parent.lossyScale.x;
            float signFix = parentX >= 0 ? 1f : -1f;

            transform.localScale = new Vector3(
                _initialLocalScale.x * signFix,
                _initialLocalScale.y,
                _initialLocalScale.z
            );
        }
    }
}