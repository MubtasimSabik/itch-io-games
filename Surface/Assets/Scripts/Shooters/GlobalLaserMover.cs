using UnityEngine;

namespace Shooters
{
    public class GlobalLaserMover : MonoBehaviour
    {
        [Header("Movement Settings")]
        public float moveSpeed = 5f; 
        public Transform startBound; 
        public Transform endBound;
    
        void Start()
        {
            if (startBound != null)
            {
                var transform1 = transform;
                var position = transform1.position;
                position = new Vector3(position.x, startBound.position.y, position.z);
                transform1.position = position;
            }
            else
            {
                //Debug.LogError("Start Bound not assigned!");
            }
        }

        void Update()
        {
            if (endBound == null)
            {
                return;
            }

            if (transform.position.y < endBound.position.y)
            {
                transform.position += Vector3.up * (moveSpeed * Time.deltaTime);
            }
        }
    }
}