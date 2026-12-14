using UnityEngine;

namespace Environmental
{
   public class LevelGateController0 : MonoBehaviour
   {
      public TerminalController terminal1, terminal2;
      public AudioClip gateClip;
      [SerializeField] private AudioSource _gateAudio;
      private bool _gateSoundPlayed;


      private void Start()
      {
      }

      private void Update()
      {
         if (terminal1 != null && terminal2 != null)
         {
            if (!terminal1.isOn && !terminal2.isOn)
            {
               if (!_gateSoundPlayed)
               {
                  _gateSoundPlayed = true;
                  Invoke(nameof(PlayGateSound), 0.5f);
                  Invoke(nameof(DisableGate), gateClip.length); 
               }
               //Debug.Log("both terminals turned off, gate opened!");
            }
         }
      }
      private void PlayGateSound()
      {
         if (_gateAudio != null) _gateAudio.PlayOneShot(gateClip);
      }
      private void DisableGate()
      {
         gameObject.SetActive(false);
      }
      
   }
}
