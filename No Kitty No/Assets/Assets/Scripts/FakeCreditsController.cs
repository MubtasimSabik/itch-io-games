using System.Collections;
using UnityEngine;

namespace Assets.Scripts
{
    public class FakeCreditsController : MonoBehaviour
    {
        public GameObject messageText;
        public GameObject paw;
        public GameObject creditsCanvas;
        public Transform floatingCreditsParent;
        
        public GameObject[] creditPrefabs;
        public float spawnInterval = 1f;
        public float spawnY = -300f;
        
        public int swatsToClear = 3;

        private int _currentCreditIndex;
        private int _swatCount;
        private bool _spawning;

        void Start()
        {
            StartCoroutine(BeginSequence());
        }

        IEnumerator BeginSequence()
        {
            _spawning = true;
            StartCoroutine(SpawnCreditsLoop());
            
            yield return new WaitForSeconds(5f);
            if (messageText != null) messageText.SetActive(true);
            
            yield return new WaitForSeconds(3f);
            if (messageText != null) messageText.SetActive(false);
            yield return new WaitForSeconds(2f);
            if (paw != null) paw.SetActive(true);
        }

        IEnumerator SpawnCreditsLoop()
        {
            while (_spawning)
            {
                SpawnNextCredit();
                yield return new WaitForSeconds(spawnInterval);
            }
        }

        void SpawnNextCredit()
        {
            if (creditPrefabs.Length == 0) return;

            GameObject prefab = creditPrefabs[_currentCreditIndex];
            _currentCreditIndex = (_currentCreditIndex + 1) % creditPrefabs.Length;

            GameObject spawned = Instantiate(prefab, floatingCreditsParent);

            if (spawned.TryGetComponent<RectTransform>(out _))
            {
                spawned.transform.localPosition = new Vector3(0f, spawnY, 0f);
            }
        }

        public void OnFakeCreditSwatted()
        {
            _swatCount++;
            if (_swatCount >= swatsToClear)
            {
                EndFakeCredits();
            }
        }

        void EndFakeCredits()
        {
            _spawning = false;

            if (paw != null) paw.SetActive(false);
            if (floatingCreditsParent != null) floatingCreditsParent.gameObject.SetActive(false);
            if (creditsCanvas != null) creditsCanvas.SetActive(true);
        }
    }
}
