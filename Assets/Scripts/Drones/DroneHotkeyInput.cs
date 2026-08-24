using UnityEngine;
using UnityEngine.InputSystem;

namespace Drones
{
    [DisallowMultipleComponent]
    public sealed class DroneHotkeyInput : MonoBehaviour
    {
        [SerializeField]
        private DroneBay droneBay;

        private void Awake()
        {
            if (droneBay == null)
                droneBay = GetComponent<DroneBay>();

            if (droneBay == null)
            {
                Debug.LogError(
                    $"{nameof(DroneHotkeyInput)} needs a {nameof(DroneBay)}.",
                    this);
                enabled = false;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            if (keyboard.digit1Key.wasPressedThisFrame)
                droneBay.TryDeploy(DroneType.Mining);

            if (keyboard.digit2Key.wasPressedThisFrame)
                droneBay.TryDeploy(DroneType.Explosive);
        }
    }
}
