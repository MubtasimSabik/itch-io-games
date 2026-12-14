using UnityEngine;

namespace Switches
{
    /// <summary>Plate that fires a laser while something stands on it.</summary>
    public class PressurePlateLaser : PressurePlateBase
    {
        public LineRenderer laser;

        protected override void Start()
        {
            base.Start();
            if (laser != null) laser.enabled = false;
        }

        protected override void OnPressed() => SetLaser(true);
        protected override void OnReleased() => SetLaser(false);

        private void SetLaser(bool on)
        {
            if (laser != null) laser.enabled = on;
        }
    }
}
