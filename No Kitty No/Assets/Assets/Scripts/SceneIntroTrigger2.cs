using UnityEngine;

namespace Assets.Scripts
{
    public class SceneIntroTrigger2 : MonoBehaviour
    {
        void Start()
        {
            Invoke(nameof(ShowIntro), 0.25f); 
        }

        void ShowIntro()
        {
            DialogueManager.Instance.Show("Dammit! I had my space kitty fur just the way I like it!", 4f);
        }
    }
}