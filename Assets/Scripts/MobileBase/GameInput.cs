using UnityEngine;
using UnityEngine.InputSystem;

namespace MobileBase
{
    public class GameInput : MonoBehaviour
    {
        [SerializeField]
        private Camera worldCamera;

        public Vector2 MovingDirection { get; private set; }
        public Vector2 MouseWorldPosition { get; private set; }
        
        public bool IsMining { get; private set; }
        public bool FirePressedThisFrame { get; private set; }

        private void Awake()
        {
            if (worldCamera == null)
                worldCamera = Camera.main;

            if (worldCamera == null)
                Debug.LogError("GameInput cannot find a camera tagged MainCamera.", this);
        }
        
        private void Update()
        {
            Vector2 keyboardInput = Vector2.zero;
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) keyboardInput.y = 1;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) keyboardInput.y = -1;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) keyboardInput.x = -1;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) keyboardInput.x = 1;
            }

            // Tank controls need full throttle and steering at the same time.
            MovingDirection = keyboardInput;
            IsMining = keyboard != null && keyboard.fKey.isPressed;

            Mouse mouse = Mouse.current;
            FirePressedThisFrame = mouse != null && mouse.leftButton.wasPressedThisFrame;

            if (mouse == null || worldCamera == null)
                return;

            Vector2 screenPosition = mouse.position.ReadValue();
            Ray pointerRay = worldCamera.ScreenPointToRay(screenPosition);
            var worldPlane = new Plane(Vector3.forward, Vector3.zero);

            if (worldPlane.Raycast(pointerRay, out float distance))
                MouseWorldPosition = pointerRay.GetPoint(distance);
        }
    }
}
