using UnityEngine;

namespace Controllers
{
    public class CloudMover : MonoBehaviour
    {
        public float moveSpeed = 0.8f;
        public float despawnX = 3f;

        void Update()
        {
            transform.Translate(Vector2.right * (moveSpeed * Time.deltaTime));

            if (transform.position.x > despawnX)
                Destroy(gameObject);
        }
    }
}
