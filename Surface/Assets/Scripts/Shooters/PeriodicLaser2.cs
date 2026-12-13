using System.Collections;
using Managers;
using Player;
using Enemy;
using UnityEngine;

namespace Shooters
{
    public class PeriodicLaser2 : MonoBehaviour
    {
        
        public AudioClip laserAudioClip;
        public AudioClip breakAudioClip;
        private AudioSource _laserAudio;
        private AudioSource _laserImpactAudio;
        
        private Coroutine _laserLoopCoroutine;

        
        
        public Transform laserSource; // Assign Laser_Source in the Inspector
        public LayerMask acceptedLayers;
        public float maxLaserLength = 30f;
        public float laserDuration = 2f; // Laser ON duration
        public float laserCooldown = 1f; // Laser OFF duration

        private LineRenderer _lineRenderer;
        public bool isLaserActive; 
        
        void Start()
        {
            if (laserSource == null)
            {
                //Debug.LogError("Laser_Source not assigned!");
                return;
            }
            
            _laserAudio = transform.Find("Laser_Audio").GetComponent<AudioSource>();
            _laserImpactAudio = transform.Find("Laser_ImpactAudios").GetComponent<AudioSource>();

            _lineRenderer = GetComponent<LineRenderer>() ?? gameObject.AddComponent<LineRenderer>();

            // Line Renderer settings
            _lineRenderer.startWidth = 0.3f;
            _lineRenderer.endWidth = 0.3f;
            _lineRenderer.positionCount = 2;
            _lineRenderer.useWorldSpace = true;

            // Start laser cycle with staggered start based on `isLaserActive`
            float initialDelay;

            if (isLaserActive)
            {
                // If the laser is set to start ON, there is no initial delay
                initialDelay = 0f;
            }
            else
            {
                // If the laser is set to start OFF, wait for the cooldown before starting
                initialDelay = laserCooldown;
                isLaserActive = true;
            }

            // Start the laser cycle with the calculated delay
            StartCoroutine(LaserCycle(initialDelay));

        }

        private IEnumerator LaserCycle(float initialDelay)
        {
            // Apply initial delay for tandem effect
            yield return new WaitForSeconds(initialDelay);

            while (true)
            {
                isLaserActive = !isLaserActive; // Toggle laser state

                _lineRenderer.enabled = isLaserActive;
                laserSource.gameObject.SetActive(isLaserActive);

                // Wait based on whether the laser is on or off
                yield return new WaitForSeconds(isLaserActive ? laserDuration : laserCooldown);
            }
            // ReSharper disable once IteratorNeverReturns
        }
    

    void Update()
        {
            if (!isLaserActive) return; // Don't process if the laser is off

            if (_lineRenderer.enabled)
            {
                if (_laserLoopCoroutine == null)
                {
                    _laserLoopCoroutine = StartCoroutine(LoopLaserSound());
                }
            }
            else
            {
                if (_laserLoopCoroutine != null)
                {
                    StopCoroutine(_laserLoopCoroutine);
                    _laserLoopCoroutine = null;
                }
            }
            
            // Get laser direction
            Vector2 direction = laserSource.right;

            // Start from Laser_Source
            Vector3 startPos = laserSource.position;

            // Perform Raycast
            RaycastHit2D hit = Physics2D.Raycast(startPos, direction, maxLaserLength, acceptedLayers);
            Vector3 endPos = hit.collider != null ? hit.point : startPos + (Vector3)direction * maxLaserLength;

            // Update LineRenderer
            _lineRenderer.SetPosition(0, startPos);
            _lineRenderer.SetPosition(1, endPos);

            // Handle laser hitting objects
            if (hit.collider != null)
            {
                if (hit.collider.CompareTag("Barrier_Basic") || hit.collider.CompareTag("Barrier_Bouncy") || hit.collider.CompareTag("Barrier_Reflect"))
                {
                    Destroy(hit.collider.gameObject, 1.5f);
                    _laserImpactAudio.PlayOneShot(breakAudioClip);
                }
                else if (hit.collider.CompareTag("Player"))
                {
                    //Debug.Log("Player got hit by laser, Game Over!");
                    if (DeathManager.Instance != null)
                    {
                        PlayerVariables.IsDead = true;
                        StartCoroutine(DelayedDeath(1.1f, "Player")); 
                    }
                }
                else if (hit.collider.CompareTag("Enemy"))
                {
                    EnemyDeath enemyDeath = hit.collider.gameObject.GetComponent<EnemyDeath>();
                    if (enemyDeath != null)
                    {
                        enemyDeath.isDead = true; // Set enemy dead flag
                        StartCoroutine(DelayedDeath(1.1f, "Enemy")); 
                    }
                }
            }
        }
    
        private IEnumerator LoopLaserSound()
        {
            while (true)
            {
                _laserAudio.PlayOneShot(laserAudioClip);
                yield return new WaitForSeconds(laserAudioClip.length); // or hardcode like 1.5f
            }
            // ReSharper disable once IteratorNeverReturns
        }
        
        private IEnumerator DelayedDeath(float delay, string tagString)
        {
            yield return new WaitForSeconds(delay);
            DeathManager.Instance.TriggerDeath(tagString);
        }
        
    }
}

