using UnityEngine;

namespace Shooters
{
    public class ShooterTypeOneBehavior : MonoBehaviour
    {
        public AudioClip shooterAudioClip; 
        private AudioSource _shooterAudio;
        
        [Header("Projectile Settings")]
        public GameObject projectilePrefab;
        public Transform spawnPoint;
        public float shootInterval = 2f; // Interval between shooting sequences
        public float delayBetweenProjectiles = 0.5f; // Delay between two projectiles
    
        private float _shootTimer;
        private bool _secondProjectileReady;

        private void Start()
        {
            _shooterAudio = transform.Find("Shooter_Audio").GetComponent<AudioSource>();
        }

        void Update()
        {
            _shootTimer += Time.deltaTime;

            if (_shootTimer >= shootInterval && !_secondProjectileReady)
            {
                _shootTimer = 0;
                _secondProjectileReady = true;

                // First projectile
                _shooterAudio.PlayOneShot(shooterAudioClip);
                GameObject firstProjectile = Instantiate(projectilePrefab, spawnPoint.position, Quaternion.identity);
                //Destroy(firstProjectile, projectileLifetime);

            }
            else if (_secondProjectileReady && _shootTimer >= delayBetweenProjectiles)
            {
                _secondProjectileReady = false;

                // Second projectile
                _shooterAudio.PlayOneShot(shooterAudioClip);
                GameObject secondProjectile = Instantiate(projectilePrefab, spawnPoint.position, Quaternion.identity);
                //Destroy(secondProjectile, projectileLifetime);
            }
        }
    }
}
