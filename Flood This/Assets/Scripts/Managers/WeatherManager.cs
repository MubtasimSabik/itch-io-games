using System;
using System.Collections;
using System.Collections.Generic;
using Controllers;
using UI;
using UnityEngine;

namespace Managers
{
    public class WeatherManager : MonoBehaviour
    {
        public CloudController cloudController;
        public RainController rainController;
        public MainHUD hud; // assign in Inspector

        private int _currentPhaseIndex;
        //private float _phaseTimer = 0f;

        private List<WeatherPhase> _phases;
        private Coroutine _rainDelayCoroutine;

        private void Start()
        {
            InitializePhases();
            StartCoroutine(RunWeatherCycle());
        }

        private void InitializePhases()
        {
            _phases = new List<WeatherPhase>
            {
                new WeatherPhase(WeatherPhase.PhaseType.Calm, 7f),
                new WeatherPhase(WeatherPhase.PhaseType.Rain, 60f, 8f, 1.3f),
                new WeatherPhase(WeatherPhase.PhaseType.Calm, 10f),
                new WeatherPhase(WeatherPhase.PhaseType.Rain, 78f, 8f, 1.2f),
                new WeatherPhase(WeatherPhase.PhaseType.Calm, 15f),
                new WeatherPhase(WeatherPhase.PhaseType.Rain, 120f, 8f, 1.0f),
                new WeatherPhase(WeatherPhase.PhaseType.Calm, 15f),
                new WeatherPhase(WeatherPhase.PhaseType.Rain, 150f, 8f, 0.8f),
                new WeatherPhase(WeatherPhase.PhaseType.Calm, 15f),
                new WeatherPhase(WeatherPhase.PhaseType.Rain, 150f,8f,  0.75f),
                new WeatherPhase(WeatherPhase.PhaseType.Calm, 15f),
                new WeatherPhase(WeatherPhase.PhaseType.Rain, 150f,8f,  0.70f)
            };
            // _phases = new List<WeatherPhase>
            // {
            //     new WeatherPhase(WeatherPhase.PhaseType.Rain, 300f, 8f, 0.1f) //Extreme rain for testing
            // };
        }

        private IEnumerator RunWeatherCycle()
        {
            while (_currentPhaseIndex < _phases.Count)
            {
                var phase = _phases[_currentPhaseIndex];

                switch (phase.type)
                {
                    case WeatherPhase.PhaseType.Calm:
                        cloudController.SetCloudMode(CloudController.CloudMode.White);
                        rainController.StopRain();
                        if (hud != null) hud.SetStorm(false); // Pause timer
                        break;

                    case WeatherPhase.PhaseType.Rain:
                        cloudController.SetCloudMode(CloudController.CloudMode.Grey);
                        if (_rainDelayCoroutine != null) StopCoroutine(_rainDelayCoroutine);
                        _rainDelayCoroutine = StartCoroutine(DelayedRainStart(phase.rainDelay, phase.rainInterval));
                        if (hud != null) hud.SetStorm(true); // Start timer
                        break;
                
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                yield return new WaitForSeconds(phase.duration);
                _currentPhaseIndex++;
            }
        }

        private IEnumerator DelayedRainStart(float delay, float interval)
        {
            yield return new WaitForSeconds(delay);
            rainController.StartRain(interval);
        }
    
        public void ForceCalmWeather()
        {
            // Stop current coroutine if it's running
            StopAllCoroutines();

            cloudController.SetCloudMode(CloudController.CloudMode.White);
            rainController.StopRain();
            if (hud != null)
                hud.SetStorm(false); // Pause the storm timer

            //Debug.Log("Weather forced to calm.");
        }

    }

    [Serializable]
    public class WeatherPhase
    {
        public enum PhaseType { Calm, Rain }

        public PhaseType type;
        public float duration;
        public float rainDelay;
        public float rainInterval;

        public WeatherPhase(PhaseType type, float duration, float rainDelay = 0f, float rainInterval = 0f)
        {
            this.type = type;
            this.duration = duration;
            this.rainDelay = rainDelay;
            this.rainInterval = rainInterval;
        }
    }
}