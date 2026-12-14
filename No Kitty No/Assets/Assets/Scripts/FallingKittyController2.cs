using UnityEngine;
using System.Collections;

public class FallingKittyController2 : MonoBehaviour
{
    [Header("Canvas")]
    public GameObject firstCanvas;

    [Header("Backgrounds")]
    public GameObject skyPhase;
    public GameObject blimpLandingPhase;
    public GameObject blimpTopPhase;

    [Header("Cat Sprites")]
    public GameObject fallingCat;
    public GameObject splatCat;
    public GameObject walkingCat;

    [Header("Sky Phase")]
    public Transform skyStart;
    public Transform skyEnd;

    [Header("Blimp Landing Phase")]
    public Transform blimpLandingStart;
    public Transform blimpLandingEnd;
    public Vector3 blimpLandingScale = new Vector3(0.12f, 0.12f, 0.12f);

    [Header("Blimp Top Phase")]
    public Transform blimpTopStart;
    public Transform blimpTopEnd;
    public Vector3 blimpTopScale = new Vector3(0.33709f, 0.33709f, 0.33709f);

    [Header("Timing")]
    public float fallDuration = 1.5f;
    public float splatPause = 1f;

    private bool _hasStarted = false;

    void Start()
    {
        if (!_hasStarted)
        {
            StartCoroutine(FullSequence());
        }
    }

    private IEnumerator FullSequence()
    {
        _hasStarted = true;

        // Show intro canvas for 3 seconds
        if (firstCanvas != null)
        {
            firstCanvas.SetActive(true);
            yield return new WaitForSeconds(3f);
            firstCanvas.SetActive(false);
        }

        // Setup
        fallingCat.SetActive(true);
        splatCat.SetActive(false);
        walkingCat.SetActive(false);

        // Phase 1: Sky
        SwapBackground(skyPhase);
        fallingCat.transform.position = skyStart.position;
        fallingCat.transform.localScale = skyStart.localScale;
        yield return StartCoroutine(FallFromTo(skyStart, skyEnd));

        // Phase 2: Blimp Landing
        SwapBackground(blimpLandingPhase);
        fallingCat.transform.position = blimpLandingStart.position;
        fallingCat.transform.localScale = blimpLandingScale;
        yield return StartCoroutine(FallFromTo(blimpLandingStart, blimpLandingEnd));

        // Phase 3: Blimp Top
        SwapBackground(blimpTopPhase);
        fallingCat.transform.position = blimpTopStart.position;
        fallingCat.transform.localScale = blimpTopScale;
        yield return StartCoroutine(FallFromTo(blimpTopStart, blimpTopEnd));

        // Splat → Walking
        fallingCat.SetActive(false);
        splatCat.SetActive(true);
        yield return new WaitForSeconds(splatPause);
        splatCat.SetActive(false);
        walkingCat.SetActive(true);
    }
    
    public void BeginFallSequence()
    {
        if (!_hasStarted)
            StartCoroutine(FullSequence());
    }


    private IEnumerator FallFromTo(Transform start, Transform end)
    {
        float time = 0f;
        while (time < fallDuration)
        {
            float t = time / fallDuration;
            fallingCat.transform.position = Vector3.Lerp(start.position, end.position, t);
            time += Time.deltaTime;
            yield return null;
        }
        fallingCat.transform.position = end.position;
    }

    private void SwapBackground(GameObject active)
    {
        skyPhase.SetActive(false);
        blimpLandingPhase.SetActive(false);
        blimpTopPhase.SetActive(false);
        if (active != null) active.SetActive(true);
    }
}
