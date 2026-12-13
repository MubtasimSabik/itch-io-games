using System.Collections;
using Managers;
using Player;
using UnityEngine;

namespace Shooters
{
    public class GlobalLaser : MonoBehaviour
    {
        public AudioClip laserAudioClip;
        public AudioClip breakAudioClip;
        private AudioSource _laserAudio;
        private AudioSource _laserImpactAudio;
        private Coroutine _laserLoopCoroutine;

        
        [Header("Laser Settings")]
        public Transform laserSource; // Assign Laser_Source in the Inspector
        public LayerMask acceptedLayers;
        public float maxLaserLength = 30f;

        private LineRenderer _lineRenderer;
        public bool isLaserActive = true; // Ensure laser starts active

        void Start()
        {
            if (laserSource == null)
            {
                Debug.LogError("Laser_Source not assigned!");
                return;
            }
            
            _laserAudio = transform.Find("Laser_Audio").GetComponent<AudioSource>();
            _laserImpactAudio = transform.Find("Laser_ImpactAudios").GetComponent<AudioSource>();
                
            _lineRenderer = GetComponent<LineRenderer>() ?? gameObject.AddComponent<LineRenderer>();

            // Line Renderer settings
            _lineRenderer.startWidth = 0.3f;
            _lineRenderer.endWidth = 0.3f;
            _lineRenderer.positionCount = 2;
            _lineRenderer.useWorldSpace = false; // Change to local space so it follows parent
        }

        void Update()
        {
            if (!isLaserActive) return; // Skip processing if laser is off

            // Ensure the LineRenderer follows the laser source
            UpdateLaserPosition();
        }

        private void UpdateLaserPosition()
        {
            if (laserSource == null) return;
            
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
            Vector3 startPos = laserSource.localPosition; // Use local position to follow parent

            // Perform Raycast
            RaycastHit2D hit = Physics2D.Raycast(laserSource.position, direction, maxLaserLength, acceptedLayers);
            Vector3 endPos = hit.collider != null ? laserSource.InverseTransformPoint(hit.point) : startPos + (Vector3)(direction * maxLaserLength);

            // Update LineRenderer (Keeps it following the parent object)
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
                    if (DeathManager.Instance != null)
                    {
                        PlayerVariables.IsDead = true;
                        StartCoroutine(DelayedDeath(1.1f, "Player"));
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
