using UnityEngine;

namespace Player
{
    public class PlayerLedgeGrab : MonoBehaviour
    {
        private bool _greenBox, _redBox;
        public float redXOffset, redYOffset, redXSize, redYSize, greenXOffset, greenYOffset, greenXSize, greenYSize;
        private Rigidbody2D _playerBody;
        private float _startingGravity;
        public LayerMask groundMask;
        public LayerMask basicBarrier;
        void Start()
        {
            _playerBody = GetComponent<Rigidbody2D>();
            _startingGravity = _playerBody.gravityScale;
        }

        // Update is called once per frame
        void Update()
        {
            var transform1 = transform;
            var position = transform1.position;
            var scale = transform1.localScale;
            _redBox = Physics2D.OverlapBox(new Vector2(position.x + (redXOffset * scale.x), position.y + redYOffset), new Vector2(redXSize, redYSize), 0f, groundMask | basicBarrier);
            _greenBox = Physics2D.OverlapBox(new Vector2(position.x + (greenXOffset * scale.x), position.y + greenYOffset), new Vector2(greenXSize, greenYSize), 0f, groundMask | basicBarrier);

            if (_greenBox && !_redBox && !PlayerVariables.IsGrabbing)
            {
                //Debug.Log("Setting IsGrabbing to true");
                PlayerVariables.IsGrabbing = true;
            }

            if (PlayerVariables.IsGrabbing)
            {
                PlayerVariables.IsWalking = false;
                _playerBody.linearVelocity = new Vector2(0f, 0f);
                _playerBody.gravityScale = 0f;
            }
        
        }
        
    
        public void ChangePosition() ///////////fix change position function
        {
            //Debug.Log("ChangePosition called.");
            var transform1 = transform;
            var position = transform1.position;
            var scale = transform1.localScale;
            Collider2D detectedLedge = Physics2D.OverlapBox(
                new Vector2(position.x + (greenXOffset * scale.x), position.y + greenYOffset),
                new Vector2(greenXSize, greenYSize),
                0f,
                groundMask | basicBarrier);
        
            if (detectedLedge)
            {
                // Align the player to the ledge's position
                Bounds ledgeBounds = detectedLedge.bounds;
                const float climbOffsetX = 4f;
                const float climbOffsetY = 5.8f;
                float directionMultiplier = transform1.localScale.x > 0 ? 1f : -1f;
            
                // Adjust the player's position
                if ((1 << detectedLedge.gameObject.layer) == groundMask.value)
                {
                    transform1.position = new Vector2(position.x + (climbOffsetX * directionMultiplier),ledgeBounds.max.y + climbOffsetY);
                }
                else if ((1 << detectedLedge.gameObject.layer) == basicBarrier.value)
                {
                    transform1.position = new Vector2(ledgeBounds.center.x,ledgeBounds.max.y + climbOffsetY);
                }
                //Debug.Log($"Snapped to ledge at: {transform1.position}");
            }
            _playerBody.gravityScale = _startingGravity;
            PlayerVariables.IsGrabbing = false;
        }

        private void OnDrawGizmosSelected()
        {
            var transform1 = transform;
            var position = transform1.position;
            var scale = transform1.localScale;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(new Vector2(position.x + (redXOffset * scale.x), position.y + redYOffset), new Vector2(redXSize, redYSize));
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(new Vector2(position.x + (greenXOffset * scale.x), position.y + greenYOffset), new Vector2(greenXSize, greenYSize));
        }
    }
}

