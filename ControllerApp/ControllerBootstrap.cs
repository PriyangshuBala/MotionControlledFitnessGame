using UnityEngine;

namespace LaserFitController
{
    /// <summary>
    /// WHY THIS EXISTS: the controller app's composition root AND its entire UI.
    /// Like the game's GameBootstrap, this is the only component you add to the
    /// scene by hand — it creates the sensor reader and UDP sender itself.
    ///
    /// The UI is deliberately IMGUI (OnGUI): for a three-control utility screen
    /// it needs no canvas, no fonts, no prefabs, and can't be mis-wired. If this
    /// app ever grows a real design, swap this class for a uGUI screen — nothing
    /// else references it.
    ///
    /// It also handles phone housekeeping: keep the screen awake, lock portrait,
    /// remember the last PC IP between sessions.
    /// </summary>
    public class ControllerBootstrap : MonoBehaviour
    {
        const string IpPrefKey = "laserfit.pc_ip";

        SensorReader _sensors;
        UdpSensorSender _sender;
        string _ip;
        string _status = "";

        GUIStyle _title, _label, _small, _warn, _field, _button, _bigButton;
        bool _stylesReady;

        void Awake()
        {
            Application.targetFrameRate = 60;                    // matches the send rate
            Screen.sleepTimeout = SleepTimeout.NeverSleep;       // you're holding it, not tapping it
            Screen.orientation = ScreenOrientation.Portrait;

            _sensors = gameObject.AddComponent<SensorReader>();
            _sender = gameObject.AddComponent<UdpSensorSender>();
            _sender.Init(_sensors);

            _ip = PlayerPrefs.GetString(IpPrefKey, "192.168.");
        }

        void OnGUI()
        {
            EnsureStyles();

            // Scale the UI to a 420-unit-wide virtual screen so controls are
            // finger-sized on every phone, regardless of pixel density.
            float scale = Screen.width / 420f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUILayout.BeginArea(new Rect(20f, 30f, 380f, Screen.height / scale - 60f));

            GUILayout.Label("LaserFit Controller", _title);
            GUILayout.Space(6f);

            if (!_sensors.HasGyro && !Application.isEditor)
                GUILayout.Label("No gyroscope detected — this phone cannot act as the sword.", _warn);
            if (Application.isEditor && !_sensors.HasGyro)
                GUILayout.Label("(Editor mode: streaming a simulated rotation)", _small);

            if (!_sender.IsRunning)
            {
                GUILayout.Label("PC address — shown at the bottom of the game screen:", _label);
                _ip = GUILayout.TextField(_ip, _field, GUILayout.Height(64f));
                GUILayout.Space(10f);

                if (GUILayout.Button("CONNECT", _button, GUILayout.Height(90f)))
                {
                    if (_sender.Connect(_ip, UdpSensorSender.DefaultPort, out string error))
                    {
                        PlayerPrefs.SetString(IpPrefKey, _ip);
                        PlayerPrefs.Save();
                        _status = "Streaming. Point the phone at the screen and tap RECENTER.";
                    }
                    else
                    {
                        _status = error;
                    }
                }
            }
            else
            {
                GUILayout.Label($"Streaming to {_sender.TargetLabel}   ({_sender.PacketsPerSecond} pkt/s)", _label);
                GUILayout.Space(12f);

                if (GUILayout.Button("RECENTER\npoint at the screen, then tap", _bigButton, GUILayout.Height(170f)))
                {
                    _sender.RequestRecenter();
                    Handheld.Vibrate();
                    _status = "Recentered. Swing away!";
                }

                GUILayout.Space(10f);
                if (GUILayout.Button("Disconnect", _button, GUILayout.Height(64f)))
                {
                    _sender.Disconnect();
                    _status = "Disconnected.";
                }
            }

            GUILayout.Space(10f);
            if (!string.IsNullOrEmpty(_status))
                GUILayout.Label(_status, _label);

            Vector3 euler = _sensors.Attitude.eulerAngles;
            GUILayout.Label($"Attitude  x:{euler.x:0}  y:{euler.y:0}  z:{euler.z:0}", _small);

            GUILayout.FlexibleSpace();
            GUILayout.Label("Keep this app open while playing. Phone and PC must be on the same Wi-Fi — or connect the PC to this phone's hotspot.", _small);
            GUILayout.EndArea();
        }

        // GUIStyles must be created inside OnGUI (GUI.skin is only valid there),
        // but only once.
        void EnsureStyles()
        {
            if (_stylesReady)
                return;

            _title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            _warn = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, fontStyle = FontStyle.Bold };
            _warn.normal.textColor = new Color(1f, 0.35f, 0.3f);
            _field = new GUIStyle(GUI.skin.textField) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold };
            _bigButton = new GUIStyle(GUI.skin.button) { fontSize = 30, fontStyle = FontStyle.Bold };
            _stylesReady = true;
        }
    }
}
