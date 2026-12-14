using System.Collections;
using UnityEngine;

namespace Assets.Scripts
{
    public class DuckMiniGameController : MonoBehaviour
    {
        public SceneFader sceneFader;
        
        public GameObject googlyEyePanel;        
        public GameObject intactWindowPanel;    
        public GameObject brokenWindowPanel;  
        public GameObject pawCursorUI;
        
        public KittyMovement catMovement;
        public GameObject cat;
        public Animator catAnimator;
        
        public GameObject fallingCat;        
        public GameObject dialogueCanvas;    
        
        public GameObject interiorNormal;
        public GameObject interiorBroken;

        private bool _isInRange;
        private bool _started;

        void Update()
        {
            if (_isInRange && !_started && Input.GetKeyDown(KeyCode.E))
            {
                _started = true;
                StartCoroutine(StartMinigameSequence());
            }
        }

        private IEnumerator StartMinigameSequence()
        {
            if (catMovement != null)
                catMovement.canMove = false;
        
            googlyEyePanel.SetActive(false);
            intactWindowPanel.SetActive(false);
            brokenWindowPanel.SetActive(false);
            if (pawCursorUI != null) pawCursorUI.SetActive(false);
            Cursor.visible = false;
        
            googlyEyePanel.SetActive(true);
            //Debug.Log("Googly eyes showing...");
            yield return new WaitForSeconds(2.5f);
            googlyEyePanel.SetActive(false);
        
            intactWindowPanel.SetActive(true);
            if (pawCursorUI != null) pawCursorUI.SetActive(true);
        }

        public void ShowBrokenWindow()
        {
            intactWindowPanel.SetActive(false);
            brokenWindowPanel.SetActive(true);
        }

        public void EndMinigame()
        {
            
            brokenWindowPanel.SetActive(false);
            if (pawCursorUI != null) pawCursorUI.SetActive(false);
            Cursor.visible = true;
            
            if (interiorNormal != null) interiorNormal.SetActive(false);
            if (interiorBroken != null) interiorBroken.SetActive(true);
            
            if (dialogueCanvas != null) dialogueCanvas.SetActive(false);
            
            if (cat != null) cat.SetActive(false);
            
            if (fallingCat != null)
            {
                fallingCat.SetActive(true);
                StartCoroutine(ShrinkAndFly(fallingCat));
            }
        }


        private IEnumerator ShrinkAndFly(GameObject fallingCatObj)
        {
            Vector3 startPos = fallingCatObj.transform.position;
            Vector3 endPos = startPos + new Vector3(0, 3f, 0);
            Vector3 startScale = fallingCatObj.transform.localScale;
            Vector3 endScale = Vector3.zero;

            float time = 0f;
            float duration = 1.2f;

            while (time < duration)
            {
                float t = time / duration;
                fallingCatObj.transform.position = Vector3.Lerp(startPos, endPos, t);
                fallingCatObj.transform.localScale = Vector3.Lerp(startScale, endScale, t);
                time += Time.deltaTime;
                yield return null;
            }

            fallingCatObj.SetActive(false);
        
            yield return new WaitForSeconds(0.5f); 

            sceneFader.FadeToScene("Street_Exterior");
        }
    


        public IEnumerator BreakWindowAndExit()
        {
            ShowBrokenWindow();

            yield return new WaitForSeconds(1.2f);

            EndMinigame();
        }


        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("kitty"))
            {
                _isInRange = true;
                DialogueManager.Instance.Show("If I press E, I can play with my toy!", 999f);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("kitty"))
            {
                _isInRange = false;
                DialogueManager.Instance.Hide();
            }
        }
    }
}
