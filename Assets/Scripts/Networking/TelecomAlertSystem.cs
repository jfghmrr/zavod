using UnityEngine;
using System.Collections.Generic;
using TelecomDigitalTwin.Devices;

namespace TelecomDigitalTwin
{
    public class AlertEntry
    {
        public string message;
        public float timestamp;
        public NetworkDeviceState severity;
        public string deviceName;

        public AlertEntry(string msg, float time, NetworkDeviceState sev, string devName)
        {
            message = msg;
            timestamp = time;
            severity = sev;
            deviceName = devName;
        }
    }

    public class TelecomAlertSystem : MonoBehaviour
    {
        public static TelecomAlertSystem Instance { get; private set; }

        [Header("Settings")]
        public int maxAlerts = 100;

        private readonly List<AlertEntry> alerts = new List<AlertEntry>();

        public event System.Action<AlertEntry> OnAlertAdded;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void RaiseAlert(NetworkDevice device, NetworkDeviceState oldState, NetworkDeviceState newState)
        {
            if (newState == oldState) return;

            string stateStr = newState switch
            {
                NetworkDeviceState.Critical => "КРИТИЧЕСКОЕ СОСТОЯНИЕ",
                NetworkDeviceState.Warning => "Предупреждение",
                NetworkDeviceState.Normal => "Восстановлено",
                NetworkDeviceState.Maintenance => "Переведено на обслуживание",
                _ => "Изменение состояния"
            };

            string msg = $"[{System.DateTime.Now:HH:mm:ss}] {device.deviceName}: {stateStr}";
            var entry = new AlertEntry(msg, Time.time, newState, device.deviceName);

            alerts.Insert(0, entry);
            if (alerts.Count > maxAlerts)
                alerts.RemoveAt(alerts.Count - 1);

            OnAlertAdded?.Invoke(entry);
        }

        public void AddManualAlert(string message, NetworkDeviceState severity = NetworkDeviceState.Warning)
        {
            var entry = new AlertEntry($"[{System.DateTime.Now:HH:mm:ss}] {message}", Time.time, severity, "Система");
            alerts.Insert(0, entry);
            if (alerts.Count > maxAlerts)
                alerts.RemoveAt(alerts.Count - 1);
            OnAlertAdded?.Invoke(entry);
        }

        public List<AlertEntry> GetAlerts() => alerts;

        public int GetCriticalCount() => alerts.FindAll(a => a.severity == NetworkDeviceState.Critical).Count;
    }
}
