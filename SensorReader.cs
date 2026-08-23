using UnityEngine;
using UnityEngine.InputSystem;

namespace LaserFitController
{
    /// <summary>
    /// WHY THIS EXISTS: the only file that touches phone hardware. Android's OS
    /// already fuses the gyroscope + accelerometer + compass into a clean
    /// orientation quaternion (the "attitude"), so we never write sensor-fusion
    /// math — we just read the fused value every frame.
    ///
    /// Sensors are OFF by default in Unity's Input System (battery), so we must
    /// explicitly enable them. In the Editor there are no sensors, so we stream
    /// a slow fake spin — handy for testing the network path from your desk.
    /// </summary>
    public class SensorReader : MonoBehaviour
    {
        public bool HasGyro { get; private set; }
        public Quaternion Attitude { get; private set; } = Quaternion.identity;
        public Vector3 Acceleration { get; private set; }

        void OnEnable()
        {
            TryEnableSensors();
        }

        void TryEnableSensors()
        {
            if (!HasGyro && AttitudeSensor.current != null)
            {
                InputSystem.EnableDevice(AttitudeSensor.current);
                HasGyro = true;
            }
            if (Accelerometer.current != null)
                InputSystem.EnableDevice(Accelerometer.current);
        }

        void Update()
        {
            // Some devices register their sensors a moment after startup.
            if (!HasGyro)
                TryEnableSensors();

#if UNITY_EDITOR
            if (!HasGyro)
            {
                // Desk testing without a phone: a gentle fake rotation.
                Attitude = Quaternion.Euler(0f, Time.time * 30f, 0f);
                Acceleration = Vector3.down;
                return;
            }
#endif
            if (AttitudeSensor.current != null)
                Attitude = AttitudeSensor.current.attitude.ReadValue();
            if (Accelerometer.current != null)
                Acceleration = Accelerometer.current.acceleration.ReadValue();
        }
    }
}
