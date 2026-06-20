using UnityEngine;
using TelecomDigitalTwin.Monitoring;

namespace TelecomDigitalTwin.Devices
{
    public class NetworkServer : NetworkDevice
    {
        [Header("Server Specific")]
        public string serverRole = "Application Server";
        public int cpuCores = 16;
        public float ramTotalGB = 64f;
        public float storageTotalTB = 2f;
        public float storageUsedPercent = 0f;
        public float requestsPerSecond = 0f;

        private float baseLoad = 0f;
        private float baseCpu = 0f;

        protected override void Awake()
        {
            base.Awake();
            deviceType = NetworkDeviceType.Server;
            maxBandwidthMbps = 10000f;
            baseLoad = Random.Range(20f, 60f);
            baseCpu = Random.Range(30f, 70f);
            storageUsedPercent = Random.Range(30f, 80f);
            if (string.IsNullOrEmpty(ipAddress)) ipAddress = $"10.10.1.{Random.Range(10, 50)}";
        }

        protected override void SimulateMetrics()
        {
            var rmp = RealMetricsProvider.Instance;
            if (rmp != null && rmp.HasRealData)
            {
                cpuLoad = Mathf.Clamp(rmp.GetCpuForDevice(this), 5f, 99f);
                temperature = Mathf.Clamp(rmp.GetTemperatureForDevice(this), 35f, 90f);
                bandwidthUtilization = Mathf.Clamp(rmp.GetBandwidthForDevice(this), 5f, 99f);
                // RAM: коррелирует с реальным потреблением памяти Unity-процессом
                float memPercent = Mathf.Clamp(rmp.ProcessMemoryMB / (ramTotalGB * 1024f) * 100f, 20f, 95f);
                ramLoad = Mathf.Clamp(memPercent + Random.Range(-5f, 5f), 20f, 95f);
            }
            else
            {
                SimulateMetricsLocal();
            }

            // Производные метрики
            currentBandwidthMbps = maxBandwidthMbps * bandwidthUtilization / 100f;
            latencyMs = Mathf.Clamp(5f + cpuLoad * 0.3f, 1f, 200f);
            packetLossPercent = cpuLoad > 90f ? Random.Range(0.5f, 3f) : 0f;
            requestsPerSecond = Mathf.Clamp(cpuLoad * 100f + Random.Range(-500f, 500f), 0f, 15000f);
        }

        private void SimulateMetricsLocal()
        {
            float timeVar = Mathf.Sin(Time.time * 0.2f + baseLoad) * 15f;
            cpuLoad = Mathf.Clamp(baseCpu + timeVar + Random.Range(-5f, 5f), 5f, 99f);
            ramLoad = Mathf.Clamp(baseLoad + 10f + Random.Range(-5f, 5f), 20f, 95f);
            bandwidthUtilization = Mathf.Clamp(cpuLoad * 0.5f + Random.Range(-10f, 10f), 5f, 99f);
            temperature = Mathf.Clamp(40f + cpuLoad * 0.4f + ramLoad * 0.1f + Random.Range(-3f, 3f), 35f, 90f);
        }

        // Сервер теперь 1U-плоский (scale.y = 0.12): light выше верхней грани
        protected override Vector3 GetStatusLightLocalPosition() => new Vector3(0.4f, 1.5f, 0.4f);
    }
}
