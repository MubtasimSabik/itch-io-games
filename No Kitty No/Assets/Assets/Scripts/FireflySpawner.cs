using System.Collections;
using UnityEngine;

namespace Assets.Scripts
{
    public class FireflySpawner : MonoBehaviour
    {
        public GameObject[] firefliesToActivate;

        private bool _triggered;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered) return;

            if (other.CompareTag("kitty"))
            {
                _triggered = true;
                StartCoroutine(DelayedSpawn());
            }
        }

        private IEnumerator DelayedSpawn()
        {
            yield return new WaitForSeconds(2f);

            foreach (GameObject firefly in firefliesToActivate)
            {
                firefly.SetActive(true);
            }

            DialogueManager.Instance.Show("aaaAAAAch!!!!", 2f);
        }
    }
}