using UnityEngine;
using System.Collections;

public class FallingKittyController : MonoBehaviour
{
    [Header("Backgrounds")]
    public GameObject backgroundSpace;
    public GameObject backgroundSky;
    public GameObject backgroundCity;

    [Header("Cat Sprites")]
    public GameObject fallingCat;
    public GameObject splatCat;
    public GameObject walkingCat;

    [Header("Sky Fall Settings")]
    public float skyFallDuration = 3f;
    public float skySwapTime = 1.5f;
    public Transform skyStartPoint;
    public Transform skyEndPoint;

    [Header("City Fall Settings")]
    public float cityFallDuration = 2f;
    public float citySwapDelay = 0.3f;
    public Transform cityStartPoint;
    public Transform cityEndPoint;

    [Header("Transition Timing")]
    public float splatPause = 1f;

    void Start()
    {
        SwapBackground(backgroundSpace);

        fallingCat.transform.position = skyStartPoint.position;
        fallingCat.transform.localScale = skyStartPoint.localScale;

        fallingCat.SetActive(true);
        splatCat.SetActive(false);
        walkingCat.SetActive(false);

        StartCoroutine(FallSequence());
    }
    
    private IEnumerator FallSequence()
    {
        SwapBackground(backgroundSpace);
        var position = skyStartPoint.position;
        var position1 = skyEndPoint.position;
        yield return StartCoroutine(FallFromTo(position, position1));
        
        SwapBackground(backgroundSky);
        var position2 = fallingCat.transform.position;
        position2 = position;
        yield return StartCoroutine(FallFromTo(position, position1));
        
        SwapBackground(backgroundCity);
        var position3 = cityStartPoint.position;
        position2 = position3;
        fallingCat.transform.position = position2;
        fallingCat.transform.localScale = new Vector3(0.33709f, 0.33709f, 0.33709f); // scale instantly
        yield return StartCoroutine(FallFromTo(position3, cityEndPoint.position));

    
        fallingCat.SetActive(false);
        splatCat.SetActive(true);
        yield return new WaitForSeconds(splatPause);
        
        splatCat.SetActive(false);
        walkingCat.SetActive(true);
    }
    
    private IEnumerator FallFromTo(Vector3 start, Vector3 end)
    {
        float duration = 1.5f; 
        float time = 0f;

        while (time < duration)
        {
            float t = time / duration;
            fallingCat.transform.position = Vector3.Lerp(start, end, t);
            time += Time.deltaTime;
            yield return null;
        }

        fallingCat.transform.position = end;
    }

    private void SwapBackground(GameObject bgToShow)
    {
        backgroundSpace.SetActive(false);
        backgroundSky.SetActive(false);
        backgroundCity.SetActive(false);

        bgToShow.SetActive(true);
    }
}
