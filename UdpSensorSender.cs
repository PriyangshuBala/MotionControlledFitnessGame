using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using LaserFit.Networking;

namespace LaserFitController
{
    /// <summary>
    /// WHY THIS EXISTS: the phone's half of the network link. Sixty times a
    /// second it snapshots the sensors into a SensorPacket and fires it at the
    /// PC's IP over UDP. Fire-and-forget: no connection, no retries, no waiting.
    /// A lost packet costs nothing because a fresher one leaves 16 ms later.
    ///
    /// The RECENTER button doesn't recenter anything here — it just raises a
    /// flag bit on the next quarter-second of packets. The PC decides what
    /// recentering means. Keeping the phone "dumb" means controller updates are
    /// never required when game logic changes.
    /// </summary>
    public class UdpSensorSender : MonoBehaviour
    {
        public const int DefaultPort = 5555;
        const float SendInterval = 1f / 60f;
        const float RecenterHoldSeconds = 0.25f;

        SensorReader _sensors;
        UdpClient _client;
        IPEndPoint _target;
        uint _sequence;
        float _accumulator;
        float _recenterUntil = -1f;
        int _sentThisWindow;
        float _windowStart;

        public bool IsRunning => _client != null;
        public string TargetLabel => _target != null ? _target.ToString() : "";
        public int PacketsPerSecond { get; private set; }

        public void Init(SensorReader sensors) => _sensors = sensors;

        public bool Connect(string ip, int port, out string error)
        {
            error = null;
            if (!IPAddress.TryParse((ip ?? "").Trim(), out var address))
            {
                error = "That doesn't look like a valid IP address (example: 192.168.1.42).";
                return false;
            }

            try
            {
                Disconnect();
                _client = new UdpClient();
                _target = new IPEndPoint(address, port);
                _sequence = 0;
                _sentThisWindow = 0;
                _windowStart = Time.unscaledTime;
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }

        public void Disconnect()
        {
            _client?.Close();
            _client = null;
        }

        public void RequestRecenter() => _recenterUntil = Time.unscaledTime + RecenterHoldSeconds;

        void Update()
        {
            if (_client == null || _sensors == null)
                return;

            _accumulator += Time.unscaledDeltaTime;
            if (_accumulator < SendInterval)
                return;
            _accumulator = 0f;

            Quaternion q = _sensors.Attitude;
            Vector3 a = _sensors.Acceleration;

            var packet = new SensorPacket
            {
                Flags = (byte)(Time.unscaledTime < _recenterUntil ? SensorPacket.FlagRecenter : 0),
                Sequence = ++_sequence,
                Qx = q.x, Qy = q.y, Qz = q.z, Qw = q.w,
                Ax = a.x, Ay = a.y, Az = a.z
            };

            try
            {
                byte[] bytes = packet.ToBytes();
                _client.Send(bytes, bytes.Length, _target);

                _sentThisWindow++;
                if (Time.unscaledTime - _windowStart >= 1f)
                {
                    PacketsPerSecond = _sentThisWindow;
                    _sentThisWindow = 0;
                    _windowStart = Time.unscaledTime;
                }
            }
            catch (SocketException)
            {
                // Transient Wi-Fi hiccup; the next tick simply tries again.
            }
        }

        void OnDestroy() => Disconnect();
    }
}
