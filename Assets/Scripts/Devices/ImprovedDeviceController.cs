using UnityEngine;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.ScriptableObjects;
using System;

namespace FactoryDigitalTwin.Devices
{
    /// <summary>
    /// Улучшенный контроллер устройства с привязкой к TelemetryBus
    /// Использует event-driven архитектуру
    /// </summary>
    public class ImprovedDeviceController : MonoBehaviour
    {
        [Header("Configuration")]
        public EquipmentConfig config;

        [Header("Visual Components")]
        public Renderer[] stateRenderers;
        public Light statusLight;
        public GameObject[] indicators;

        [Header("State")]
        public DeviceState currentState = DeviceState.Normal;
        public ProductionEquipment runtimeDevice;

        [Header("Thresholds")]
        [Range(0f, 100f)]
        public float warningThreshold = 70f;
        [Range(0f, 100f)]
        public float criticalThreshold = 90f;

        // Последние метрики
        private float lastCpu;
        private float lastMemory;
        private float lastTemperature;

        // Материалы для состояний
        private Material normalMaterial;
        private Material warningMaterial;
        private Material criticalMaterial;
        private Material offlineMaterial;

        // События
        public event Action<DeviceState> OnStateChanged;
        public event Action<TelemetryPoint> OnTelemetryReceived;

        void Awake()
        {
            InitializeMaterials();

            if (config != null)
            {
                runtimeDevice = config.CreateRuntimeEquipment();
                runtimeDevice.position = transform.position;
            }
            else
            {
                Debug.LogWarning($"{gameObject.name}: EquipmentConfig не назначен!");
            }
        }

        void Start()
        {
            // Подписываемся на телеметрию
            if (runtimeDevice != null)
            {
                TelemetryBus.Instance.Subscribe(runtimeDevice.equipmentId, OnTelemetry);
                Debug.Log($"Device {runtimeDevice.equipmentName} подписан на телеметрию (ID: {runtimeDevice.equipmentId})");
            }

            // Инициализируем визуалы
            UpdateVisuals();
        }

        void OnDestroy()
        {
            // Отписываемся
            if (runtimeDevice != null)
            {
                TelemetryBus.Instance.Unsubscribe(runtimeDevice.equipmentId, OnTelemetry);
            }
        }

        /// <summary>
        /// Callback при получении телеметрии
        /// </summary>
        private void OnTelemetry(TelemetryPoint tp)
        {
            if (tp == null) return;

            // Обновляем метрики
            lastCpu = tp.GetMetric("cpu", lastCpu);
            lastMemory = tp.GetMetric("memory", lastMemory);
            lastTemperature = tp.GetMetric("temperature", lastTemperature);

            // Обновляем runtime device
            if (runtimeDevice != null && runtimeDevice.metrics != null)
            {
                runtimeDevice.metrics.motorLoad = lastCpu;
                runtimeDevice.metrics.bufferFillLevel = lastMemory;
                runtimeDevice.metrics.operatingTemperature = lastTemperature;
                runtimeDevice.metrics.lastUpdate = tp.timestamp;

                // Обновляем статус на основе метрик
                runtimeDevice.UpdateStatus();
            }

            // Определяем новое состояние
            DeviceState newState = DetermineState();

            // Если состояние изменилось
            if (newState != currentState)
            {
                ChangeState(newState);
            }

            // Обновляем визуализацию
            UpdateVisuals();

            // Уведомляем подписчиков
            OnTelemetryReceived?.Invoke(tp);
        }

        /// <summary>
        /// Определить состояние на основе метрик
        /// </summary>
        private DeviceState DetermineState()
        {
            // Проверяем критические метрики
            if (lastCpu >= criticalThreshold ||
                lastMemory >= criticalThreshold ||
                lastTemperature >= 80f)
            {
                return DeviceState.Critical;
            }

            // Проверяем предупреждения
            if (lastCpu >= warningThreshold ||
                lastMemory >= warningThreshold ||
                lastTemperature >= 70f)
            {
                return DeviceState.Warning;
            }

            return DeviceState.Normal;
        }

        /// <summary>
        /// Изменить состояние устройства
        /// </summary>
        public void ChangeState(DeviceState newState)
        {
            DeviceState oldState = currentState;
            currentState = newState;

            Debug.Log($"Device {runtimeDevice?.equipmentName}: {oldState} → {newState}");

            // Обновляем в runtime device
            if (runtimeDevice != null)
            {
                runtimeDevice.status = StateToStatus(newState);
            }

            // Создаём alert при ухудшении
            if (newState == DeviceState.Critical && oldState != DeviceState.Critical)
            {
                AlertSystem.Instance.CreateAlert(
                    runtimeDevice.equipmentId,
                    runtimeDevice.equipmentName,
                    AlertPriority.Critical,
                    "Критическое состояние",
                    $"CPU: {lastCpu:F1}%, RAM: {lastMemory:F1}%, Temp: {lastTemperature:F1}°C"
                );
            }

            OnStateChanged?.Invoke(newState);
        }

        /// <summary>
        /// Обновить визуализацию
        /// </summary>
        private void UpdateVisuals()
        {
            // Обновляем материалы
            Material targetMaterial = GetMaterialForState(currentState);
            if (targetMaterial != null)
            {
                foreach (var renderer in stateRenderers)
                {
                    if (renderer != null)
                    {
                        renderer.material = targetMaterial;
                    }
                }
            }

            // Обновляем свет
            if (statusLight != null)
            {
                statusLight.color = GetColorForState(currentState);
                statusLight.intensity = currentState == DeviceState.Critical ? 2f : 1f;
            }
        }

        /// <summary>
        /// Инициализация материалов
        /// </summary>
        private void InitializeMaterials()
        {
            normalMaterial = CreateMaterial(Color.green);
            warningMaterial = CreateMaterial(Color.yellow);
            criticalMaterial = CreateMaterial(Color.red);
            offlineMaterial = CreateMaterial(Color.gray);
        }

        private Material CreateMaterial(Color color)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.SetFloat("_Metallic", 0.5f);
            mat.SetFloat("_Glossiness", 0.7f);
            return mat;
        }

        private Material GetMaterialForState(DeviceState state)
        {
            return state switch
            {
                DeviceState.Normal => normalMaterial,
                DeviceState.Warning => warningMaterial,
                DeviceState.Critical => criticalMaterial,
                DeviceState.Offline => offlineMaterial,
                DeviceState.Maintenance => offlineMaterial,
                _ => normalMaterial
            };
        }

        private Color GetColorForState(DeviceState state)
        {
            return state switch
            {
                DeviceState.Normal => Color.green,
                DeviceState.Warning => Color.yellow,
                DeviceState.Critical => Color.red,
                DeviceState.Offline => Color.gray,
                DeviceState.Maintenance => Color.blue,
                _ => Color.white
            };
        }

        private EquipmentStatus StateToStatus(DeviceState state)
        {
            return state switch
            {
                DeviceState.Normal => EquipmentStatus.Active,
                DeviceState.Warning => EquipmentStatus.Warning,
                DeviceState.Critical => EquipmentStatus.Critical,
                DeviceState.Offline => EquipmentStatus.Offline,
                DeviceState.Maintenance => EquipmentStatus.Maintenance,
                _ => EquipmentStatus.Active
            };
        }

        /// <summary>
        /// Получить информацию об устройстве
        /// </summary>
        public string GetInfo()
        {
            if (runtimeDevice == null) return "No device data";

            return $"<b>{runtimeDevice.equipmentName}</b>\n" +
                   $"Type: {runtimeDevice.equipmentType}\n" +
                   $"IP: {runtimeDevice.machineId}\n" +
                   $"Status: {currentState}\n" +
                   $"\n<b>Metrics:</b>\n" +
                   $"CPU: {lastCpu:F1}%\n" +
                   $"RAM: {lastMemory:F1}%\n" +
                   $"Temp: {lastTemperature:F1}°C\n" +
                   $"\nLast update: {runtimeDevice.metrics?.lastUpdate:HH:mm:ss}";
        }

        /// <summary>
        /// Симулировать отказ
        /// </summary>
        public void SimulateFailure()
        {
            ChangeState(DeviceState.Offline);
        }

        /// <summary>
        /// Восстановить устройство
        /// </summary>
        public void Recover()
        {
            ChangeState(DeviceState.Normal);
        }

        void OnDrawGizmosSelected()
        {
            // Рисуем информацию об устройстве
            Gizmos.color = GetColorForState(currentState);
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }
    }
}
