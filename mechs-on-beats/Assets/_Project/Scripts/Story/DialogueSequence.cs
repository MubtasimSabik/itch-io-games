using System;
using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>One conversation: an ordered list of lines. Edit the text here; cutscenes play it.</summary>
    [CreateAssetMenu(menuName = "NRB/Dialogue Sequence", fileName = "Dialogue")]
    public class DialogueSequence : ScriptableObject
    {
        [Serializable]
        public class Line
        {
            public DialogueSpeaker speaker;
            [TextArea(2, 5)] public string text;
        }

        [SerializeField] private Line[] lines = new Line[0];

        public Line[] Lines => lines;

#if UNITY_EDITOR
        public void EditorSetLines(Line[] value) => lines = value;
#endif
    }
}
