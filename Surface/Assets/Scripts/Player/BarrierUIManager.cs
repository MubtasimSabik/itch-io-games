using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Player
{
    public class BarrierUIManager : MonoBehaviour
    {
        public GameObject barrierIconPrefab; 
        public Transform basicPanel, bouncePanel, reflectPanel;

        //public Sprite selectedSprite, usedSprite; // Sprites for selected and used states

        public Sprite[] basicSprites = new Sprite[3];  // [Available, Selected, Used]
        public Sprite[] bounceSprites = new Sprite[3]; // [Available, Selected, Used]
        public Sprite[] reflectSprites = new Sprite[3]; // [Available, Selected, Used]
        
        private readonly Dictionary<int, List<Image>> _barrierUILists = new Dictionary<int, List<Image>>();
        private readonly Dictionary<int, int> _barrierCounts = new Dictionary<int, int>();

        private BarrierSwitcher _barrierSwitcher;

        void Start()
        {
            //Debug.Log("BarrierUIManager is running!");

            _barrierSwitcher = FindFirstObjectByType<BarrierSwitcher>();
            
            // if (_barrierSwitcher == null)
            // {
            //     Debug.LogError("BarrierSwitcher not found!");
            //     return;
            // }

            // Dictionary keys are initialized
            _barrierCounts[0] = 0;
            _barrierCounts[1] = 0;
            _barrierCounts[2] = 0;

            _barrierUILists[0] = new List<Image>();
            _barrierUILists[1] = new List<Image>();
            _barrierUILists[2] = new List<Image>();
        }

        public void SetBarrierLimits(int basic, int bounce, int reflect)
        {
            //Debug.Log($"Setting Barrier Limits: Basic={basic}, Bounce={bounce}, Reflect={reflect}");
        
            _barrierCounts[0] = basic;
            _barrierCounts[1] = bounce;
            _barrierCounts[2] = reflect;
            
            GenerateUI(0, basic, basicPanel);
            GenerateUI(1, bounce, bouncePanel);
            GenerateUI(2, reflect, reflectPanel);
        
            UpdateBarrierUI();
        }
        


        private void GenerateUI(int barrierType, int count, Transform parentPanel)
        {
            //Debug.Log($"Generating UI for Barrier Type {barrierType}, Count: {count}");
            
            foreach (var img in _barrierUILists[barrierType])
            {
                Destroy(img.gameObject);
            }
            _barrierUILists[barrierType].Clear();

            for (var i = 0; i < count; i++)
            {
                GameObject newIcon = Instantiate(barrierIconPrefab, parentPanel);
                Image imgComponent = newIcon.GetComponent<Image>();

                // if (imgComponent == null)
                // {
                //     Debug.LogError($"BarrierIcon Prefab is missing an Image component!");
                //     return;
                // }

                _barrierUILists[barrierType].Add(imgComponent);
                //Debug.Log($"Spawned Barrier Icon {i + 1} for Barrier Type {barrierType} in {parentPanel.name}");
            }
        }
        
        public void UpdateBarrierUI()
        {
            int selectedBarrier = _barrierSwitcher.GetCurrentBarrierIndex();
        
            for (int barrierType = 0; barrierType < 3; barrierType++)
            {
                for (int i = 0; i < _barrierUILists[barrierType].Count; i++)
                {
                    Sprite[] spriteSet = GetSpriteSet(barrierType); // Get correct sprite array
        
                    if (barrierType == selectedBarrier)
                    {
                        _barrierUILists[barrierType][i].sprite = (i < _barrierCounts[barrierType]) ? spriteSet[1] : spriteSet[2];
                    }
                    else
                    {
                        _barrierUILists[barrierType][i].sprite = (i < _barrierCounts[barrierType]) ? spriteSet[0] : spriteSet[2];
                    }
                }
            }
        }
        
        

        
        private Sprite[] GetSpriteSet(int barrierType)
        {
            if (barrierType == 0) return basicSprites;
            if (barrierType == 1) return bounceSprites;
            return reflectSprites;
        }

        public void UseBarrier(int barrierIndex)
        {
            if (_barrierCounts.ContainsKey(barrierIndex) && _barrierCounts[barrierIndex] > 0)
            {
                _barrierCounts[barrierIndex]--; // Reduce count
                UpdateBarrierUI(); // Refresh UI
            }
        }
        
        public bool CanUseBarrier(int barrierIndex)
        {
            return _barrierCounts.ContainsKey(barrierIndex) && _barrierCounts[barrierIndex] > 0;
        }
        
        public void ShakeUI(int barrierIndex)
        {
            Transform targetPanel = GetBarrierPanel(barrierIndex);

            if (targetPanel != null)
            {
                StartCoroutine(ShakeEffect(targetPanel));
            }
        }
        
        private Transform GetBarrierPanel(int barrierIndex)
        {
            if (barrierIndex == 0) return basicPanel;
            if (barrierIndex == 1) return bouncePanel;
            if (barrierIndex == 2) return reflectPanel;
            return null;
        }

        private IEnumerator ShakeEffect(Transform panel)
        {
            Vector3 originalPosition = panel.localPosition;
            float duration = 0.2f; // Shake time
            float magnitude = 10f; // Shake intensity

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float x = Random.Range(-magnitude, magnitude);
                float y = Random.Range(-magnitude, magnitude);
                panel.localPosition = originalPosition + new Vector3(x, y, 0);

                elapsed += Time.deltaTime;
                yield return null;
            }

            panel.localPosition = originalPosition; // Reset position
        }
    }
}
