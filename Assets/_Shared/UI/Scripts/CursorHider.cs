using DevLib.InputSO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    public sealed class CursorHider : MonoBehaviour
    {
        private const float MoveThreshold = 1f;

        [Header("연결")]
        [SerializeField] private UIInputSO input;

        private float _pointX;
        private float _lastX;
        private bool _hidden;
        private bool _locked;
        private string _state;

        private void OnEnable()
        {
            input.OnKeyPressNavigate += HideOnSelection;
            input.OnKeyPressSubmit += HideOnSelection;
            input.OnKeyPressCancel += HandleCancel;
            input.OnPointerMove += HandlePoint;
            input.OnPressClick += HandleClick;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Update()
        {
            if (Mathf.Abs(_pointX - _lastX) > MoveThreshold) SetHidden(false);

            _lastX = _pointX;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            SetLocked(selected && IsInGame(selected));
            Cursor.visible = selected && !_hidden && !_locked;

            string state = $"{(Cursor.visible ? 1 : 0)}{(_hidden ? 1 : 0)} {(selected ? selected.name : "-")}";
            if (state.Length > 10) state = state[..10];
            if (state == _state) return;

            _state = state;
            Debug.Log(state);
        }

        private void OnDisable()
        {
            input.OnKeyPressNavigate -= HideOnSelection;
            input.OnKeyPressSubmit -= HideOnSelection;
            input.OnKeyPressCancel -= HandleCancel;
            input.OnPointerMove -= HandlePoint;
            input.OnPressClick -= HandleClick;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SetHidden(false);
            Cursor.visible = true;
        }

        private void HandleCancel() => SetHidden(true);

        private void HandlePoint(Vector2 point) => _pointX = point.x;

        private void HandleClick() => SetHidden(false);

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _hidden = true;
            Refresh();
        }

        private void HideOnSelection()
        {
            if (!EventSystem.current.currentSelectedGameObject) return;

            SetHidden(true);
        }

        private void SetHidden(bool hidden)
        {
            if (_hidden == hidden) return;

            _hidden = hidden;
            Refresh();
        }

        private static bool IsInGame(GameObject selected)
        {
            UIPanel panel = selected.GetComponentInParent<UIPanel>();
            return panel && !panel.ShowsCursor;
        }

        private void SetLocked(bool locked)
        {
            if (_locked == locked) return;

            _locked = locked;
            Refresh();
        }

        private void Refresh()
        {
            foreach (GraphicRaycaster raycaster in FindObjectsByType<GraphicRaycaster>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                raycaster.enabled = !_hidden && !_locked;
        }
    }
}
