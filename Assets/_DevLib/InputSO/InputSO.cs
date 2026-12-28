using UnityEngine;
using UnityEngine.InputSystem;

namespace DevLib.InputSO
{
    [CreateAssetMenu(fileName = "Input Data", menuName = "SO/Player Input SO", order = 0)]
    public class InputSO : ScriptableObject, Controls.IPlayerActions
    {
        public event System.Action OnKeyPressJump;
        public event System.Action OnKeyReleaseJump;

        private Controls _controls;

        public Vector2 MovementInput { get; private set; }


        private void OnEnable()
        {
            if (_controls == null)
            {
                _controls = new Controls();
                _controls.Player.SetCallbacks(this);
            }

            _controls.Player.Enable();
        }

        private void OnDisable()
        {
            if (_controls != null)
                _controls.Player.Disable();
        }

        public void OnMove(InputAction.CallbackContext context)
        {
            MovementInput = context.ReadValue<Vector2>();
        }

        public void OnJump(InputAction.CallbackContext context)
        {
            if(context.performed)
                OnKeyPressJump?.Invoke();
            if(context.canceled)
                OnKeyReleaseJump?.Invoke();
        }
    }
}
