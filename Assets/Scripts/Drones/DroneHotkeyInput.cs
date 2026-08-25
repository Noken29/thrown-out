using MobileBase;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Drones
{
    [DisallowMultipleComponent]
    public sealed class DroneHotkeyInput : MonoBehaviour
    {
        [SerializeField]
        private DroneBay droneBay;

        [SerializeField]
        private BaseRepairController repairController;

        private void Awake()
        {
            if (droneBay == null)
                droneBay = GetComponent<DroneBay>();

            if (repairController == null)
                repairController = GetComponent<BaseRepairController>();

            if (repairController == null)
                repairController = gameObject.AddComponent<BaseRepairController>();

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
                droneBay.TryOrder(DroneType.Mining);

            if (keyboard.digit2Key.wasPressedThisFrame)
                droneBay.TryOrder(DroneType.Explosive);

            if (keyboard.digit3Key.wasPressedThisFrame)
                droneBay.CycleMiningResource();

            if (keyboard.digit4Key.wasPressedThisFrame)
                droneBay.ToggleMiningDroneRecall();

            if (keyboard.digit5Key.wasPressedThisFrame)
                repairController.TryRepair();
        }
    }
}
