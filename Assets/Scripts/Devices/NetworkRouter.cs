using UnityEngine;
using TelecomDigitalTwin.Monitoring;

namespace TelecomDigitalTwin.Devices
{
    public class NetworkRouter : NetworkDevice
    {
        [Header("Router Specific")]
        public int routingTableSize = 50000;
        public float routingUpdatesPerSec = 0f;
        public bool isBorderGateway = false;

        private float baseLoad = 0f;

        protected override void Awake()
        {
            base.Awake();
            deviceType = isBorderGateway ? NetworkDeviceType.CoreRouter : NetworkDeviceType.CoreRouter;
            maxBandwidthMbps = isBorderGateway ? 10000f : 1000f;
            baseLoad = Random.Range(20f, 50f);
            if (string.IsNullOrEmpty(ipAddress)) ipAddress = $"10.0.0.{Random.Range(1, 5)}";
        }

        protected override void SimulateMetrics()
        {
            var rmp = RealMetricsProvider.Instance;
            if (rmp != null && rmp.HasRealData)
            {
                bandwidthUtilization = Mathf.Clamp(rmp.GetBandwidthForDevice(this), 5f, 99f);
                cpuLoad = Mathf.Clamp(rmp.GetCpuForDevice(this), 5f, 99f);
                temperature = Mathf.Clamp(rmp.GetTemperatureForDevice(this), 40f, 85f);
            }
            else
            {
                SimulateMetricsLocal();
            }

            // Производные
            currentBandwidthMbps = maxBandwidthMbps * bandwidthUtilization / 100f;
            ramLoad = Mathf.Clamp(40f + Random.Range(-5f, 10f), 30f, 90f);
            latencyMs = Mathf.Clamp(2f + bandwidthUtilization * 0.05f + Random.Range(0f, 2f), 1f, 50f);
            packetLossPercent = bandwidthUtilization > 85f ? Random.Range(0.1f, 2f) : 0f;
            routingUpdatesPerSec = Random.Range(100f, 1000f);
        }

        private void SimulateMetricsLocal()
        {
            float noise = Mathf.Sin(Time.time * 0.3f) * 10f + Random.Range(-5f, 5f);
            bandwidthUtilization = Mathf.Clamp(baseLoad + noise, 5f, 99f);
            cpuLoad = Mathf.Clamp(bandwidthUtilization * 0.7f + Random.Range(-5f, 5f), 5f, 99f);
            temperature = Mathf.Clamp(45f + bandwidthUtilization * 0.3f + Random.Range(-3f, 3f), 40f, 85f);
        }

        // Маршрутизатор 2U (scale.y = 0.18): light выше верхней грани
        protected override Vector3 GetStatusLightLocalPosition() => new Vector3(0.4f, 1.5f, 0.4f);
    }
}
