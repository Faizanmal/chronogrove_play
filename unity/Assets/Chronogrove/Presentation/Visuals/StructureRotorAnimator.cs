using UnityEngine;

namespace Chronogrove.Presentation
{
    /// <summary>
    /// Lightweight procedural rotor animation for Waterwheel (wheel_rotor) and WindTurbine (blade_rotor).
    /// Respects disabled state and reduced-motion accessibility.
    /// Filename matches class name identically to guarantee valid Unity MonoScript serialization.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StructureRotorAnimator : MonoBehaviour
    {
        public Transform rotorTransform;
        public Vector3 localSpinAxis = Vector3.forward;
        public float degreesPerSecond = 90f;
        public bool isActive = true;
        public bool reducedMotion = false;

        private void Update()
        {
            if (!isActive || reducedMotion || rotorTransform == null) return;
            rotorTransform.Rotate(localSpinAxis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
