using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TelecomDigitalTwin;

namespace TelecomDigitalTwin.Devices
{
    public enum NetworkDeviceType
    {
        Server,
        CoreRouter,
        DistributionSwitch,
        AccessSwitch,
        AccessPoint,
        Firewall,
        LoadBalancer
    }

    public enum NetworkDeviceState
    {
        Normal,
        Warning,
        Critical,
        Maintenance
    }

    [RequireComponent(typeof(MeshRenderer))]
    public abstract class NetworkDevice : MonoBehaviour
    {
        [Header("Device Identity")]
        public string deviceId;
        public string deviceName;
        public NetworkDeviceType deviceType;
        public string location;
        public string ipAddress;

        [Header("Network State")]
        public NetworkDeviceState state = NetworkDeviceState.Normal;

        [Header("Network Metrics")]
        [Range(0f, 100f)] public float bandwidthUtilization = 0f;
        public float maxBandwidthMbps = 1000f;
        public float currentBandwidthMbps = 0f;
        public float latencyMs = 1f;
        public float packetLossPercent = 0f;
        public float uptimeHours = 0f;
        public float cpuLoad = 0f;
        public float ramLoad = 0f;
        public float temperature = 35f;

        [Header("Connections")]
        public List<NetworkDevice> connectedDevices = new List<NetworkDevice>();

        [Header("Visual Materials")]
        public Material normalMaterial;
        public Material warningMaterial;
        public Material criticalMaterial;
        public Material maintenanceMaterial;

        protected MeshRenderer meshRenderer;
        private GameObject statusLight;
        private bool pulseActive = false;
        private Coroutine pulseCoroutine;

        // Когда сценарий или симулятор вручную выставляют state через ForceSetState,
        // мы блокируем автоматический пересчёт состояния в UpdateState() до этого
        // момента, иначе следующий тик SimulateMetrics() (каждые 2 сек) перетрёт
        // выставленные Warning/Critical обратно в Normal.
        private float manualOverrideUntil = 0f;

        // Static registry
        public static readonly List<NetworkDevice> AllDevices = new List<NetworkDevice>();

        // Events
        public static event System.Action<NetworkDevice> OnAnyDeviceClicked;
        public event System.Action<NetworkDevice, NetworkDeviceState, NetworkDeviceState> OnStateChanged;

        protected virtual void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            if (string.IsNullOrEmpty(deviceId))
                deviceId = System.Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();
            AllDevices.Add(this);
        }

        protected virtual void Start()
        {
            uptimeHours = Random.Range(100f, 8760f);
            CreateStatusLight();
            UpdateVisuals();
            StartCoroutine(MetricsUpdateLoop());
            StartCoroutine(UptimeLoop());
        }

        protected virtual void OnDestroy()
        {
            AllDevices.Remove(this);
        }

        private IEnumerator UptimeLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(60f);
                if (state != NetworkDeviceState.Critical)
                    uptimeHours += 1f / 60f;
            }
        }

        private IEnumerator MetricsUpdateLoop()
        {
            yield return new WaitForSeconds(Random.Range(0f, 2f)); // stagger updates
            while (true)
            {
                SimulateMetrics();
                UpdateState();
                UpdateVisuals();
                yield return new WaitForSeconds(2f);
            }
        }

        protected abstract void SimulateMetrics();

        private void UpdateState()
        {
            if (state == NetworkDeviceState.Maintenance) return;

            // Пока действует ручной override (сценарий, демо-симулятор) — не пересчитываем
            // состояние по метрикам, иначе Warning тут же откатится в Normal.
            if (Time.time < manualOverrideUntil) return;

            NetworkDeviceState newState;
            if (bandwidthUtilization > 90f || cpuLoad > 90f || temperature > 80f || packetLossPercent > 5f)
                newState = NetworkDeviceState.Critical;
            else if (bandwidthUtilization > 70f || cpuLoad > 70f || temperature > 65f || packetLossPercent > 1f)
                newState = NetworkDeviceState.Warning;
            else
                newState = NetworkDeviceState.Normal;

            if (newState != state)
            {
                var oldState = state;
                state = newState;
                OnStateChanged?.Invoke(this, oldState, state);
                TelecomAlertSystem.Instance?.RaiseAlert(this, oldState, newState);
            }
        }

        public void ForceSetState(NetworkDeviceState newState)
        {
            var old = state;
            state = newState;
            if (newState == NetworkDeviceState.Critical)
            {
                bandwidthUtilization = Random.Range(92f, 100f);
                cpuLoad = Random.Range(90f, 100f);
                packetLossPercent = Random.Range(5f, 20f);
                latencyMs = Random.Range(200f, 1000f);
                temperature = Random.Range(75f, 90f);
            }
            else if (newState == NetworkDeviceState.Warning)
            {
                // Выставляем метрики в Warning-диапазон (пороги UpdateState():
                // bw>70, cpu>70, temp>65, pktloss>1). Иначе SimulateMetrics
                // через 2 сек пересчитает их в Normal и UpdateState уронит state.
                bandwidthUtilization = Random.Range(75f, 88f);
                cpuLoad = Random.Range(72f, 85f);
                packetLossPercent = Random.Range(1.2f, 3f);
                latencyMs = Random.Range(40f, 120f);
                temperature = Random.Range(68f, 78f);
            }
            else if (newState == NetworkDeviceState.Normal)
            {
                bandwidthUtilization = Random.Range(10f, 40f);
                cpuLoad = Random.Range(10f, 40f);
                packetLossPercent = 0f;
                latencyMs = Random.Range(1f, 5f);
                temperature = Random.Range(35f, 50f);
            }
            // Подавляем автоматический пересчёт state на 60 секунд: этого хватает
            // на любой демо-сценарий и на оператора, который захочет рассмотреть
            // последствия. Без этого следующий тик SimulateMetrics (каждые 2 сек)
            // через UpdateState сбрасывал бы Warning/Critical обратно в Normal,
            // потому что NetworkSwitch.SimulateMetricsLocal перевычисляет bw по
            // собственной модели и игнорирует значения, проставленные ForceSetState.
            // Сбросить override можно повторным вызовом ForceSetState(Normal)
            // (например, через NetworkSimulator.RecoverAll / Scenario5).
            manualOverrideUntil = Time.time + 60f;
            OnStateChanged?.Invoke(this, old, newState);
            TelecomAlertSystem.Instance?.RaiseAlert(this, old, newState);
            UpdateVisuals();
        }

        protected void UpdateVisuals()
        {
            if (meshRenderer == null) return;

            Material mat = state switch
            {
                NetworkDeviceState.Normal => normalMaterial,
                NetworkDeviceState.Warning => warningMaterial,
                NetworkDeviceState.Critical => criticalMaterial,
                NetworkDeviceState.Maintenance => maintenanceMaterial,
                _ => normalMaterial
            };

            if (mat != null)
                meshRenderer.material = mat;

            UpdateStatusLight();
        }

        private void CreateStatusLight()
        {
            statusLight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            statusLight.name = "StatusLight";
            statusLight.transform.SetParent(transform);
            statusLight.transform.localScale = Vector3.one * 0.12f;
            statusLight.transform.localPosition = GetStatusLightLocalPosition();

            var col = statusLight.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }

        protected virtual Vector3 GetStatusLightLocalPosition() => new Vector3(0.35f, 0.6f, 0.35f);

        private void UpdateStatusLight()
        {
            if (statusLight == null) return;

            Color lightColor = state switch
            {
                NetworkDeviceState.Normal => new Color(0f, 1f, 0.4f),
                NetworkDeviceState.Warning => new Color(1f, 0.6f, 0f),
                NetworkDeviceState.Critical => Color.red,
                NetworkDeviceState.Maintenance => new Color(0.3f, 0.6f, 1f),
                _ => Color.green
            };

            var renderer = statusLight.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var mat = new Material(sh);
                mat.color = lightColor;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", lightColor * 3f);
                renderer.material = mat;
            }

            if (state == NetworkDeviceState.Critical && !pulseActive)
            {
                pulseActive = true;
                if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
                pulseCoroutine = StartCoroutine(PulseLight());
            }
            else if (state != NetworkDeviceState.Critical && pulseActive)
            {
                pulseActive = false;
                if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
                statusLight.SetActive(true);
            }
        }

        private IEnumerator PulseLight()
        {
            while (pulseActive)
            {
                statusLight.SetActive(!statusLight.activeSelf);
                yield return new WaitForSeconds(0.4f);
            }
            statusLight.SetActive(true);
        }

        // OnMouseDown() не работает с New Input System (activeInputHandler=1).
        // Клик обрабатывается через рейкаст в CameraController.HandleDeviceClick().

        /// <summary>
        /// Вызывается из CameraController после рейкаста — не вызывайте напрямую.
        /// </summary>
        public static void TriggerClick(NetworkDevice device)
        {
            OnAnyDeviceClicked?.Invoke(device);
        }

        public string GetDetailedInfo()
        {
            return
                $"<b><size=16>{deviceName}</size></b>\n" +
                $"ID: <color=#AADDFF>{deviceId}</color>  IP: <color=#AADDFF>{ipAddress}</color>\n" +
                $"Тип: {GetDeviceTypeName()}\n" +
                $"Расположение: {location}\n" +
                $"Статус: {GetStateLabel()}\n\n" +
                $"<b>Сеть:</b>\n" +
                $"  Нагрузка: {GetBar(bandwidthUtilization)} {bandwidthUtilization:F1}%\n" +
                $"  Пропускная способность: {currentBandwidthMbps:F0}/{maxBandwidthMbps:F0} Мбит/с\n" +
                $"  Задержка: {latencyMs:F1} мс\n" +
                $"  Потери пакетов: {packetLossPercent:F2}%\n\n" +
                $"<b>Система:</b>\n" +
                $"  CPU: {GetBar(cpuLoad)} {cpuLoad:F1}%\n" +
                $"  ОЗУ: {GetBar(ramLoad)} {ramLoad:F1}%\n" +
                $"  Температура: {temperature:F1}°C\n" +
                $"  Аптайм: {uptimeHours:F0} ч ({uptimeHours / 720f:F1} мес)";
        }

        private string GetBar(float pct)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(pct / 10f), 0, 10);
            string col = pct > 80 ? "#FF4444" : pct > 60 ? "#FFAA00" : "#00FF88";
            return $"<color={col}>[{"▓".PadRight(n, '▓')}{new string('░', 10 - n)}]</color>";
        }

        public string GetDeviceTypeName() => deviceType switch
        {
            NetworkDeviceType.Server => "Сервер",
            NetworkDeviceType.CoreRouter => "Маршрутизатор (ядро)",
            NetworkDeviceType.DistributionSwitch => "Коммутатор распределения",
            NetworkDeviceType.AccessSwitch => "Коммутатор доступа",
            NetworkDeviceType.AccessPoint => "Точка доступа (WiFi)",
            NetworkDeviceType.Firewall => "Межсетевой экран",
            NetworkDeviceType.LoadBalancer => "Балансировщик нагрузки",
            _ => "Сетевое устройство"
        };

        public string GetStateLabel() => state switch
        {
            NetworkDeviceState.Normal => "<color=#00FF88><b>НОРМА</b></color>",
            NetworkDeviceState.Warning => "<color=#FFAA00><b>ПРЕДУПРЕЖДЕНИЕ</b></color>",
            NetworkDeviceState.Critical => "<color=#FF4444><b>КРИТИЧЕСКОЕ</b></color>",
            NetworkDeviceState.Maintenance => "<color=#88AAFF><b>ОБСЛУЖИВАНИЕ</b></color>",
            _ => "Неизвестно"
        };

        public Color GetStateColor() => state switch
        {
            NetworkDeviceState.Normal => new Color(0f, 1f, 0.4f),
            NetworkDeviceState.Warning => new Color(1f, 0.6f, 0f),
            NetworkDeviceState.Critical => Color.red,
            NetworkDeviceState.Maintenance => new Color(0.3f, 0.6f, 1f),
            _ => Color.white
        };
    }
}
