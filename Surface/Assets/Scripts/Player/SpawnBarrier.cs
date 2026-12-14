using Managers;
using UnityEngine;
using Menu;

namespace Player
{
    public class SpawnBarrier : MonoBehaviour
    {
        public AudioClip barrierSwitchClip;
        public AudioClip barrierPlanningClip;
        public AudioClip barrierPlacingClip;
        
        public float spawnDistance = 8f; // Distance in the x-axis

        private AudioSource _barriersAudio;

        private bool _isVertical; // Default to vertical pose
        private BarrierSwitcher _barrierSwitcher; // Reference to BarrierSwitcher
        private GameObject _lastSpawnedBarrier; // Reference to the last spawned barrier

        private GameObject _barrierOutline; // Reference to the barrier outline object
        private float _outlineTimer;
        private bool _isOutlineActive; // Flag to check if the outline is active

        public GameObject[] barrierOutlinePrefabs; 
        private int _barrierCount;
        
        
        

        private void Start()
        {
            _isVertical = true;
            _barrierSwitcher = GetComponent<BarrierSwitcher>();
            _barriersAudio = transform.Find("BarriersAudioSource").GetComponent<AudioSource>();
        }

        private void Update()
        {
            if (!PauseMenu.IsPaused)
            {
                if (GameInput.Player.Rotate.WasPressedThisFrame())
                {
                    _isVertical = !_isVertical; 
                    //PlayerVariables.IsBarrierPlanning = true;
                    ShowOutline();
                    UpdateOutlineRotation(); 
                    _barriersAudio.Stop();
                    _barriersAudio.clip = barrierSwitchClip;
                    _barriersAudio.loop = false;
                    _barriersAudio.Play();
                }

                if (GameInput.Player.Place.WasPressedThisFrame())
                {
                    if (_isOutlineActive)
                    {
                        _barriersAudio.Stop();
                        _barriersAudio.clip = barrierPlacingClip;
                        _barriersAudio.loop = false;
                        _barriersAudio.Play();
                        SpawnInFront(); 
                    }
                    else
                    {
                        _barriersAudio.Stop();
                        _barriersAudio.clip = barrierPlanningClip;
                        _barriersAudio.loop = false;
                        _barriersAudio.Play();
                        ShowOutline(); 
                    }
                }

                if (GameInput.Player.Undo.WasPressedThisFrame())
                {
                    RemoveLastSpawnedBarrier();
                }
                
                if (GameInput.Player.Change.WasPressedThisFrame())
                {
                    _barriersAudio.clip = barrierSwitchClip;
                    _barriersAudio.loop = false;
                    _barriersAudio.Play();
                    ShowOutline(); 
                    RefreshOutline();
                }
            }

            if (_isOutlineActive)
            {
                UpdateOutlinePosition();
                _outlineTimer -= Time.deltaTime;
                if (_outlineTimer <= 0f)
                {
                    Destroy(_barrierOutline);
                    _isOutlineActive = false;
                }
            }
        }
        
        private void SpawnInFront()
        {
            var barrierUIManager = FindFirstObjectByType<BarrierUIManager>();
            var currentBarrierIndex = _barrierSwitcher.GetCurrentBarrierIndex();

            if (!barrierUIManager.CanUseBarrier(currentBarrierIndex))
            {
                barrierUIManager.ShakeUI(currentBarrierIndex);
                return;
            }

            PlayerVariables.IsBarrierPlacing = true;

            var facingDirection = Mathf.Sign(transform.localScale.x);
            var spawnPosition = transform.position + new Vector3(spawnDistance * facingDirection, 0, 0);

            if (!_isVertical)
            {
                spawnPosition.x += 2f * facingDirection;
                spawnPosition.y -= 3.5f;
            }

            var activeBarrierPrefab = _barrierSwitcher.GetCurrentBarrier();
            _lastSpawnedBarrier = Instantiate(activeBarrierPrefab, spawnPosition, Quaternion.identity);
            _lastSpawnedBarrier.SetActive(true);
            _barrierCount = 1;

            _lastSpawnedBarrier.transform.rotation = _isVertical ? Quaternion.Euler(0, -180, 0) : Quaternion.Euler(0, 0, -90);

            Destroy(_barrierOutline);
            _barrierOutline = null;
            _isOutlineActive = false;

            barrierUIManager.UseBarrier(currentBarrierIndex);
        }

        private void RemoveLastSpawnedBarrier()
        {
            //PlayerVariables.IsBarrierPlanning = true;
        
            if (_barrierCount != 1) return;
            Destroy(_lastSpawnedBarrier); 
            _lastSpawnedBarrier = null;
            _barrierCount = 0; 
        }
    
        private void ShowOutline()
        {
            if (_barrierOutline) return; // Prevent multiple outlines
            
            PlayerVariables.IsBarrierPlanning = true;
        
            var facingDirection = Mathf.Sign(transform.localScale.x); 
        
            var spawnPosition = transform.position + new Vector3(spawnDistance * facingDirection, 0, 0);
        
            if (!_isVertical)
            {
                spawnPosition.x += 2f * facingDirection;
                spawnPosition.y -= 3.5f;
            }
            
            int currentBarrierIndex = _barrierSwitcher.GetCurrentBarrierIndex();
            GameObject selectedOutlinePrefab = barrierOutlinePrefabs[currentBarrierIndex];

            if (selectedOutlinePrefab == null)
            {
                //Debug.LogWarning($"No outline found for barrier index {currentBarrierIndex}!");
                return;
            }

            // Instantiate the correct outline
            _barrierOutline = Instantiate(selectedOutlinePrefab, spawnPosition, Quaternion.identity);
        
            UpdateOutlineRotation();
            _isOutlineActive = true;
            _outlineTimer = 5f;
        }

        private void UpdateOutlinePosition()
        {
            if (!_barrierOutline) return;

            var facingDirection = Mathf.Sign(transform.localScale.x); 

            var newPosition = transform.position + new Vector3(spawnDistance * facingDirection, 0, 0);
            newPosition = _isVertical
                ? new Vector3(newPosition.x, transform.position.y, newPosition.z)
                : new Vector3(newPosition.x + 2f * facingDirection, transform.position.y - 3.5f, newPosition.z);
        
            _barrierOutline.transform.position = newPosition;
        }
        
        private void RefreshOutline()
        {
            if (!_barrierOutline) return;
            
            int currentBarrierIndex = _barrierSwitcher.GetCurrentBarrierIndex();
            GameObject selectedOutlinePrefab = barrierOutlinePrefabs[currentBarrierIndex];

            if (selectedOutlinePrefab == null)
            {
                //Debug.LogWarning($"No outline found for barrier index {currentBarrierIndex}!");
                return;
            }
            
            Vector3 currentOutlinePosition = _barrierOutline.transform.position;
            Quaternion currentOutlineRotation = _barrierOutline.transform.rotation;

            Destroy(_barrierOutline); // Remove the old outline
            _barrierOutline = Instantiate(selectedOutlinePrefab, currentOutlinePosition, currentOutlineRotation);
        }


        private void UpdateOutlineRotation()
        {
            if (!_barrierOutline) return;
            
            _barrierOutline.transform.rotation = _isVertical
                ? Quaternion.Euler(0, 0, 0)
                : Quaternion.Euler(0, 0, -90);
        }
    }
}
