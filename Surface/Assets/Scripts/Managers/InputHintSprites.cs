using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Managers
{
    /// <summary>
    /// Pairs of tutorial hint images, one drawn for the keyboard and one for a gamepad. Whenever a level loads
    /// or the player switches device, every sprite in the scene that is one half of a pair is swapped to the
    /// half for the current device. Lives in Resources so it works without any setup in the levels.
    /// </summary>
    [CreateAssetMenu(fileName = "InputHintSprites", menuName = "Surface/Input Hint Sprites")]
    public class InputHintSprites : ScriptableObject
    {
        [Serializable]
        public struct Pair
        {
            public Sprite keyboard;
            public Sprite gamepad;
        }

        public List<Pair> pairs = new List<Pair>();

        private static InputHintSprites _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            _instance = Resources.Load<InputHintSprites>("InputHintSprites");
            if (_instance == null) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            GameInput.DeviceChanged -= ApplyToScene;
            GameInput.DeviceChanged += ApplyToScene;
            ApplyToScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyToScene();

        private static void ApplyToScene()
        {
            if (_instance == null) return;
            var gamepad = GameInput.UsingGamepad;
            foreach (var spriteRenderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var swap = _instance.Counterpart(spriteRenderer.sprite, gamepad);
                if (swap != null) spriteRenderer.sprite = swap;
            }
        }

        /// <summary>The image to show on the given device, if the sprite is one of the pairs.</summary>
        private Sprite Counterpart(Sprite sprite, bool gamepad)
        {
            if (sprite == null) return null;
            foreach (var pair in pairs)
            {
                if (sprite == pair.keyboard || sprite == pair.gamepad) return gamepad ? pair.gamepad : pair.keyboard;
            }
            return null;
        }
    }
}
