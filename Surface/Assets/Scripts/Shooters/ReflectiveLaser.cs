using System.Collections;
using Managers;
using Switches;
using Player;
using Enemy;
using UnityEngine;

namespace Shooters
{
    public class ReflectiveLaser : MonoBehaviour
    {
        public AudioClip laserAudioClip;
        public AudioClip reflectAudioClip;
        public AudioClip breakAudioClip;
        
        private AudioSource _laserAudio;
        private AudioSource _laserImpactAudio;
        
        private bool _isLaserSoundPlaying;
        private Coroutine _laserLoopCoroutine;
        
        public Transform laserSource; // Assign Laser_Source in the Inspector
        public LayerMask acceptedLayers;
        public float maxLaserLength = 30f;

        private LineRenderer _lineRenderer;
        private LineRenderer _reflectedLineRenderer;
        private LineRenderer _secondaryReflectedLineRenderer;

        void Start()
        {
            _lineRenderer = GetComponent<LineRenderer>() ?? gameObject.AddComponent<LineRenderer>();
            
            _laserAudio = transform.Find("Laser_Audio").GetComponent<AudioSource>();
            _laserImpactAudio = transform.Find("Laser_ImpactAudios").GetComponent<AudioSource>();

            _laserAudio.loop = false;
            
            // Line Renderer settings
            _lineRenderer.startWidth = 0.3f;
            _lineRenderer.endWidth = 0.3f;
            _lineRenderer.positionCount = 2;
            _lineRenderer.useWorldSpace = true;
        }

        void Update()
        {
            CastLaser();
        }

        private void CastLaser()
        {
            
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

            
            Vector3 startPos = laserSource.position;
            Vector3 direction = laserSource.right; // Initial direction of the laser

            RaycastHit2D hit = Physics2D.Raycast(startPos, direction, maxLaserLength, acceptedLayers);
            Vector3 endPos = hit.collider != null ? hit.point : startPos + direction * maxLaserLength;

            _lineRenderer.SetPosition(0, startPos);
            _lineRenderer.SetPosition(1, endPos);

            if (hit.collider != null)
            {
                if (hit.collider.CompareTag("Barrier_Reflect"))
                {
                    _laserImpactAudio.PlayOneShot(reflectAudioClip);
                    ReflectLaser(hit.point, Vector2.Reflect(direction, hit.normal));
                }
                else if (hit.collider.CompareTag("LaserReceiver"))
                {
                    hit.collider.GetComponent<LaserReceiver>()?.Activate();
                    //DisableReflectedLaser();
                }
                else if (hit.collider.CompareTag("Barrier_Basic") || hit.collider.CompareTag("Barrier_Bouncy"))
                {
                    _laserImpactAudio.PlayOneShot(breakAudioClip);
                    Destroy(hit.collider.gameObject, 1.5f);
                }
            }
        }

        private void ReflectLaser(Vector3 start, Vector2 direction)
        {
            if (_reflectedLineRenderer == null)
            {
                GameObject reflectedLaserObj = new GameObject("ReflectedLaser");
                _reflectedLineRenderer = reflectedLaserObj.AddComponent<LineRenderer>();

                _reflectedLineRenderer.material = Resources.Load<Material>("Laser_Material");

                _reflectedLineRenderer.startWidth = 0.3f;
                _reflectedLineRenderer.endWidth = 0.3f;
                _reflectedLineRenderer.useWorldSpace = true;
            }

            // Perform the first reflected raycast
            Vector2 rayStart = (Vector2)start + direction * 0.01f; // Ensure both are Vector2
            RaycastHit2D reflectHit = Physics2D.Raycast(rayStart, direction, maxLaserLength, acceptedLayers);

            Vector3 reflectEnd = reflectHit.collider != null
                ? reflectHit.point
                : start + (Vector3)direction * maxLaserLength;


            _reflectedLineRenderer.SetPosition(0, start);
            _reflectedLineRenderer.SetPosition(1, reflectEnd);

            if (reflectHit.collider != null)
            {
                if (reflectHit.collider.CompareTag("LaserReceiver"))
                {
                    reflectHit.collider.GetComponent<LaserReceiver>()?.Activate();
                }
                else if (reflectHit.collider.CompareTag("Barrier_Reflect"))
                {
                    _laserImpactAudio.PlayOneShot(reflectAudioClip);
                    SecondaryReflectLaser(reflectHit.point, Vector2.Reflect(direction, reflectHit.normal));
                }
                else if (reflectHit.collider.CompareTag("Barrier_Basic") ||
                         reflectHit.collider.CompareTag("Barrier_Bouncy"))
                {
                    _laserImpactAudio.PlayOneShot(breakAudioClip);
                    Destroy(reflectHit.collider.gameObject, 1f);
                }
                else if (reflectHit.collider.CompareTag("Player"))
                {
                    PlayerVariables.IsDead = true;
                    StartCoroutine(DelayedDeath(1.1f, "Player")); 
                }
                else if (reflectHit.collider.CompareTag("Enemy"))
                {
                    EnemyDeath enemyDeath = reflectHit.collider.gameObject.GetComponent<EnemyDeath>();
                    if (enemyDeath != null)
                    {
                        enemyDeath.isDead = true; // Set enemy dead flag
                        StartCoroutine(DelayedDeath(1.1f, "Enemy")); 
                    }
                }

                
            }
        }

        private void SecondaryReflectLaser(Vector3 start, Vector2 direction)
        {
            if (_secondaryReflectedLineRenderer == null)
            {
                GameObject secondaryReflectedLaserObj = new GameObject("SecondaryReflectedLaser");
                _secondaryReflectedLineRenderer = secondaryReflectedLaserObj.AddComponent<LineRenderer>();

                _secondaryReflectedLineRenderer.material = Resources.Load<Material>("Laser_Material");
                _secondaryReflectedLineRenderer.startWidth = 0.3f;
                _secondaryReflectedLineRenderer.endWidth = 0.3f;
                _secondaryReflectedLineRenderer.useWorldSpace = true;
            }

            // Perform the second reflected raycast
            // Ensure both `start` and `direction` are Vector2 before using Raycast
            Vector2 secondRayStart = (Vector2)start + direction * 0.01f;
            RaycastHit2D secondReflectHit =
                Physics2D.Raycast(secondRayStart, direction, maxLaserLength, acceptedLayers);

            // Ensure proper conversion back to Vector3 for LineRenderer
            Vector3 secondReflectEnd = secondReflectHit.collider != null
                ? secondReflectHit.point
                : start + (Vector3)direction * maxLaserLength;


            _secondaryReflectedLineRenderer.SetPosition(0, start);
            _secondaryReflectedLineRenderer.SetPosition(1, secondReflectEnd);

            if (secondReflectHit.collider != null && secondReflectHit.collider.CompareTag("LaserReceiver"))
            {
                // Activate the LaserReceiver
                LaserReceiver laserReceiver = secondReflectHit.collider.GetComponent<LaserReceiver>();
                if (laserReceiver != null)
                {
                    laserReceiver.Activate();
                }

                // Destroy everything related to the laser after a short delay
                Destroy(gameObject, 2f); // Destroy original laser
                if (_reflectedLineRenderer != null)
                {
                    Destroy(_reflectedLineRenderer.gameObject, 2f); // Destroy first reflected laser
                }

                if (_secondaryReflectedLineRenderer != null)
                {
                    Destroy(_secondaryReflectedLineRenderer.gameObject, 2f); // Destroy second reflected laser
                }

                // Destroy the reflect barrier if it was hit
                Collider2D reflectBarrier = Physics2D.OverlapPoint(start, acceptedLayers);
                if (reflectBarrier != null && reflectBarrier.CompareTag("Barrier_Reflect"))
                {
                    _laserImpactAudio.PlayOneShot(reflectAudioClip);
                    Destroy(reflectBarrier.gameObject, 2.5f);
                }
            }
            else if (secondReflectHit.collider.CompareTag("Barrier_Basic") ||
                     secondReflectHit.collider.CompareTag("Barrier_Bouncy"))
            {
                _laserImpactAudio.PlayOneShot(breakAudioClip);
                Destroy(secondReflectHit.collider.gameObject, 1f);
            }
            else if (secondReflectHit.collider.CompareTag("Player"))
            {
                StartCoroutine(DelayedDeath(0.5f, "Player")); 
            }
            else if (secondReflectHit.collider.CompareTag("Enemy"))
            {
                EnemyDeath enemyDeath = secondReflectHit.collider.gameObject.GetComponent<EnemyDeath>();
                if (enemyDeath != null)
                {
                    enemyDeath.isDead = true; // Set enemy dead flag
                    StartCoroutine(DelayedDeath(1.1f, "Enemy")); 
                }
            }
        }
        private IEnumerator DelayedDeath(float delay, string tagString)
        {
            yield return new WaitForSeconds(delay);
            DeathManager.Instance.TriggerDeath(tagString);
        }
        
        private IEnumerator LoopLaserSound()
        {
            while (true)
            {
                _laserAudio.PlayOneShot(laserAudioClip);
                yield return new WaitForSeconds(laserAudioClip.length); // or hardcode 1.5f
            }
            // ReSharper disable once IteratorNeverReturns
        }
    }
}
