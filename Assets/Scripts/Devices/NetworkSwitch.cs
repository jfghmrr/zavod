using UnityEngine;
using TelecomDigitalTwin.Monitoring;

namespace TelecomDigitalTwin.Devices
{
    public class NetworkSwitch : NetworkDevice
    {
        [Header("Switch Specific")]
        public int portCount = 24;
        public int activePortCount = 0;
        public bool isDistribution = false;
        public float macTableUtilization = 0f;

        private float baseLoad = 0f;

        protected override void Awake()
        {
            base.Awake();
            deviceType = isDistribution ? NetworkDeviceType.DistributionSwitch : NetworkDeviceType.AccessSwitch;
            maxBandwidthMbps = isDistribution ? 40000f : 1000f;
            portCount = isDistribution ? 48 : 24;
            baseLoad = Random.Range(15f, 55f);
            activePortCount = Random.Range(portCount / 2, portCount);
            if (string.IsNullOrEmpty(ipAddress)) ipAddress = isDistribution
                ? $"10.1.{Random.Range(0, 5)}.1"
                : $"10.1.{Random.Range(10, 20)}.{Random.Range(1, 10)}";
        }

        protected override void SimulateMetrics()
        {
            var rmp = RealMetricsProvider.Instance;
            if (rmp != null && rmp.HasRealData)
            {
                bandwidthUtilization = Mathf.Clamp(rmp.GetBandwidthForDevice(this), 1f, 99f);
                cpuLoad = Mathf.Clamp(rmp.GetCpuForDevice(this), 5f, 80f);
                temperature = Mathf.Clamp(rmp.GetTemperatureForDevice(this), 35f, 75f);
            }
            else
            {
                SimulateMetricsLocal();
            }

            // Производные метрики (всегда)
            currentBandwidthMbps = maxBandwidthMbps * bandwidthUtilization / 100f;
            ramLoad = Mathf.Clamp(30f + activePortCount * 0.5f + Random.Range(-5f, 5f), 20f, 80f);
            latencyMs = Mathf.Clamp(0.5f + bandwidthUtilization * 0.02f, 0.1f, 10f);
            packetLossPercent = bandwidthUtilization > 90f ? Random.Range(0.01f, 1f) : 0f;
            macTableUtilization = Mathf.Clamp(activePortCount * 8f / 8000f * 100f, 1f, 90f);
        }

        private void SimulateMetricsLocal()
        {
            float noise = Mathf.Sin(Time.time * 0.25f + baseLoad * 0.1f) * 12f + Random.Range(-5f, 5f);
            bandwidthUtilization = Mathf.Clamp(baseLoad + noise, 3f, 99f);
            cpuLoad = Mathf.Clamp(20f + bandwidthUtilization * 0.3f + Random.Range(-5f, 5f), 5f, 80f);
            temperature = Mathf.Clamp(38f + bandwidthUtilization * 0.25f + Random.Range(-2f, 2f), 35f, 75f);
        }

        // Коммутатор теперь плоский (scale.y = 0.06-0.08): light выше верхней грани
        protected override Vector3 GetStatusLightLocalPosition() => new Vector3(0.4f, 2.5f, 0.4f);
    }
}
