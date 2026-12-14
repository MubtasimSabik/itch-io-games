using System.Collections;
using UnityEngine;

namespace Shooters
{
    /// <summary>
    /// Laser on a timer: on for laserDuration, off for laserCooldown, starting on. Bounces once off a reflect
    /// barrier; a receiver hit by the bounced beam completes the puzzle.
    /// </summary>
    public class PeriodicLaser : LaserBase
    {
        public float laserDuration = 2f;
        public float laserCooldown = 1f;

        protected override int MaxReflections => 1;

        protected override void Start()
        {
            base.Start();
            if (enabled) StartCoroutine(Cycle());
        }

        private IEnumerator Cycle()
        {
            while (true)
            {
                SetOn(true);
                yield return new WaitForSeconds(laserDuration);
                SetOn(false);
                yield return new WaitForSeconds(laserCooldown);
            }
            // ReSharper disable once IteratorNeverReturns
        }

        private void SetOn(bool on)
        {
            Line.enabled = on;
            laserSource.gameObject.SetActive(on);
        }
    }
}
