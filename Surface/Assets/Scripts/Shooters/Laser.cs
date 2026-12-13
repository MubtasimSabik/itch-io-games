using System.Collections;
using Managers;
using Enemy;
using Player;
using Switches;
using UnityEngine;

namespace Shooters
{
    public class Laser : MonoBehaviour
    {
        
        public AudioClip laserAudioClip;
        public AudioClip reflectAudioClip;
        public AudioClip breakAudioClip;
        
        private AudioSource _laserAudio;
        private AudioSource _laserImpactAudio;

        private bool _isLaserSoundPlaying;
        private Coroutine _laserLoopCoroutine;

        
        public Transform laserSource;  // Assign Laser_Source in the Inspector
        public LayerMask acceptedLayers;
        //public GameObject showSpinner;
        public float maxLaserLength = 30f;

        private LineRenderer _lineRenderer;
        private LineRenderer _reflectedLineRenderer;

        void Start()
        {
            _laserAudio = transform.Find("Laser_Audio").GetComponent<AudioSource>();
            _laserImpactAudio = transform.Find("Laser_ImpactAudios").GetComponent<AudioSource>();
            
            _laserAudio.loop = false;
            
            _lineRenderer = GetComponent<LineRenderer>();
            if (_lineRenderer == null)
            {
                _lineRenderer = gameObject.AddComponent<LineRenderer>();
            }
        
            // Line Renderer settings
            _lineRenderer.startWidth = 0.3f;
            _lineRenderer.endWidth = 0.3f;
            _lineRenderer.positionCount = 2;
            _lineRenderer.useWorldSpace = true;
        }

        void Update()
        {
            // if (laserSource == null)
            // {
            //     //Debug.LogError("Laser_Source not assigned!");
            //     return;
            // }
            
            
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
          
            if (!_lineRenderer.enabled)
            {
                DisableReflectedLaser();
                return;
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
            

            // Always Try Reflecting
            if (hit.collider != null)
            {
                if (hit.collider.CompareTag("Barrier_Reflect"))
                {
                    _laserImpactAudio.PlayOneShot(reflectAudioClip);
                    ReflectLaser(hit.point, Vector2.Reflect(direction, hit.normal), hit);
                }
            
                else if (hit.collider.CompareTag("Player"))
                {
                    PlayerVariables.IsDead = true;
                    StartCoroutine(DelayedDeath(1.1f, "Player")); 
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
            
                else if (hit.collider.CompareTag("Barrier_Basic") || hit.collider.CompareTag("Barrier_Bouncy"))
                {
                    _laserImpactAudio.PlayOneShot(breakAudioClip);
                    Destroy(hit.collider.gameObject, 1.5f);
                }
            
                else 
                {
                    DisableReflectedLaser(); 
                }
            }
            else
            {
                DisableReflectedLaser(); 
            }
        }
        
        
        void ReflectLaser(Vector2 start, Vector2 direction, RaycastHit2D hit)
        {
            
            if (!_lineRenderer.enabled)
            {
                DisableReflectedLaser();
                return;
            }

            if (hit.collider == null)
            {
                //Debug.LogError("ReflectLaser was called, but hit.collider is NULL!");
                return;
            }

            //Debug.Log($"ReflectLaser called: start={start}, direction={direction}, hit.collider={hit.collider.name}");

            if (_reflectedLineRenderer == null)
            {
                GameObject reflectedLaser = new GameObject("ReflectedLaser");
                _reflectedLineRenderer = reflectedLaser.AddComponent<LineRenderer>();

                _reflectedLineRenderer.material = Resources.Load<Material>("Laser_Material");
                _reflectedLineRenderer.startWidth = 0.3f;
                _reflectedLineRenderer.endWidth = 0.3f;
                _reflectedLineRenderer.useWorldSpace = true;
            }

            _reflectedLineRenderer.enabled = true;
            _reflectedLineRenderer.positionCount = 2;

            // Perform reflected raycast
            RaycastHit2D reflectHit = Physics2D.Raycast(start + direction * 0.01f, direction, maxLaserLength, acceptedLayers);
            Vector3 reflectEnd = reflectHit.collider != null ? reflectHit.point : (Vector3)start + (Vector3)direction * maxLaserLength;

            _reflectedLineRenderer.SetPosition(0, start);
            _reflectedLineRenderer.SetPosition(1, reflectEnd);

            if (reflectHit.collider != null)
            {
                //Debug.Log($"Reflected raycast hit: {reflectHit.collider.name}");

                if (reflectHit.collider.CompareTag("LaserReceiver"))
                {
                    LaserReceiver laserReceiver = reflectHit.collider.GetComponent<LaserReceiver>();
                    if (laserReceiver != null)
                    {
                        laserReceiver.Activate();
                    }

                    Destroy(gameObject, 2f);
                    Destroy(_reflectedLineRenderer.gameObject, 2f);

                    if (hit.collider != null && hit.collider.CompareTag("Barrier_Reflect"))
                    {
                        Destroy(hit.collider.gameObject, 2.5f);
                    }
                }
                else if (reflectHit.collider.CompareTag("Player"))
                {
                    StartCoroutine(DelayedDeath(1.1f, "Player"));
                }
                else if (reflectHit.collider.CompareTag("Barrier_Basic") || reflectHit.collider.CompareTag("Barrier_Bouncy"))
                {
                    Destroy(hit.collider.gameObject, 1.5f);
                    _laserImpactAudio.PlayOneShot(breakAudioClip);
                }
                
                EnemyDeath enemyDeath = hit.collider.gameObject.GetComponent<EnemyDeath>();
                if (enemyDeath != null)
                {
                    enemyDeath.isDead = true; // Set enemy dead flag
                    StartCoroutine(DelayedDeath(1.1f, "Enemy")); 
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

        void DisableReflectedLaser()
        {
            if (_reflectedLineRenderer != null)
            {
                _reflectedLineRenderer.positionCount = 0;  // Clears the laser instead of disabling
                _reflectedLineRenderer.enabled = false;
            }
        }
        
        // void DestroyReflectedLaser()
        // {
        //     if (reflectedLineRenderer != null)
        //     {
        //         Destroy(reflectedLineRenderer.gameObject);
        //         reflectedLineRenderer = null; // Clears reference to prevent errors
        //     }
        // }
        
        // private void ShowSpinner(bool show)
        // {
        //     if (showSpinner != null) showSpinner.SetActive(show);
        // }
        //
    }
}
