using UnityEngine;

namespace TelecomDigitalTwin.Devices
{
    public class WirelessAccessPoint : NetworkDevice
    {
        [Header("AP Specific")]
        public string ssid = "Factory-WiFi";
        public int connectedClients = 0;
        public int maxClients = 50;
        public float signalStrengthDbm = -60f;
        public string wifiStandard = "802.11ax";

        private float baseLoad = 0f;

        protected override void Awake()
        {
            base.Awake();
            deviceType = NetworkDeviceType.AccessPoint;
            maxBandwidthMbps = 600f;
            baseLoad = Random.Range(10f, 45f);
            connectedClients = Random.Range(5, maxClients);
            if (string.IsNullOrEmpty(ipAddress)) ipAddress = $"10.2.0.{Random.Range(1, 30)}";
        }

        protected override void SimulateMetrics()
        {
            float clientFactor = (float)connectedClients / maxClients;
            float noise = Mathf.Sin(Time.time * 0.4f) * 8f + Random.Range(-5f, 5f);
            bandwidthUtilization = Mathf.Clamp(baseLoad + clientFactor * 40f + noise, 3f, 99f);
            currentBandwidthMbps = maxBandwidthMbps * bandwidthUtilization / 100f;
            cpuLoad = Mathf.Clamp(15f + clientFactor * 50f + Random.Range(-3f, 3f), 5f, 90f);
            ramLoad = Mathf.Clamp(30f + clientFactor * 30f + Random.Range(-3f, 3f), 20f, 80f);
            latencyMs = Mathf.Clamp(5f + clientFactor * 20f + Random.Range(0f, 5f), 3f, 50f);
            packetLossPercent = bandwidthUtilization > 85f ? Random.Range(0.1f, 2f) : 0f;
            temperature = Mathf.Clamp(35f + cpuLoad * 0.2f + Random.Range(-2f, 2f), 30f, 65f);
            signalStrengthDbm = Mathf.Clamp(-55f - clientFactor * 10f + Random.Range(-5f, 5f), -80f, -30f);

            // Occasionally change connected clients
            if (Random.value < 0.1f)
                connectedClients = Mathf.Clamp(connectedClients + Random.Range(-3, 3), 0, maxClients);
        }

        protected override Vector3 GetStatusLightLocalPosition() => new Vector3(0f, 0.35f, 0f);
    }
}
