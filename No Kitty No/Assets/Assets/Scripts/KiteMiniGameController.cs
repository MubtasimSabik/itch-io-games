using System.Collections;
using UnityEngine;

namespace Assets.Scripts
{
    public class KiteMinigameController : MonoBehaviour
    {
        public GameObject rooftopObject;
        public GameObject kittyObject;

        public GameObject googlyEyePanel;
        public GameObject kiteBattlePanel;
        public GameObject kitePlayer;

        public GameObject wasdTipText;
        public GameObject skyDialogueText;
        public GameObject friendOrFoeText;
        public GameObject notOnMySkiesText;
        public GameObject unstoppableText;
        public GameObject wannaDance;

        public GameObject enemyKite1;
        public GameObject enemyKite2;
        public GameObject enemyKite3;
        public GameObject droneObject;

        private bool _isInRange;
        private bool _minigameStarted;
        private bool _firstKiteDown;

        void Update()
        {
            if (_isInRange && !_minigameStarted && Input.GetKeyDown(KeyCode.E))
            {
                _minigameStarted = true;
                StartCoroutine(StartMinigameSequence());
            }
        }

        private IEnumerator StartMinigameSequence()
        {
            if (rooftopObject != null) rooftopObject.SetActive(false);
            if (kittyObject != null) kittyObject.SetActive(false);
            
            googlyEyePanel.SetActive(false);
            kiteBattlePanel.SetActive(false);
            kitePlayer.SetActive(false);
            wasdTipText.SetActive(false);
            skyDialogueText.SetActive(false);
            friendOrFoeText.SetActive(false);
            notOnMySkiesText.SetActive(false);
            unstoppableText.SetActive(false);
            
            googlyEyePanel.SetActive(true);
            yield return new WaitForSeconds(1.5f);
            googlyEyePanel.SetActive(false);
            
            kiteBattlePanel.SetActive(true);
            kitePlayer.SetActive(true);
            
            wasdTipText.SetActive(true);
            yield return new WaitForSeconds(3f);
            wasdTipText.SetActive(false);
            
            skyDialogueText.SetActive(true);
            yield return new WaitForSeconds(3f);
            skyDialogueText.SetActive(false);

            if (enemyKite1 != null) enemyKite1.SetActive(true);
            
            friendOrFoeText.SetActive(true);
            yield return new WaitForSeconds(2f);
            friendOrFoeText.SetActive(false);
        }

        public void NotifyFirstKiteDown()
        {
            if (_firstKiteDown) return;
            _firstKiteDown = true;

            StartCoroutine(HandleSecondWave());
        }

        private IEnumerator HandleSecondWave()
        {
            notOnMySkiesText.SetActive(true);
            yield return new WaitForSeconds(2.5f);
            notOnMySkiesText.SetActive(false);

            yield return new WaitForSeconds(2f);

            if (enemyKite2 != null) enemyKite2.SetActive(true);
            if (enemyKite3 != null) enemyKite3.SetActive(true);
        
            yield return new WaitForSeconds(1f);
            wannaDance.SetActive(true);
            yield return new WaitForSeconds(2f);
            wannaDance.SetActive(false);

            yield return new WaitForSeconds(3f);

            NotifyWave2KiteDown();
        }


        private void NotifyWave2KiteDown()
        {
            StartCoroutine(TriggerDrone());
        }

        private IEnumerator TriggerDrone()
        {
            unstoppableText.SetActive(true);
            yield return new WaitForSeconds(2.5f);
            unstoppableText.SetActive(false);

            if (droneObject != null)
            {
                droneObject.SetActive(true);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("kitty"))
                _isInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("kitty"))
                _isInRange = false;
        }
    }
}