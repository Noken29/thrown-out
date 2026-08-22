using UnityEngine;

namespace MobileBase
{
    [DisallowMultipleComponent]
    public sealed class CameraRotationLock : MonoBehaviour
    {
        private void LateUpdate()
        {
            transform.rotation = Quaternion.identity;
        }
    }
}
