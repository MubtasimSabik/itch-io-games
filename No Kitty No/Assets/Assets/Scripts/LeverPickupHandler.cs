using UnityEngine;

public class LeverPickupHandler : MonoBehaviour
{
    public GameObject heldLeverUI;

    private bool _pickedUp = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_pickedUp) return;

        if (other.CompareTag("paw"))
        {
            _pickedUp = true;
            heldLeverUI.SetActive(true);
            gameObject.SetActive(false);
        }
    }
}