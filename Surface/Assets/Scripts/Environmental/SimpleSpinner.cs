using UnityEngine;
using UnityEngine.UI;

namespace Environmental
{
    [RequireComponent(typeof(Image))]
    public class SimpleSpinner : MonoBehaviour
    {
        [Header("Rotation")]
        public bool rotation = true;
        [Range(-10, 10), Tooltip("Value in Hz (revolutions per second).")]
        public float rotationSpeed = 1;
        public AnimationCurve rotationAnimationCurve = AnimationCurve.Linear(0, 0, 1, 1);

        [Header("Color Switching")]
        public bool colorSwitching = true;
        [Tooltip("Time in seconds for each color change.")]
        public float colorSwitchSpeed = 1f;
        public Color colorA = new Color(0.96f, 0.87f, 0.70f); // Beige
        public Color colorB = Color.white; // White

        [Header("Options")]
        public bool randomPeriod = true;

        private Image _image;
        private float _period;
        private float _colorSwitchTimer;

        public void Start()
        {
            _image = GetComponent<Image>();
            _period = randomPeriod ? Random.Range(0f, 1f) : 0;
        }

        public void Update()
        {
            if (rotation)
            {
                transform.localEulerAngles = new Vector3(0, 0, -360 * rotationAnimationCurve.Evaluate((rotationSpeed * Time.time + _period) % 1));
            }

            if (colorSwitching)
            {
                _colorSwitchTimer += Time.deltaTime;
                
                float t = Mathf.PingPong(_colorSwitchTimer / colorSwitchSpeed, 1); 
                _image.color = Color.Lerp(colorA, colorB, t);
            }
        }
    }
}