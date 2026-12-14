using System.Collections;
using UnityEngine;

namespace Shooters
{
    /// <summary>
    /// Laser on a timer that can't bounce: it breaks every barrier it touches, reflect barriers included.
    /// isLaserActive picks the phase it starts in, so neighbouring lasers can alternate:
    /// ticked, it switches off at once and comes on after laserCooldown; unticked, it fires for laserCooldown first.
    /// After that it is on for laserDuration and off for laserCooldown.
    /// </summary>
    public class PeriodicLaser2 : LaserBase
    {
        public float laserDuration = 2f;
        public float laserCooldown = 1f;
        public bool isLaserActive;

        protected override int MaxReflections => 0;
        protected override bool IsFiring => isLaserActive && Line.enabled;

        protected override void Start()
        {
            base.Start();
            if (!enabled) return;

            var initialDelay = 0f;
            if (!isLaserActive)
            {
                initialDelay = laserCooldown;
                isLaserActive = true;
            }
            StartCoroutine(Cycle(initialDelay));
        }

        private IEnumerator Cycle(float initialDelay)
        {
            yield return new WaitForSeconds(initialDelay);
            while (true)
            {
                isLaserActive = !isLaserActive;
                Line.enabled = isLaserActive;
                laserSource.gameObject.SetActive(isLaserActive);
                yield return new WaitForSeconds(isLaserActive ? laserDuration : laserCooldown);
            }
            // ReSharper disable once IteratorNeverReturns
        }
    }
}
