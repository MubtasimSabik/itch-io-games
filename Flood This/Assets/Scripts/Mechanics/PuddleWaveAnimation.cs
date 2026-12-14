using UnityEngine;

namespace Mechanics
{
    public class PuddleWaveAnimation : MonoBehaviour
    {
        private Animator _anim;

        private void Start()
        {
            _anim = GetComponent<Animator>();
            if (_anim != null)
            {
                _anim.Play("Waves"); 
            }
        }
    }
}