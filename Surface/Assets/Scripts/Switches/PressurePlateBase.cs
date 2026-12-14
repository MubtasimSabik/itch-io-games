using System.Collections.Generic;
using UnityEngine;

namespace Switches
{
    /// <summary>
    /// A plate pressed by the player or an enemy standing on it. It counts what is on it, so it stays down
    /// until the last one steps off (one leaving used to release it while another still stood there), and drives
    /// the "isPressed" animator parameter. One-shot plates stay down for good once pressed.
    /// </summary>
    public abstract class PressurePlateBase : MonoBehaviour
    {
        private static readonly int IsPressedParam = Animator.StringToHash("isPressed");

        private readonly Dictionary<GameObject, int> _onPlate = new Dictionary<GameObject, int>();
        private Animator _animator;
        private bool _pressed;
        private bool _usedUp;

        /// <summary>True for plates that work once and then stay pressed.</summary>
        protected virtual bool OneShot => false;

        protected abstract void OnPressed();
        protected virtual void OnReleased() { }

        protected virtual void Start()
        {
            _animator = GetComponent<Animator>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var body = Presser(other);
            if (body == null || _usedUp) return;
            _onPlate.TryGetValue(body, out var count);
            _onPlate[body] = count + 1;
            if (!_pressed) SetPressed(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var body = Presser(other);
            if (body == null || !_onPlate.TryGetValue(body, out var count)) return;
            if (count > 1) _onPlate[body] = count - 1;
            else _onPlate.Remove(body);
            if (_onPlate.Count == 0 && _pressed && !OneShot) SetPressed(false);
        }

        private void SetPressed(bool pressed)
        {
            _pressed = pressed;
            if (_animator != null) _animator.SetBool(IsPressedParam, pressed);
            if (pressed)
            {
                if (OneShot) _usedUp = true;
                OnPressed();
            }
            else
            {
                OnReleased();
            }
        }

        /// <summary>The player or enemy a collider belongs to, or null for anything else.</summary>
        private static GameObject Presser(Collider2D other)
        {
            var body = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            return body.CompareTag("Player") || body.CompareTag("Enemy") ? body : null;
        }

        protected AudioSource FindAudio(string childName)
        {
            var child = transform.Find(childName);
            return child != null ? child.GetComponent<AudioSource>() : null;
        }
    }
}
