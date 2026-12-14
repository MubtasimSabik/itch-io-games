using UnityEngine;

namespace Mechanics
{
    public class ItemEquipper : MonoBehaviour
    {
        [SerializeField] private Transform holdPoint;

        private GameObject _equippedItem;

        public void Equip(string itemName)
        {
            // Cleanup previous item
            if (_equippedItem != null)
                Destroy(_equippedItem);

            var prefab = Resources.Load<GameObject>("Items/" + itemName);
            if (prefab != null)
            {
                _equippedItem = Instantiate(prefab, holdPoint);
                _equippedItem.transform.localPosition = Vector3.zero;
            }
            else
            {
                Debug.LogWarning("Item not found: " + itemName);
            }
        }
    }
}