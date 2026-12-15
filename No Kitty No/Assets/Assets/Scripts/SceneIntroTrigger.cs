using UnityEngine;

namespace Assets.Scripts
{
    public class SceneIntroTrigger : MonoBehaviour
    {
        public GameObject litterBoxTrigger;  

        void Start()
        {
            DialogueManager.Instance.Show("Hnnnggg.. I just finished taking a space kitty poop!", 4f);
            Invoke(nameof(EnableTriggers), 6f); 
        }

        void EnableTriggers()
        {
            litterBoxTrigger.SetActive(true);
        }
    }
}