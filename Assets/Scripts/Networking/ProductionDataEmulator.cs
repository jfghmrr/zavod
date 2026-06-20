using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Networking
{
    /// <summary>
    /// Эмулятор производственных данных для тестирования без реального сервера
    /// Генерирует случайную телеметрию для оборудования
    /// </summary>
    public class ProductionDataEmulator : MonoBehaviour
    {
        [Header("Emulation Settings")]
        [Tooltip("Включить эмуляцию при запуске")]
        public bool autoStart = true;

        [Tooltip("Интервал генерации данных (секунды)")]
        [Range(0.1f, 10f)]
        public float emulationInterval = 2f;

        [Tooltip("Добавлять случайные выбросы (аномалии)")]
        public bool addRandomSpikes = true;

        [Tooltip("Вероятность выброса (0-1)")]
        [Range(0f, 1f)]
        public float spikeProbability = 0.05f;

        [Header("Status")]
        public bool isEmulating = false;
        public int totalEmitted = 0;
        public List<string> emulatedEquipmentIds = new List<string>();

        private Coroutine emulationCoroutine;

        void Start()
        {
            if (autoStart)
            {
                StartEmulation();
            }
        }

        /// <summary>
        /// Запустить эмуляцию
        /// </summary>
        public void StartEmulation()
        {
            if (isEmulating)
            {
                Debug.LogWarning("Эмуляция уже запущена");
                return;
            }

            // Собираем ID всего оборудования со сцены
            DiscoverEquipment();

            if (emulatedEquipmentIds.Count == 0)
            {
                Debug.LogWarning("ProductionDataEmulator: нет оборудования для эмуляции");
                return;
            }

            isEmulating = true;
            emulationCoroutine = StartCoroutine(EmulationLoop());

            Debug.Log($"ProductionDataEmulator: эмуляция запущена для {emulatedEquipmentIds.Count} единиц оборудования");
        }

        /// <summary>
        /// Остановить эмуляцию
        /// </summary>
        public void StopEmulation()
        {
            if (!isEmulating) return;

            isEmulating = false;

            if (emulationCoroutine != null)
            {
                StopCoroutine(emulationCoroutine);
                emulationCoroutine = null;
            }

            Debug.Log("ProductionDataEmulator: эмуляция остановлена");
        }

        /// <summary>
        /// Найти всё оборудование на сцене
        /// </summary>
        private void DiscoverEquipment()
        {
            emulatedEquipmentIds.Clear();

            // Ищем ImprovedDeviceController
            var improvedDevices = FindObjectsByType<Devices.ImprovedDeviceController>(FindObjectsSortMode.None);
            foreach (var device in improvedDevices)
            {
                if (device.runtimeDevice != null && !string.IsNullOrEmpty(device.runtimeDevice.equipmentId))
                {
                    emulatedEquipmentIds.Add(device.runtimeDevice.equipmentId);
                }
            }

            // Ищем ProductionEquipmentBase
            var equipment = FindObjectsByType<Devices.ProductionEquipmentBase>(FindObjectsSortMode.None);
            foreach (var eq in equipment)
            {
                if (eq.equipmentData != null && !string.IsNullOrEmpty(eq.equipmentData.equipmentId))
                {
                    if (!emulatedEquipmentIds.Contains(eq.equipmentData.equipmentId))
                    {
                        emulatedEquipmentIds.Add(eq.equipmentData.equipmentId);
                    }
                }
            }

            Debug.Log($"ProductionDataEmulator: найдено {emulatedEquipmentIds.Count} единиц оборудования");
        }

        /// <summary>
        /// Цикл эмуляции
        /// </summary>
        private IEnumerator EmulationLoop()
        {
            while (isEmulating)
            {
                // Генерируем данные для каждой единицы оборудования
                foreach (var equipmentId in emulatedEquipmentIds)
                {
                    var telemetry = GenerateProductionTelemetry(equipmentId);
                    TelemetryBus.Instance?.Publish(telemetry);
                    totalEmitted++;
                }

                yield return new WaitForSeconds(emulationInterval);
            }
        }

        /// <summary>
        /// Сгенерировать производственную телеметрию для оборудования
        /// </summary>
        private TelemetryPoint GenerateProductionTelemetry(string equipmentId)
        {
            var tp = new TelemetryPoint(equipmentId);

            // Базовые значения производственных метрик
            float baseMotorLoad = Random.Range(30f, 80f);
            float baseBufferFill = Random.Range(40f, 85f);
            float baseTemp = Random.Range(45f, 70f);
            float baseDefectRate = Random.Range(0.1f, 1.5f);
            float baseOEE = Random.Range(75f, 95f);

            // Добавляем случайные аномалии (перегрузки, критический брак)
            if (addRandomSpikes && Random.value < spikeProbability)
            {
                baseMotorLoad = Random.Range(85f, 99f);
                baseBufferFill = Random.Range(90f, 99f);
                baseTemp = Random.Range(75f, 95f);
                baseDefectRate = Random.Range(3f, 8f);
                baseOEE = Random.Range(40f, 70f);
            }

            // Производственные метрики
            tp.SetMetric("motorLoad", baseMotorLoad);
            tp.SetMetric("bufferFillLevel", baseBufferFill);
            tp.SetMetric("operatingTemperature", baseTemp);
            tp.SetMetric("inputRate", Random.Range(10f, 150f));     // ед/мин
            tp.SetMetric("outputRate", Random.Range(10f, 150f));    // ед/мин
            tp.SetMetric("unitsPerMinute", Random.Range(20, 100));
            tp.SetMetric("defectRate", baseDefectRate);             // %
            tp.SetMetric("cycleTime", Random.Range(5f, 60f));       // секунды
            tp.SetMetric("oeeScore", baseOEE);                      // %
            tp.SetMetric("powerConsumption", Random.Range(5f, 50f)); // кВт
            tp.SetMetric("vibrationLevel", Random.Range(0.5f, 3f)); // мм/с
            tp.SetMetric("unitsProduced", Random.Range(100, 1000));

            return tp;
        }

        /// <summary>
        /// Сгенерировать одиночное событие для тестирования
        /// </summary>
        public void EmitTestEvent(string equipmentId)
        {
            var telemetry = GenerateProductionTelemetry(equipmentId);
            TelemetryBus.Instance?.Publish(telemetry);
            Debug.Log($"Тестовое событие отправлено для {equipmentId}");
        }

        void OnDestroy()
        {
            StopEmulation();
        }

        // Legacy compatibility
        [System.Obsolete("Use StartEmulation() instead")]
        public void StartDeviceEmulation() => StartEmulation();

        [System.Obsolete("Use StopEmulation() instead")]
        public void StopDeviceEmulation() => StopEmulation();
    }
}
