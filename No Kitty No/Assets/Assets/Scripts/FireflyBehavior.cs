using UnityEngine;

namespace Assets.Scripts
{
    public class FireflyBehavior : MonoBehaviour
    {
        public Transform candleTarget;
        public Collider2D sceneBounds;
        
        public float scaredSpeed = 100f;
        public float approachSpeed = 150f;
        public float landingDistance = 0.1f;   
        public float requiredStillTime = 3f;    

        public SpriteRenderer spriteRenderer;

        private Vector2 _wanderDirection;
        private KittyMovement _kitty;
        private bool _landed;
        private float _stillTimer;

        void Start()
        {
            _kitty = GameObject.FindWithTag("kitty").GetComponent<KittyMovement>();

            // Start flying away from the candle
            Vector3 away = (transform.position - candleTarget.position).normalized;
            _wanderDirection = new Vector2(away.x, away.y).normalized;
        }

        void Update()
        {
            if (_landed || _kitty == null) return;

            if (_kitty.isMoving)
            {
                _stillTimer = 0f;
                Wander();
            }
            else
            {
                _stillTimer += Time.deltaTime;

                if (_stillTimer >= requiredStillTime)
                    MoveToCandle();
                else
                    Wander();
            }
        }

        void Wander()
        {
            Vector3 position = transform.position;
            position += (Vector3)_wanderDirection * (scaredSpeed * Time.deltaTime);

            if (sceneBounds != null)
            {
                Bounds bounds = sceneBounds.bounds;

                if (position.x < bounds.min.x || position.x > bounds.max.x)
                    _wanderDirection.x *= -1;

                if (position.y < bounds.min.y || position.y > bounds.max.y)
                    _wanderDirection.y *= -1;

                position.x = Mathf.Clamp(position.x, bounds.min.x, bounds.max.x);
                position.y = Mathf.Clamp(position.y, bounds.min.y, bounds.max.y);
            }

            transform.position = position;

            if (spriteRenderer != null)
                spriteRenderer.flipX = _wanderDirection.x < 0;
        }

        void MoveToCandle()
        {
            Vector3 position = transform.position;
            Vector3 targetPosition = candleTarget.position;
            Vector3 direction = (targetPosition - position).normalized;
            float distance = Vector3.Distance(position, targetPosition);

            position += direction * (approachSpeed * Time.deltaTime);
            transform.position = ClampToBounds(position);

            if (spriteRenderer != null)
                spriteRenderer.flipX = direction.x < 0;

            if (distance < landingDistance)
            {
                _landed = true;
                FireflyManager.Instance.NotifyLanded();
                //Debug.Log(name + " landed on candle");
            }
        }

        Vector3 ClampToBounds(Vector3 pos)
        {
            if (sceneBounds == null) return pos;

            Bounds bounds = sceneBounds.bounds;
            float x = Mathf.Clamp(pos.x, bounds.min.x, bounds.max.x);
            float y = Mathf.Clamp(pos.y, bounds.min.y, bounds.max.y);
            return new Vector3(x, y, pos.z);
        }
    }
}
