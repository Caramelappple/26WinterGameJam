using UnityEngine;
using UnityEngine.InputSystem;

namespace DevLib.InputSO
{
    [CreateAssetMenu(fileName = "UI Input Data", menuName = "SO/UI Input SO", order = 1)]
    public class UIInputSO : ScriptableObject, Controls.IShortcutActions
    {
        public event System.Action OnKeyPressCancel;
        public event System.Action OnKeyPressInventory;
        public event System.Action OnKeyPressPrevTab;
        public event System.Action OnKeyPressNextTab;
        public event System.Action OnKeyPressNavigate;
        public event System.Action OnKeyPressSubmit;
        public event System.Action OnPressClick;
        public event System.Action<Vector2> OnPointerMove;
        public event System.Action<float> OnKeyPressRotate;
        public event System.Action OnKeyPressSkipStage;
        public event System.Action OnKeyHoldSkip;

        private Controls _controls;

        private void OnEnable()
        {
            if (_controls == null)
            {
                _controls = new Controls();
                _controls.Shortcut.SetCallbacks(this);
            }

            _controls.Shortcut.Enable();
        }

        private void OnDisable()
        {
            if (_controls != null)
                _controls.Shortcut.Disable();
        }

        public void OnCancel(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnKeyPressCancel?.Invoke();
        }

        public void OnInventory(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnKeyPressInventory?.Invoke();
        }

        public void OnPreviousTab(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnKeyPressPrevTab?.Invoke();
        }

        public void OnNextTab(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnKeyPressNextTab?.Invoke();
        }

        public void OnNavigate(InputAction.CallbackContext context)
        {
            if (context.ReadValue<Vector2>() != Vector2.zero)
                OnKeyPressNavigate?.Invoke();
        }

        public void OnSubmit(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnKeyPressSubmit?.Invoke();
        }

        public void OnSkipStage(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnKeyPressSkipStage?.Invoke();
        }

        public void OnSkipHold(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnKeyHoldSkip?.Invoke();
        }

        public void OnRotateLeft(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnKeyPressRotate?.Invoke(-1f);
        }

        public void OnRotateRight(InputAction.CallbackContext context)
        {
            if (context.performed)
                OnKeyPressRotate?.Invoke(1f);
        }

        public void OnPoint(InputAction.CallbackContext context)
        {
            OnPointerMove?.Invoke(context.ReadValue<Vector2>());
        }

        public void OnClick(InputAction.CallbackContext context)
        {
            if (context.ReadValueAsButton())
                OnPressClick?.Invoke();
        }
    }
}
