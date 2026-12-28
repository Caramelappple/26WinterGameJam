using System;
using System.Collections.Generic;
using DevLib.InputSO;
using Febucci.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    public sealed class DialogueBox : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private UIManager manager;
        [SerializeField] private UIPanel panel;
        [SerializeField] private TypewriterByCharacter typewriter;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Button nextButton;
        [SerializeField] private UIInputSO input;

        private IReadOnlyList<DialogueLine> _lines;
        private int _index;

        public event Action OnFinished;

        private void OnEnable()
        {
            nextButton.onClick.AddListener(Advance);
            input.OnPressClick += HandleClick;
        }

        private void OnDisable()
        {
            nextButton.onClick.RemoveListener(Advance);
            input.OnPressClick -= HandleClick;
        }

        public void Play(DialogueSO dialogue) => Play(dialogue.Lines);

        private void Play(IReadOnlyList<DialogueLine> lines)
        {
            if (lines.Count == 0)
            {
                Debug.LogWarning("대사 없음");
                return;
            }

            _lines = lines;
            _index = 0;
            manager.Open(panel);
            ShowLine();
        }

        private void HandleClick()
        {
            if (EventSystem.current.currentSelectedGameObject != nextButton.gameObject) return;

            Advance();
        }

        private void Advance()
        {
            if (typewriter.isShowingText)
            {
                typewriter.SkipTypewriter();
                return;
            }

            _index++;

            if (_index < _lines.Count)
            {
                ShowLine();
                return;
            }

            manager.Close(panel);
            OnFinished?.Invoke();
        }

        private void ShowLine()
        {
            DialogueLine line = _lines[_index];
            speakerText.text = line.speaker;
            portraitImage.sprite = line.portrait;
            portraitImage.enabled = line.portrait;
            typewriter.ShowText(line.text);
        }
    }
}
