using UnityEngine;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.Devices;
using System.Collections.Generic;
using System.Linq;

namespace FactoryDigitalTwin.Monitoring
{
    /// <summary>
    /// Интерфейс для получения данных о производственном оборудовании
    /// </summary>
    public class DataProvider : MonoBehaviour
    {
        private static DataProvider instance;
        public static DataProvider Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("DataProvider");
                    instance = go.AddComponent<DataProvider>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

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

        /// <summary>
        /// Получить всё оборудование
        /// </summary>
        public List<ProductionEquipmentBase> GetAllEquipment()
        {
            return ProductionDataCollector.Instance?.GetMonitoredEquipment() ?? new List<ProductionEquipmentBase>();
        }

        /// <summary>
        /// Получить оборудование по ID
        /// </summary>
        public ProductionEquipmentBase GetEquipmentById(string equipmentId)
        {
            var equipment = GetAllEquipment();
            return equipment.Find(e => e.equipmentData.equipmentId == equipmentId);
        }

        /// <summary>
        /// Получить оборудование по типу
        /// </summary>
        public List<ProductionEquipmentBase> GetEquipmentByType(Core.EquipmentType type)
        {
            var equipment = GetAllEquipment();
            return equipment.FindAll(e => e.equipmentData.equipmentType == type);
        }

        /// <summary>
        /// Получить оборудование по статусу
        /// </summary>
        public List<ProductionEquipmentBase> GetEquipmentByStatus(EquipmentStatus status)
        {
            var equipment = GetAllEquipment();
            return equipment.FindAll(e => e.equipmentData.status == status);
        }

        /// <summary>
        /// Получить критическое оборудование
        /// </summary>
        public List<ProductionEquipmentBase> GetCriticalEquipment()
        {
            return GetEquipmentByStatus(EquipmentStatus.Critical);
        }

        /// <summary>
        /// Получить оборудование с предупреждениями
        /// </summary>
        public List<ProductionEquipmentBase> GetWarningEquipment()
        {
            return GetEquipmentByStatus(EquipmentStatus.Warning);
        }

        /// <summary>
        /// Получить оффлайн оборудование
        /// </summary>
        public List<ProductionEquipmentBase> GetOfflineEquipment()
        {
            return GetEquipmentByStatus(EquipmentStatus.Offline);
        }

        // Legacy method names for backward compatibility
        [System.Obsolete("Use GetAllEquipment() instead")]
        public List<ProductionEquipmentBase> GetAllDevices() => GetAllEquipment();

        [System.Obsolete("Use GetEquipmentById() instead")]
        public ProductionEquipmentBase GetDeviceById(string id) => GetEquipmentById(id);

        [System.Obsolete("Use GetEquipmentByType() instead")]
        public List<ProductionEquipmentBase> GetDevicesByType(Core.EquipmentType type) => GetEquipmentByType(type);

        [System.Obsolete("Use GetEquipmentByStatus() instead")]
        public List<ProductionEquipmentBase> GetDevicesByStatus(EquipmentStatus status) => GetEquipmentByStatus(status);

        [System.Obsolete("Use GetCriticalEquipment() instead")]
        public List<ProductionEquipmentBase> GetCriticalDevices() => GetCriticalEquipment();

        [System.Obsolete("Use GetWarningEquipment() instead")]
        public List<ProductionEquipmentBase> GetWarningDevices() => GetWarningEquipment();

        [System.Obsolete("Use GetOfflineEquipment() instead")]
        public List<ProductionEquipmentBase> GetOfflineDevices() => GetOfflineEquipment();

        /// <summary>
        /// Получить общую статистику производства
        /// </summary>
        public ProductionStatistics GetProductionStatistics()
        {
            var equipment = GetAllEquipment();
            var stats = new ProductionStatistics();

            stats.totalEquipment = equipment.Count;
            stats.activeEquipment = equipment.Count(e => e.equipmentData.status == EquipmentStatus.Active);
            stats.warningEquipment = equipment.Count(e => e.equipmentData.status == EquipmentStatus.Warning);
            stats.criticalEquipment = equipment.Count(e => e.equipmentData.status == EquipmentStatus.Critical);
            stats.offlineEquipment = equipment.Count(e => e.equipmentData.status == EquipmentStatus.Offline);

            // Средние метрики
            if (equipment.Count > 0)
            {
                stats.avgMotorLoad = equipment.Average(e => e.equipmentData.metrics.motorLoad);
                stats.avgBufferFill = equipment.Average(e => e.equipmentData.metrics.bufferFillLevel);
                stats.avgTemperature = equipment.Average(e => e.equipmentData.metrics.operatingTemperature);
                stats.totalInputRate = equipment.Sum(e => e.equipmentData.metrics.inputRate);
                stats.totalOutputRate = equipment.Sum(e => e.equipmentData.metrics.outputRate);
                stats.avgDefectRate = equipment.Average(e => e.equipmentData.metrics.defectRate);
                stats.avgOEE = equipment.Average(e => e.equipmentData.metrics.oeeScore);
                stats.avgCycleTime = equipment.Average(e => e.equipmentData.metrics.cycleTime);
                stats.totalUnitsProduced = equipment.Sum(e => e.equipmentData.metrics.unitsProduced);
                stats.totalPowerConsumption = equipment.Sum(e => e.equipmentData.metrics.powerConsumption);

                // Здоровье завода (взвешенная оценка)
                float healthScore = (
                    (100f - stats.avgMotorLoad) * 0.25f +
                    (100f - stats.avgBufferFill) * 0.15f +
                    (100f - Mathf.Min(stats.avgTemperature / 100f * 100f, 100f)) * 0.15f +
                    (100f - stats.avgDefectRate * 10f) * 0.30f +
                    stats.avgOEE * 0.15f
                );
                stats.factoryHealth = Mathf.Clamp(healthScore, 0f, 100f);
            }
            else
            {
                stats.factoryHealth = 100f;
            }

            return stats;
        }

        /// <summary>
        /// Получить общую статистику сети (устаревший метод)
        /// </summary>
        [System.Obsolete("Use GetProductionStatistics() instead")]
        public NetworkStatistics GetNetworkStatistics()
        {
            var prodStats = GetProductionStatistics();
            var netStats = new NetworkStatistics
            {
                totalDevices = prodStats.totalEquipment,
                activeDevices = prodStats.activeEquipment,
                warningDevices = prodStats.warningEquipment,
                criticalDevices = prodStats.criticalEquipment,
                offlineDevices = prodStats.offlineEquipment,
                avgCpuUsage = prodStats.avgMotorLoad,
                avgMemoryUsage = prodStats.avgBufferFill,
                avgTemperature = prodStats.avgTemperature,
                totalBandwidthIn = prodStats.totalInputRate,
                totalBandwidthOut = prodStats.totalOutputRate,
                totalConnections = prodStats.totalEquipment,
                networkHealth = prodStats.factoryHealth
            };
            return netStats;
        }

        /// <summary>
        /// Получить статистику по типам оборудования
        /// </summary>
        public Dictionary<Core.EquipmentType, int> GetEquipmentTypeDistribution()
        {
            var equipment = GetAllEquipment();
            var distribution = new Dictionary<Core.EquipmentType, int>();

            foreach (Core.EquipmentType type in System.Enum.GetValues(typeof(Core.EquipmentType)))
            {
                distribution[type] = equipment.Count(d => d.equipmentData.equipmentType == type);
            }

            return distribution;
        }

        /// <summary>
        /// Получить топ-N оборудования по загрузке двигателя
        /// </summary>
        public List<ProductionEquipmentBase> GetTopMotorLoadEquipment(int count = 5)
        {
            var equipment = GetAllEquipment();
            return equipment.OrderByDescending(e => e.equipmentData.metrics.motorLoad)
                           .Take(count)
                           .ToList();
        }

        /// <summary>
        /// Получить топ-N оборудования по заполнению буфера
        /// </summary>
        public List<ProductionEquipmentBase> GetTopBufferFillEquipment(int count = 5)
        {
            var equipment = GetAllEquipment();
            return equipment.OrderByDescending(e => e.equipmentData.metrics.bufferFillLevel)
                           .Take(count)
                           .ToList();
        }

        /// <summary>
        /// Получить топ-N самого горячего оборудования
        /// </summary>
        public List<ProductionEquipmentBase> GetTopTemperatureEquipment(int count = 5)
        {
            var equipment = GetAllEquipment();
            return equipment.OrderByDescending(e => e.equipmentData.metrics.operatingTemperature)
                           .Take(count)
                           .ToList();
        }

        /// <summary>
        /// Получить топ-N оборудования по уровню брака
        /// </summary>
        public List<ProductionEquipmentBase> GetTopDefectRateEquipment(int count = 5)
        {
            var equipment = GetAllEquipment();
            return equipment.OrderByDescending(e => e.equipmentData.metrics.defectRate)
                           .Take(count)
                           .ToList();
        }

        /// <summary>
        /// Получить топ-N самого производительного оборудования
        /// </summary>
        public List<ProductionEquipmentBase> GetTopProductiveEquipment(int count = 5)
        {
            var equipment = GetAllEquipment();
            return equipment.OrderByDescending(e => e.equipmentData.metrics.unitsProduced)
                           .Take(count)
                           .ToList();
        }

        // Legacy methods
        [System.Obsolete("Use GetTopMotorLoadEquipment() instead")]
        public List<ProductionEquipmentBase> GetTopCpuDevices(int count = 5) => GetTopMotorLoadEquipment(count);

        [System.Obsolete("Use GetTopBufferFillEquipment() instead")]
        public List<ProductionEquipmentBase> GetTopMemoryDevices(int count = 5) => GetTopBufferFillEquipment(count);

        [System.Obsolete("Use GetTopTemperatureEquipment() instead")]
        public List<ProductionEquipmentBase> GetTopTemperatureDevices(int count = 5) => GetTopTemperatureEquipment(count);

        /// <summary>
        /// Поиск оборудования по имени, ID машины или расположению
        /// </summary>
        public List<ProductionEquipmentBase> SearchEquipment(string query)
        {
            if (string.IsNullOrEmpty(query))
                return new List<ProductionEquipmentBase>();

            var equipment = GetAllEquipment();
            query = query.ToLower();

            return equipment.FindAll(e =>
                e.equipmentData.equipmentName.ToLower().Contains(query) ||
                e.equipmentData.machineId.ToLower().Contains(query) ||
                e.equipmentData.serialNumber.ToLower().Contains(query) ||
                e.equipmentData.workstationArea.ToLower().Contains(query) ||
                e.equipmentData.equipmentType.ToString().ToLower().Contains(query)
            );
        }

        [System.Obsolete("Use SearchEquipment() instead")]
        public List<ProductionEquipmentBase> SearchDevices(string query) => SearchEquipment(query);
    }

    /// <summary>
    /// Статистика производства
    /// </summary>
    [System.Serializable]
    public class ProductionStatistics
    {
        public int totalEquipment;
        public int activeEquipment;
        public int warningEquipment;
        public int criticalEquipment;
        public int offlineEquipment;

        public float avgMotorLoad;           // %
        public float avgBufferFill;          // %
        public float avgTemperature;         // °C

        public float totalInputRate;         // ед/мин
        public float totalOutputRate;        // ед/мин
        public float avgDefectRate;          // %
        public float avgOEE;                 // %
        public float avgCycleTime;           // сек
        public int totalUnitsProduced;       // за день
        public float totalPowerConsumption;  // кВт

        public float factoryHealth;          // 0-100%

        public override string ToString()
        {
            return $"Завод: {activeEquipment}/{totalEquipment} активно | " +
                   $"Здоровье: {factoryHealth:F1}% | OEE: {avgOEE:F1}% | Брак: {avgDefectRate:F2}%\n\n" +
                   $"Всего оборудования: {totalEquipment}\n" +
                   $"Активных: {activeEquipment}\n" +
                   $"С предупреждениями: {warningEquipment}\n" +
                   $"Критических: {criticalEquipment}\n" +
                   $"Оффлайн: {offlineEquipment}\n\n" +
                   $"Средняя загрузка: {avgMotorLoad:F1}%\n" +
                   $"Заполнение буферов: {avgBufferFill:F1}%\n" +
                   $"Средняя температура: {avgTemperature:F1}°C\n\n" +
                   $"Входной поток: ↓{totalInputRate:F0} ед/мин\n" +
                   $"Выходной поток: ↑{totalOutputRate:F0} ед/мин\n" +
                   $"Средний цикл: {avgCycleTime:F1} сек\n\n" +
                   $"Средний OEE: {avgOEE:F1}%\n" +
                   $"Процент брака: {avgDefectRate:F2}%\n" +
                   $"Произведено: {totalUnitsProduced} ед.\n" +
                   $"Энергопотребление: {totalPowerConsumption:F1} кВт";
        }
    }

    /// <summary>
    /// Статистика сети (устаревший класс, используйте ProductionStatistics)
    /// </summary>
    [System.Serializable]
    [System.Obsolete("Use ProductionStatistics instead")]
    public class NetworkStatistics
    {
        public int totalDevices;
        public int activeDevices;
        public int warningDevices;
        public int criticalDevices;
        public int offlineDevices;

        public float avgCpuUsage;
        public float avgMemoryUsage;
        public float avgTemperature;

        public float totalBandwidthIn;
        public float totalBandwidthOut;
        public int totalConnections;

        public float networkHealth;

        public override string ToString()
        {
            return $"Всего устройств: {totalDevices}\n" +
                   $"Активных: {activeDevices}\n" +
                   $"С предупреждениями: {warningDevices}\n" +
                   $"Критических: {criticalDevices}\n" +
                   $"Оффлайн: {offlineDevices}\n" +
                   $"\nСредняя загрузка: {avgCpuUsage:F1}%\n" +
                   $"Среднее использование: {avgMemoryUsage:F1}%\n" +
                   $"Средняя температура: {avgTemperature:F1}°C\n" +
                   $"\nВходящий поток: {totalBandwidthIn:F1} ед/мин\n" +
                   $"Исходящий поток: {totalBandwidthOut:F1} ед/мин\n" +
                   $"Активных соединений: {totalConnections}\n" +
                   $"\nЗдоровье: {networkHealth:F1}%";
        }
    }
}
