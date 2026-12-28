using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    [Serializable]
    public struct DialogueLine
    {
        public string speaker;
        public Sprite portrait;
        [TextArea] public string text;
    }

    [CreateAssetMenu(fileName = "Dialogue", menuName = "SO/UI/Dialogue", order = 0)]
    public sealed class DialogueSO : ScriptableObject
    {
        [SerializeField] private List<DialogueLine> lines = new();

        public IReadOnlyList<DialogueLine> Lines => lines;
    }
}
