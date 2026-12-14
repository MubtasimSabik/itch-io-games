using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace NeonRhythmBrawl.UI
{
    /// <summary>
    /// Which device the player is using (the last one a button was pressed on) and the on-screen names of the controls
    /// for it (gamepad players saw only keyboard keys in the tutorial prompts and dialogue).
    /// Prompt texts are written for the keyboard with each key in a colour tag (<c>&lt;color=#..&gt;J&lt;/color&gt;</c>);
    /// <see cref="ForDevice"/> swaps those keys for the pad's buttons when the gamepad is in use.
    /// </summary>
    public static class ControlGlyphs
    {
        /// <summary>The player last pressed something on a gamepad.</summary>
        public static bool UsingGamepad { get; private set; }

        /// <summary>Bumped whenever the device changes, so texts know to redraw.</summary>
        public static int Version { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            UsingGamepad = false;
            Version = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Listen()
        {
            InputSystem.onAnyButtonPress.Call(control =>
            {
                bool pad = control.device is Gamepad;
                // Mouse, touch and pen never change the labels (a finger on a phone isn't the keyboard).
                if (control.device is Pointer) return;
                if (pad == UsingGamepad) return;
                UsingGamepad = pad;
                Version++;
            });
        }

        /// <summary>Name the pad's buttons from now on (the on-screen touch gamepad is one).</summary>
        public static void UseGamepad()
        {
            if (UsingGamepad) return;
            UsingGamepad = true;
            Version++;
        }

        // Keyboard key → pad button (Xbox layout names: the most familiar on PC).
        private static readonly Regex ColouredKey = new Regex(@"<color=(#[0-9A-Fa-f]{6,8})>(J|K|L|Space|A|D|W|S)</color>");
        private static readonly Regex MovePair = new Regex(@"<color=(#[0-9A-Fa-f]{6,8})>A</color>\s*<color=#[0-9A-Fa-f]{6,8}>D</color>");

        /// <summary>The keyboard-written <paramref name="text"/> for the device in use.</summary>
        public static string ForDevice(string text)
        {
            if (!UsingGamepad || string.IsNullOrEmpty(text)) return text;
            text = MovePair.Replace(text, m => $"<color={m.Groups[1].Value}>Left stick</color>");
            return ColouredKey.Replace(text, m =>
            {
                string pad = PadName(m.Groups[2].Value);
                return IsFaceButton(pad) ? Button(pad) : $"<color={m.Groups[1].Value}>{pad}</color>";
            });
        }

        private static bool IsFaceButton(string pad) => pad == "A" || pad == "B" || pad == "X" || pad == "Y";

        /// <summary>A face button shown as [A] in its usual colour (A green, B red, X blue, Y yellow); other names as is.</summary>
        public static string Button(string pad)
        {
            string colour;
            switch (pad)
            {
                case "A": colour = "#5BD45B"; break;
                case "B": colour = "#FF5A5A"; break;
                case "X": colour = "#4FA3FF"; break;
                case "Y": colour = "#FFD23F"; break;
                default: return pad;
            }
            return $"<b><color={colour}>[{pad}]</color></b>";
        }

        /// <summary>Every face button letter (A, B, X, Y) standing alone in <paramref name="text"/> drawn as <see cref="Button"/>.</summary>
        public static string Buttons(string text) => Regex.Replace(text, @"(?<![A-Za-z])([ABXY])(?![A-Za-z])", m => Button(m.Value));

        /// <summary>The pad button standing in for keyboard key <paramref name="key"/>.</summary>
        public static string PadName(string key)
        {
            switch (key)
            {
                case "J": return "X";
                case "K": return "Y";
                case "L": return "B";
                case "Space": return "A";
                case "A": return "Left";
                case "D": return "Right";
                case "W": return "Up";
                case "S": return "Down";
                default: return key;
            }
        }
    }
}
