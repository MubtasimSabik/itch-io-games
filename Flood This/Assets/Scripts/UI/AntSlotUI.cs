using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class AntSlotUI : MonoBehaviour
    {
        public int lockedBy; // 0 = free, 1 = P1, 2 = P2

        public bool IsTakenByOther(int playerID) => lockedBy != 0 && lockedBy != playerID;

        public void LockSlot(int playerID)
        {
            lockedBy = playerID;
            GetComponent<Image>().color = Color.gray;
        }

        public bool IsLocked() => lockedBy != 0;
    }
}