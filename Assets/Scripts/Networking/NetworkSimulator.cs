using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TelecomDigitalTwin.Devices;

namespace TelecomDigitalTwin
{
    /// <summary>
    /// Центральный симулятор сети. Управляет глобальной нагрузкой,
    /// инжектирует аварии и восстанавливает устройства.
    /// </summary>
    public class NetworkSimulator : MonoBehaviour
    {
        public static NetworkSimulator Instance { get; private set; }

        [Header("Simulation Settings")]
        public bool enableAutoFailures = true;
        [Range(0f, 1f)] public float failureProbability = 0.05f;
        public float failureCheckInterval = 30f;
        public float autoRecoveryTime = 20f;

        [Header("Load Wave")]
        public bool enableLoadWave = true;
        public float loadWaveAmplitude = 20f;
        public float loadWavePeriod = 60f;

        // Global load multiplier (0-2), controlled by wave + events
        [HideInInspector] public float globalLoadMultiplier = 1f;

        private List<NetworkDevice> failedDevices = new List<NetworkDevice>();
        private Coroutine failureLoop;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            if (enableAutoFailures)
                failureLoop = StartCoroutine(AutoFailureLoop());
            StartCoroutine(LoadWaveLoop());
        }

        private IEnumerator LoadWaveLoop()
        {
            while (true)
            {
                if (enableLoadWave)
                {
                    float wave = Mathf.Sin(Time.time / loadWavePeriod * Mathf.PI * 2f);
                    globalLoadMultiplier = 1f + wave * (loadWaveAmplitude / 100f);
                }
                yield return new WaitForSeconds(1f);
            }
        }

        private IEnumerator AutoFailureLoop()
        {
            yield return new WaitForSeconds(10f); // initial delay
            while (enableAutoFailures)
            {
                yield return new WaitForSeconds(failureCheckInterval);
                if (Random.value < failureProbability)
                {
                    var devices = NetworkDevice.AllDevices;
                    if (devices.Count > 0)
                    {
                        var victim = devices[Random.Range(0, devices.Count)];
                        if (victim.state != NetworkDeviceState.Critical &&
                            victim.state != NetworkDeviceState.Maintenance)
                        {
                            SimulateFailure(victim);
                        }
                    }
                }
            }
        }

        /// <summary>Симулировать аварию конкретного устройства</summary>
        public void SimulateFailure(NetworkDevice device)
        {
            if (device == null) return;
            device.ForceSetState(NetworkDeviceState.Critical);
            failedDevices.Add(device);
            TelecomAlertSystem.Instance?.AddManualAlert(
                $"АВАРИЯ: {device.deviceName} - потеря связи / перегрузка!",
                NetworkDeviceState.Critical);

            // Schedule auto-recovery
            StartCoroutine(AutoRecover(device, autoRecoveryTime));
        }

        /// <summary>Симулировать перегрузку сети (несколько устройств одновременно)</summary>
        public void SimulateNetworkOverload(float durationSeconds = 30f)
        {
            StartCoroutine(OverloadSequence(durationSeconds));
        }

        private IEnumerator OverloadSequence(float duration)
        {
            TelecomAlertSystem.Instance?.AddManualAlert(
                "ВНИМАНИЕ: Обнаружена перегрузка сети!", NetworkDeviceState.Warning);

            var devices = new List<NetworkDevice>(NetworkDevice.AllDevices);
            var affected = new List<NetworkDevice>();

            // Overload 30-50% of devices
            int count = Mathf.Max(1, devices.Count / 3);
            for (int i = 0; i < count && i < devices.Count; i++)
            {
                var d = devices[Random.Range(0, devices.Count)];
                if (!affected.Contains(d))
                {
                    d.ForceSetState(NetworkDeviceState.Warning);
                    affected.Add(d);
                }
            }

            yield return new WaitForSeconds(duration);

            // Recover
            foreach (var d in affected)
            {
                if (d != null && d.state == NetworkDeviceState.Warning)
                    d.ForceSetState(NetworkDeviceState.Normal);
            }
            TelecomAlertSystem.Instance?.AddManualAlert(
                "Перегрузка сети устранена. Система стабилизирована.", NetworkDeviceState.Normal);
        }

        private IEnumerator AutoRecover(NetworkDevice device, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (device != null && device.state == NetworkDeviceState.Critical)
            {
                RecoverDevice(device);
            }
        }

        /// <summary>Восстановить устройство</summary>
        public void RecoverDevice(NetworkDevice device)
        {
            if (device == null) return;
            device.ForceSetState(NetworkDeviceState.Normal);
            failedDevices.Remove(device);
            TelecomAlertSystem.Instance?.AddManualAlert(
                $"Восстановлено: {device.deviceName} - возобновлена нормальная работа",
                NetworkDeviceState.Normal);
        }

        /// <summary>Восстановить все аварийные устройства</summary>
        public void RecoverAll()
        {
            var toRecover = new List<NetworkDevice>(failedDevices);
            foreach (var d in toRecover)
                RecoverDevice(d);
            failedDevices.Clear();
        }

        public int GetFailedCount() => failedDevices.Count;
        public List<NetworkDevice> GetFailedDevices() => new List<NetworkDevice>(failedDevices);
    }
}
