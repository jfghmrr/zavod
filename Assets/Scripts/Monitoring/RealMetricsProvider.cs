using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Diagnostics;
using TelecomDigitalTwin.Devices;

namespace TelecomDigitalTwin.Monitoring
{
    /// <summary>
    /// Провайдер реальных сетевых метрик. Читает статистику сетевых адаптеров ОС
    /// через System.Net.NetworkInformation и загрузку CPU/RAM текущего процесса,
    /// затем распределяет данные по виртуальным устройствам цифрового двойника.
    ///
    /// При отсутствии реальных данных (нет трафика, платформа без поддержки)
    /// HasRealData = false — устройства используют собственный Fallback.
    /// </summary>
    public class RealMetricsProvider : MonoBehaviour
    {
        public static RealMetricsProvider Instance { get; private set; }

        // ─── Публичные метрики ────────────────────────────────────────────
        /// <summary>Суммарный входящий трафик по всем Ethernet-адаптерам, байт/с</summary>
        public float TotalNetworkBytesPerSecIn  { get; private set; }
        /// <summary>Суммарный исходящий трафик по всем Ethernet-адаптерам, байт/с</summary>
        public float TotalNetworkBytesPerSecOut { get; private set; }
        /// <summary>Загрузка Ethernet в % от 1 Гбит/с (125 МБ/с = 100%)</summary>
        public float EthernetUtilizationPct     { get; private set; }
        /// <summary>Загрузка Wi-Fi в % от 300 Мбит/с (37.5 МБ/с = 100%)</summary>
        public float WifiUtilizationPct         { get; private set; }
        /// <summary>Загрузка CPU текущего процесса Unity (0–100)</summary>
        public float ProcessCpuPct              { get; private set; }
        /// <summary>Потребление RAM текущим процессом Unity, МБ</summary>
        public float ProcessMemoryMB            { get; private set; }
        /// <summary>true, если реальные данные успешно получены</summary>
        public bool  HasRealData                { get; private set; }

        // ─── Внутреннее состояние ─────────────────────────────────────────
        private const float PollInterval   = 2f;
        private const float EthernetMaxBps = 125_000_000f; // 1 Гбит/с
        private const float WifiMaxBps     = 37_500_000f;  // 300 Мбит/с

        private readonly Dictionary<string, long> prevBytesSent = new Dictionary<string, long>();
        private readonly Dictionary<string, long> prevBytesRecv = new Dictionary<string, long>();
        private float prevPollTime = 0f;

        private Process unityProcess;
        private System.TimeSpan prevCpuTime;
        private float prevCpuPollTime = 0f;

        // ─── Жизненный цикл ───────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            try
            {
                unityProcess   = Process.GetCurrentProcess();
                prevCpuTime    = unityProcess.TotalProcessorTime;
                prevCpuPollTime = Time.realtimeSinceStartup;
            }
            catch { unityProcess = null; }

            // Первый снимок счётчиков
            SnapshotAdapters();
            prevPollTime = Time.realtimeSinceStartup;
        }

        private void Start()
        {
            StartCoroutine(PollLoop());
        }

        private IEnumerator PollLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(PollInterval);
                PollSystem();
            }
        }

        // ─── Опрос системы ────────────────────────────────────────────────

        private void PollSystem()
        {
            float dt = Time.realtimeSinceStartup - prevPollTime;
            if (dt < 0.1f) return;
            prevPollTime = Time.realtimeSinceStartup;

            float etherIn  = 0f, etherOut = 0f;
            float wifiIn   = 0f, wifiOut  = 0f;
            bool  gotData  = false;

            try
            {
                var interfaces = NetworkInterface.GetAllNetworkInterfaces();
                foreach (var ni in interfaces)
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    var stats = ni.GetIPv4Statistics();
                    long sent = stats.BytesSent;
                    long recv = stats.BytesReceived;

                    if (!prevBytesSent.TryGetValue(ni.Id, out long pSent)) pSent = sent;
                    if (!prevBytesRecv.TryGetValue(ni.Id, out long pRecv)) pRecv = recv;

                    float outBps = (sent - pSent) / dt;
                    float inBps  = (recv - pRecv) / dt;

                    prevBytesSent[ni.Id] = sent;
                    prevBytesRecv[ni.Id] = recv;

                    bool isWifi = ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;

                    if (isWifi)
                    {
                        wifiIn  += inBps;
                        wifiOut += outBps;
                    }
                    else
                    {
                        etherIn  += inBps;
                        etherOut += outBps;
                    }

                    gotData = true;
                }
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning($"[RealMetricsProvider] Ошибка чтения сетевых интерфейсов: {e.Message}");
            }

            if (gotData)
            {
                TotalNetworkBytesPerSecIn  = etherIn;
                TotalNetworkBytesPerSecOut = etherOut;
                // Берём максимум In/Out для определения утилизации линка
                EthernetUtilizationPct = Mathf.Clamp(
                    Mathf.Max(etherIn, etherOut) / EthernetMaxBps * 100f, 0f, 99f);
                WifiUtilizationPct = Mathf.Clamp(
                    Mathf.Max(wifiIn, wifiOut) / WifiMaxBps * 100f, 0f, 99f);
            }

            PollCpu();

            // Считаем данные реальными, если хотя бы что-то получили
            HasRealData = gotData;
        }

        private void PollCpu()
        {
            try
            {
                if (unityProcess == null) return;
                unityProcess.Refresh();

                float dt = Time.realtimeSinceStartup - prevCpuPollTime;
                if (dt < PollInterval * 0.5f) return;

                System.TimeSpan cpu = unityProcess.TotalProcessorTime;
                double cpuDelta = (cpu - prevCpuTime).TotalSeconds;
                prevCpuTime     = cpu;
                prevCpuPollTime = Time.realtimeSinceStartup;

                int cores = System.Environment.ProcessorCount;
                ProcessCpuPct  = Mathf.Clamp((float)(cpuDelta / (dt * cores) * 100.0), 0f, 99f);
                ProcessMemoryMB = unityProcess.WorkingSet64 / (1024f * 1024f);
            }
            catch { /* Нет прав или платформа не поддерживает */ }
        }

        private void SnapshotAdapters()
        {
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    var stats = ni.GetIPv4Statistics();
                    prevBytesSent[ni.Id] = stats.BytesSent;
                    prevBytesRecv[ni.Id] = stats.BytesReceived;
                }
            }
            catch { }
        }

        // ─── Маппинг данных на виртуальные устройства ────────────────────

        /// <summary>
        /// Возвращает значение полосы пропускания (0–99) для конкретного устройства.
        /// Корелирует с реальным трафиком адаптеров + индивидуальный шум.
        /// </summary>
        public float GetBandwidthForDevice(NetworkDevice device)
        {
            float noise = GetDeviceNoise(device, 0.1f);
            float base_util;

            switch (device.deviceType)
            {
                case NetworkDeviceType.CoreRouter:
                    // Весь суммарный трафик
                    float totalBps = TotalNetworkBytesPerSecIn + TotalNetworkBytesPerSecOut;
                    base_util = Mathf.Clamp(totalBps / EthernetMaxBps * 100f, 5f, 95f);
                    break;

                case NetworkDeviceType.DistributionSwitch:
                    base_util = EthernetUtilizationPct * 0.85f;
                    break;

                case NetworkDeviceType.AccessSwitch:
                    // Каждый access switch — отдельный сегмент, чуть меньше distribution
                    base_util = EthernetUtilizationPct * 0.65f;
                    break;

                case NetworkDeviceType.AccessPoint:
                    base_util = WifiUtilizationPct * 0.9f;
                    break;

                case NetworkDeviceType.Server:
                    // Серверный трафик коррелирует с CPU процесса
                    base_util = Mathf.Clamp(ProcessCpuPct * 0.6f, 5f, 90f);
                    break;

                case NetworkDeviceType.Firewall:
                    base_util = EthernetUtilizationPct * 1.05f; // Чуть больше — обработка пакетов
                    break;

                case NetworkDeviceType.LoadBalancer:
                    base_util = Mathf.Clamp(ProcessCpuPct * 0.5f + EthernetUtilizationPct * 0.3f, 5f, 90f);
                    break;

                default:
                    base_util = EthernetUtilizationPct;
                    break;
            }

            return Mathf.Clamp(base_util + noise, 1f, 99f);
        }

        /// <summary>
        /// Возвращает CPU-загрузку (0–99) для конкретного устройства.
        /// </summary>
        public float GetCpuForDevice(NetworkDevice device)
        {
            float noise = GetDeviceNoise(device, 0.15f);

            switch (device.deviceType)
            {
                case NetworkDeviceType.Server:
                    return Mathf.Clamp(ProcessCpuPct + noise, 3f, 99f);
                case NetworkDeviceType.CoreRouter:
                    return Mathf.Clamp(GetBandwidthForDevice(device) * 0.7f + noise, 5f, 99f);
                case NetworkDeviceType.DistributionSwitch:
                    return Mathf.Clamp(EthernetUtilizationPct * 0.35f + noise, 5f, 80f);
                default:
                    return Mathf.Clamp(GetBandwidthForDevice(device) * 0.3f + noise, 5f, 70f);
            }
        }

        /// <summary>
        /// Возвращает температуру (°C) для устройства на основе CPU-нагрузки.
        /// </summary>
        public float GetTemperatureForDevice(NetworkDevice device)
        {
            float cpu  = GetCpuForDevice(device);
            float noise = GetDeviceNoise(device, 0.07f) * 5f;

            float base_temp = device.deviceType switch
            {
                NetworkDeviceType.Server        => 40f + cpu * 0.45f,
                NetworkDeviceType.CoreRouter    => 45f + cpu * 0.35f,
                NetworkDeviceType.DistributionSwitch => 38f + cpu * 0.3f,
                _                               => 35f + cpu * 0.25f
            };

            return Mathf.Clamp(base_temp + noise, 30f, 90f);
        }

        // ─── Вспомогательные ──────────────────────────────────────────────

        /// <summary>
        /// Детерминированный шум для каждого устройства (синусоида, уникальная по ID).
        /// amplitude 0..1 масштабирует размах шума.
        /// </summary>
        private float GetDeviceNoise(NetworkDevice device, float amplitude)
        {
            int hash = Mathf.Abs(device.deviceId.GetHashCode()) % 100;
            float phase = hash / 100f * Mathf.PI * 2f;
            return Mathf.Sin(Time.time * 0.12f + phase) * amplitude * 20f
                 + Random.Range(-amplitude * 5f, amplitude * 5f);
        }
    }
}
