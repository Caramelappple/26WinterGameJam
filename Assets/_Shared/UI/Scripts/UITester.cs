using System;
using System.Collections.Generic;
using DevLib.EventChannel;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UI
{
    public sealed class UITester : MonoBehaviour
    {
        [Header("채널")]
        [SerializeField] private StringEventChannelSO toastChannel;
        [SerializeField] private StringEventChannelSO hintChannel;
        [SerializeField] private EventChannelSO hideHintChannel;
        [SerializeField] private IntEventChannelSO scoreChannel;
        [SerializeField] private IntEventChannelSO coinChannel;
        [SerializeField] private IntEventChannelSO clearChannel;
        [SerializeField] private IntEventChannelSO failChannel;

        [Header("대화")]
        [SerializeField] private DialogueSO dialogue;

        private readonly List<InputAction> _keys = new();
        private int _score;
        private int _coin;

        private void Awake()
        {
            Bind("<Keyboard>/1", () => toastChannel.Raise("토스트 테스트"));
            Bind("<Keyboard>/2", () => hintChannel.Raise("튜토리얼 안내 테스트"));
            Bind("<Keyboard>/3", hideHintChannel.Raise);
            Bind("<Keyboard>/4", () => scoreChannel.Raise(_score += 100));
            Bind("<Keyboard>/5", () => coinChannel.Raise(++_coin));
            Bind("<Keyboard>/6", () => FindAnyObjectByType<DialogueBox>().Play(dialogue));
            Bind("<Keyboard>/7", () => clearChannel.Raise(_score));
            Bind("<Keyboard>/8", () => failChannel.Raise(_score));
        }

        private void OnEnable()
        {
            foreach (InputAction key in _keys)
                key.Enable();
        }

        private void OnDisable()
        {
            foreach (InputAction key in _keys)
                key.Disable();
        }

        private void OnDestroy()
        {
            foreach (InputAction key in _keys)
                key.Dispose();
        }

        private void Bind(string path, Action onPressed)
        {
            InputAction key = new(binding: path);
            key.performed += _ => onPressed();
            _keys.Add(key);
        }
    }
}
