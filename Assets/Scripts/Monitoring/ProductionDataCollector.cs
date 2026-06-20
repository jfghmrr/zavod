using UnityEngine;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.Devices;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Monitoring
{
    /// <summary>
    /// Система сбора данных с производственного оборудования
    /// </summary>
    public class ProductionDataCollector : MonoBehaviour
    {
        private static ProductionDataCollector instance;
        public static ProductionDataCollector Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("ProductionDataCollector");
                    instance = go.AddComponent<ProductionDataCollector>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        [Header("Collection Settings")]
        [Tooltip("Интервал сбора данных в секундах")]
        public float collectionInterval = 5f;

        [Tooltip("Включить автоматический сбор")]
        public bool autoCollect = true;

        [Tooltip("Сохранять историю данных")]
        public bool saveHistory = true;

        [Tooltip("Максимальная длина истории (количество записей)")]
        public int maxHistoryLength = 1000;

        private List<ProductionEquipmentBase> monitoredEquipment = new List<ProductionEquipmentBase>();
        private Dictionary<string, List<ProductionMetrics>> metricsHistory = new Dictionary<string, List<ProductionMetrics>>();
        private float nextCollectionTime;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Start()
        {
            DiscoverEquipment();
        }

        void Update()
        {
            if (autoCollect && Time.time >= nextCollectionTime)
            {
                CollectAllData();
                nextCollectionTime = Time.time + collectionInterval;
            }
        }

        /// <summary>
        /// Обнаружить всё производственное оборудование на сцене
        /// </summary>
        public void DiscoverEquipment()
        {
            monitoredEquipment.Clear();
            ProductionEquipmentBase[] equipment = FindObjectsByType<ProductionEquipmentBase>(FindObjectsSortMode.None);

            foreach (var eq in equipment)
            {
                AddEquipment(eq);
            }

            Debug.Log($"ProductionDataCollector: Обнаружено {monitoredEquipment.Count} единиц оборудования");
        }

        /// <summary>
        /// Добавить оборудование для мониторинга
        /// </summary>
        public void AddEquipment(ProductionEquipmentBase equipment)
        {
            if (equipment != null && !monitoredEquipment.Contains(equipment))
            {
                monitoredEquipment.Add(equipment);

                if (saveHistory && !metricsHistory.ContainsKey(equipment.equipmentData.equipmentId))
                {
                    metricsHistory[equipment.equipmentData.equipmentId] = new List<ProductionMetrics>();
                }

                Debug.Log($"Оборудование {equipment.equipmentData.equipmentName} добавлено в мониторинг");
            }
        }

        /// <summary>
        /// Удалить оборудование из мониторинга
        /// </summary>
        public void RemoveEquipment(ProductionEquipmentBase equipment)
        {
            if (equipment != null)
            {
                monitoredEquipment.Remove(equipment);
                Debug.Log($"Оборудование {equipment.equipmentData.equipmentName} удалено из мониторинга");
            }
        }

        /// <summary>
        /// Собрать данные со всего оборудования
        /// </summary>
        public void CollectAllData()
        {
            foreach (var equipment in monitoredEquipment)
            {
                if (equipment != null && equipment.equipmentData != null)
                {
                    CollectEquipmentData(equipment);
                }
            }
        }

        // Legacy methods for backward compatibility
        [System.Obsolete("Use DiscoverEquipment() instead")]
        public void DiscoverDevices() => DiscoverEquipment();

        [System.Obsolete("Use AddEquipment() instead")]
        public void AddDevice(ProductionEquipmentBase equipment) => AddEquipment(equipment);

        [System.Obsolete("Use RemoveEquipment() instead")]
        public void RemoveDevice(ProductionEquipmentBase equipment) => RemoveEquipment(equipment);

        /// <summary>
        /// Собрать данные с конкретного оборудования
        /// </summary>
        public void CollectEquipmentData(ProductionEquipmentBase equipment)
        {
            if (equipment == null || equipment.equipmentData == null) return;

            // Копируем текущие метрики
            ProductionMetrics metrics = new ProductionMetrics
            {
                motorLoad = equipment.equipmentData.metrics.motorLoad,
                bufferFillLevel = equipment.equipmentData.metrics.bufferFillLevel,
                operatingTemperature = equipment.equipmentData.metrics.operatingTemperature,
                inputRate = equipment.equipmentData.metrics.inputRate,
                outputRate = equipment.equipmentData.metrics.outputRate,
                unitsPerMinute = equipment.equipmentData.metrics.unitsPerMinute,
                defectRate = equipment.equipmentData.metrics.defectRate,
                cycleTime = equipment.equipmentData.metrics.cycleTime,
                operationalTime = equipment.equipmentData.metrics.operationalTime,
                activeProductionLines = equipment.equipmentData.metrics.activeProductionLines,
                defectCount = equipment.equipmentData.metrics.defectCount,
                oeeScore = equipment.equipmentData.metrics.oeeScore,
                unitsProduced = equipment.equipmentData.metrics.unitsProduced,
                powerConsumption = equipment.equipmentData.metrics.powerConsumption,
                vibrationLevel = equipment.equipmentData.metrics.vibrationLevel,
                lastUpdate = System.DateTime.Now
            };

            // Сохраняем в историю
            if (saveHistory)
            {
                SaveToHistory(equipment.equipmentData.equipmentId, metrics);
            }
        }

        [System.Obsolete("Use CollectEquipmentData() instead")]
        public void CollectDeviceData(ProductionEquipmentBase equipment) => CollectEquipmentData(equipment);

        /// <summary>
        /// Сохранить метрики в историю
        /// </summary>
        private void SaveToHistory(string equipmentId, ProductionMetrics metrics)
        {
            if (!metricsHistory.ContainsKey(equipmentId))
            {
                metricsHistory[equipmentId] = new List<ProductionMetrics>();
            }

            var history = metricsHistory[equipmentId];
            history.Add(metrics);

            // Ограничиваем размер истории
            if (history.Count > maxHistoryLength)
            {
                history.RemoveAt(0);
            }
        }

        /// <summary>
        /// Получить историю метрик оборудования
        /// </summary>
        public List<ProductionMetrics> GetEquipmentHistory(string equipmentId)
        {
            if (metricsHistory.ContainsKey(equipmentId))
            {
                return new List<ProductionMetrics>(metricsHistory[equipmentId]);
            }
            return new List<ProductionMetrics>();
        }

        [System.Obsolete("Use GetEquipmentHistory() instead")]
        public List<ProductionMetrics> GetDeviceHistory(string id) => GetEquipmentHistory(id);

        /// <summary>
        /// Получить всё отслеживаемое оборудование
        /// </summary>
        public List<ProductionEquipmentBase> GetMonitoredEquipment()
        {
            return new List<ProductionEquipmentBase>(monitoredEquipment);
        }

        [System.Obsolete("Use GetMonitoredEquipment() instead")]
        public List<ProductionEquipmentBase> GetMonitoredDevices() => GetMonitoredEquipment();

        /// <summary>
        /// Очистить историю данных
        /// </summary>
        public void ClearHistory()
        {
            metricsHistory.Clear();
            Debug.Log("История метрик очищена");
        }

        /// <summary>
        /// Получить статистику сбора данных
        /// </summary>
        public string GetCollectionStats()
        {
            int totalRecords = 0;
            foreach (var history in metricsHistory.Values)
            {
                totalRecords += history.Count;
            }

            return $"Отслеживается оборудования: {monitoredEquipment.Count}\n" +
                   $"Всего записей: {totalRecords}\n" +
                   $"Интервал сбора: {collectionInterval}с\n" +
                   $"Автосбор: {(autoCollect ? "Вкл" : "Выкл")}";
        }
    }
}
