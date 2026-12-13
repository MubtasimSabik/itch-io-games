using System.Collections;
using UnityEngine;

namespace Managers
{
    public class FinishPoint : MonoBehaviour
    {
        public AudioClip finishAudioClip; 
        private AudioSource _finishAudio;
        
        public Animator animator;
        private static readonly int End1 = Animator.StringToHash("End");

        private void Start()
        {
            _finishAudio = transform.Find("Finish_Audio").GetComponent<AudioSource>();
            animator = GetComponentInChildren<Animator>();
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                _finishAudio.PlayOneShot(finishAudioClip);
                StartCoroutine(LevelTransition());
            }
        }

        private IEnumerator LevelTransition()
        {
            animator.SetTrigger(End1);
            yield return new WaitForSeconds(1);

            if (SceneController.Instance == null)
            {
                //Debug.LogWarning(" SceneController is missing! Creating a new one.");
                GameObject newSceneManager = new GameObject("SceneController");
                newSceneManager.AddComponent<SceneController>();
            }

            //Debug.Log(" SceneController exists, calling NextLevel...");
            SceneController.Instance.NextLevel();
        }


    }
}

