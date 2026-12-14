using System.Collections;
using UnityEngine;

namespace Assets.Scripts
{
    public class ScratchSequenceManager : MonoBehaviour
    {
        public GameObject kittyObject;
    
        public int scratchThreshold = 7;

        public GameObject explosionBackground;
        public GameObject skyBackground; 

        public GameObject risingKitty;
        public Transform riseStartPoint;
        public Transform riseEndPoint;

        public GameObject spaceship;
        public GameObject risingKittySecond;
        public Transform riseStartPoint2;
        public Transform riseEndPoint2;

        public SceneFader sceneFader;
        public string creditsSceneName = "Credits";

        private int _currentScratchCount;

        public static ScratchSequenceManager Instance;

        void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void RegisterScratch()
        {
            _currentScratchCount++;

            if (_currentScratchCount >= scratchThreshold)
            {
                StartCoroutine(TriggerEndSequence());
            }
        }

        private IEnumerator TriggerEndSequence()
        {
            if (kittyObject != null)
                kittyObject.SetActive(false);
        
            foreach (GameObject scratch in KittyScratch.SpawnedScratches)
            {
                if (scratch != null)
                    scratch.SetActive(false); 
            }
            yield return new WaitForSeconds(0.25f);

            if (explosionBackground != null)
            {
                explosionBackground.SetActive(true);
            }

            yield return new WaitForSeconds(1.5f);
            
            if (explosionBackground != null)
                explosionBackground.SetActive(false);
        

            if (skyBackground != null && !skyBackground.activeSelf)
                skyBackground.SetActive(true);

            yield return new WaitForSeconds(0.5f);
            
            if (risingKitty != null)
            {
                risingKitty.SetActive(true);
                yield return StartCoroutine(MoveObject(risingKitty, riseStartPoint.position, riseEndPoint.position));
                risingKitty.SetActive(false);
            }
        
            if (risingKittySecond != null)
            {
                risingKittySecond.SetActive(true);
                yield return StartCoroutine(MoveObjectWithCatch(risingKittySecond, riseStartPoint2.position, riseEndPoint2.position));
                risingKittySecond.SetActive(false);
            }

            yield return new WaitForSeconds(1f);

            if (sceneFader != null)
                sceneFader.FadeToScene(creditsSceneName);
        }


        private IEnumerator MoveObject(GameObject obj, Vector3 start, Vector3 end)
        {
            float duration = 2f;
            float time = 0f;
            obj.transform.position = start;
            obj.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);

            while (time < duration)
            {
                float t = time / duration;
                obj.transform.position = Vector3.Lerp(start, end, t);
                time += Time.deltaTime;
                yield return null;
            }

            obj.transform.position = end;
        }
        
        private IEnumerator MoveObjectWithCatch(GameObject obj, Vector3 start, Vector3 end)
        {
            float duration = 2f;
            float time = 0f;
            obj.transform.position = start;
            obj.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
            
            var position = spaceship.transform.position;
            Vector3 spaceshipStart = position + new Vector3(10f, 0f, 0f); 
            Vector3 spaceshipEnd = position;
            position = spaceshipStart;
            spaceship.transform.position = position;
            spaceship.SetActive(true);

            while (time < duration)
            {
                float t = time / duration;
                
                obj.transform.position = Vector3.Lerp(start, end, t);
                
                spaceship.transform.position = Vector3.Lerp(spaceshipStart, spaceshipEnd, t);

                time += Time.deltaTime;
                yield return null;
            }

            obj.transform.position = end;
            spaceship.transform.position = spaceshipEnd;
        }
    }
}
