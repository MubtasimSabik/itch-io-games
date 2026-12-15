using System.Collections;
using UnityEngine;

public class AbductionSequenceStarter : MonoBehaviour
{
    [Header("UI Elements")]
    public GameObject abductionPanel;
    public GameObject firstCanvas; 

    [Header("Kitty Fall")]
    public FallingKittyController2 fallController; 

    [Header("Timings")]
    public float textDelay = 2f;
    public float textShowDuration = 2f;

    void Start()
    {
        StartCoroutine(AbductionSequence());
    }

    private IEnumerator AbductionSequence()
    {
        // if (abductionPanel != null)
        //     abductionPanel.SetActive(true);
        //
        // yield return new WaitForSeconds(textDelay);

        if (firstCanvas != null)
            firstCanvas.SetActive(true);

        yield return new WaitForSeconds(textShowDuration);

        // if (abductionPanel != null)
        //     abductionPanel.SetActive(false);
        if (firstCanvas != null)
            firstCanvas.SetActive(false);
        
        if (fallController != null)
            fallController.BeginFallSequence();
    }
}