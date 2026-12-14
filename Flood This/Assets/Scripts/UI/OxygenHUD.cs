using Mechanics;
using Player;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class OxygenHUD : MonoBehaviour
    {
        public int maxOxygen = 7;
        public Image o2Image;
        public Sprite[] o2Sprites;
        public GameObject o2HUD;
        public GameObject counterHUD;
    
        public GameObject player; 
        public Transform playerHead; 
        public PuddleSpawner puddleSpawner; 

        private PlayerAnimations _playerAnimations;
        private int _currentOxygen;
        private float _timer;
        private float _postRefillTimer;

        void Start()
        {
            // Try to auto-assign references if missing
            if (player == null)
            {
                var input = GetComponentInParent<UnityEngine.InputSystem.PlayerInput>();
                if (input != null) player = input.gameObject;
            }

            if (playerHead == null && player != null)
            {
                playerHead = player.transform.Find("PlayerHead");
            }

            if (puddleSpawner == null)
            {
                puddleSpawner = FindAnyObjectByType<PuddleSpawner>();
            }

            _playerAnimations = player != null ? player.GetComponent<PlayerAnimations>() : null;

            _currentOxygen = maxOxygen;
            UpdateO2Sprite();
            o2Image.enabled = false;
        }

        void Update()
        {
            if (puddleSpawner == null || playerHead == null)
            {
                o2Image.enabled = false;
                return;
            }

            Transform contactPoint = puddleSpawner.CurrentContactPoint;
            if (contactPoint == null)
            {
                o2Image.enabled = false;
                return;
            }

            bool isUnderwater = playerHead.position.y < contactPoint.position.y;

            if (isUnderwater)
            {
                o2Image.enabled = true;
                _timer += Time.deltaTime;

                if (_timer >= 1f)
                {
                    _timer = 0f;
                    if (_currentOxygen > 0)
                    {
                        _currentOxygen--;
                        UpdateO2Sprite();

                        if (_currentOxygen == 0)
                            Die();
                    }
                }

                _postRefillTimer = 0f;
            }
            else if (_currentOxygen > 0 && _currentOxygen < maxOxygen)
            {
                o2Image.enabled = true;
                _timer += Time.deltaTime;

                if (_timer >= 0.8f)
                {
                    _timer = 0f;
                    _currentOxygen++;
                    UpdateO2Sprite();
                }

                _postRefillTimer = 0f;
            }
            else if (_currentOxygen == maxOxygen)
            {
                _timer = 0f;
                _postRefillTimer += Time.deltaTime;

                if (_postRefillTimer >= 2f)
                {
                    o2Image.enabled = false;
                }
            }
        }

        void UpdateO2Sprite()
        {
            if (o2Image != null && o2Sprites.Length > 0)
            {
                int index = Mathf.Clamp(_currentOxygen, 0, o2Sprites.Length - 1);
                o2Image.sprite = o2Sprites[index];
            }
        }

        void Die()
        {
            //Debug.Log($"{player?.name} died due to oxygen loss.");

            if (o2HUD != null)
                o2HUD.SetActive(false);
        
            if (counterHUD != null)
                counterHUD.SetActive(false);

            if (_playerAnimations != null)
            {
                _playerAnimations.floatTarget = puddleSpawner.CurrentContactPoint;
                _playerAnimations.PlayDeath();
            }
            
        }

        // external init hook
        // public void Initialize(GameObject playerRef, PuddleSpawner puddleRef)
        // {
        //     player = playerRef;
        //     puddleSpawner = puddleRef;
        //     playerHead = player.transform.Find("PlayerHead");
        //     _playerAnimations = player.GetComponent<PlayerAnimations>();
        // }
    }
}
