using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    public class KittyScratch : MonoBehaviour
    {
        public static readonly List<GameObject> SpawnedScratches = new List<GameObject>();

        [Header("Scratch Settings")]
        public Animator animator;
        public float scratchDuration = 1.5f;
        public GameObject scratchSpawnPrefab;

        [Header("Movement Control")]
        public KittyMovement kittyMovement;

        [Header("Spawn Offset")]
        public Vector2 frontOffset = new Vector2(0.5f, 0f); 

        private bool _isScratching;
        private SpriteRenderer _spriteRenderer;
        private static readonly int IsScratching = Animator.StringToHash("isScratching");

        void Start()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                TryScratch();
            }
        }

        void TryScratch()
        {
            if (_isScratching) return;
            StartCoroutine(ScratchSequence());
        }

        private IEnumerator ScratchSequence()
        {
            _isScratching = true;

            if (kittyMovement != null)
            {
                kittyMovement.canMove = false;
                kittyMovement.StopMovementImmediately();
            }

            if (animator != null)
                animator.SetTrigger(IsScratching);

            yield return new WaitForSeconds(scratchDuration);
        
            Vector3 offset = new Vector3(frontOffset.x, frontOffset.y, 0f);
            if (_spriteRenderer != null && _spriteRenderer.flipX)
                offset.x *= -1;

            Vector3 spawnPos = transform.position + offset;
        
        
            if (scratchSpawnPrefab != null)
            {
                GameObject scratch = Instantiate(scratchSpawnPrefab, spawnPos, Quaternion.identity);
                SpawnedScratches.Add(scratch);
                
                if (ScratchSequenceManager.Instance != null)
                {
                    ScratchSequenceManager.Instance.RegisterScratch();
                }
                
            }
            
            if (kittyMovement != null)
                kittyMovement.canMove = true;

            _isScratching = false;
        }
    
   

    }
}