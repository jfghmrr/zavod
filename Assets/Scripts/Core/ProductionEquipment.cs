using System;
using UnityEngine;

namespace FactoryDigitalTwin.Core
{
    /// <summary>
    /// Базовый класс для всего производственного оборудования
    /// </summary>
    [Serializable]
    public class ProductionEquipment
    {
        [Header("Основная информация")]
        public string equipmentId;
        public string equipmentName;
        public EquipmentType equipmentType;
        public EquipmentStatus status;

        [Header("Технические характеристики")]
        public string machineId;        // Например, "MC-CNC-001"
        public string serialNumber;
        public string model;
        public string softwareVersion;

        [Header("Расположение")]
        public string workstationArea;  // Например, "Цех А, Линия 3"
        public Vector3 position;

        [Header("Метрики")]
        public ProductionMetrics metrics;

        [Header("Конфигурация")]
        public int maxProductionCapacity;  // единиц в час
        public float maxThroughput;        // единиц в минуту

        /// <summary>
        /// Дата установки оборудования
        /// </summary>
        public DateTime installationDate;

        /// <summary>
        /// Последняя дата обслуживания
        /// </summary>
        public DateTime lastMaintenanceDate;

        public ProductionEquipment()
        {
            equipmentId = Guid.NewGuid().ToString();
            status = EquipmentStatus.Active;
            metrics = new ProductionMetrics();
            installationDate = DateTime.Now;
            lastMaintenanceDate = DateTime.Now;
        }

        public ProductionEquipment(string name, EquipmentType type)
        {
            equipmentId = Guid.NewGuid().ToString();
            equipmentName = name;
            equipmentType = type;
            status = EquipmentStatus.Active;
            metrics = new ProductionMetrics();
            installationDate = DateTime.Now;
            lastMaintenanceDate = DateTime.Now;
        }

        /// <summary>
        /// Обновляет статус оборудования на основе метрик
        /// </summary>
        public void UpdateStatus()
        {
            if (metrics != null)
            {
                status = metrics.GetStatus();
            }
        }

        /// <summary>
        /// Проверяет, требуется ли обслуживание
        /// </summary>
        public bool NeedsMaintenance()
        {
            TimeSpan timeSinceMaintenance = DateTime.Now - lastMaintenanceDate;
            return timeSinceMaintenance.TotalDays > 90; // Обслуживание каждые 90 дней
        }

        /// <summary>
        /// Получить описание оборудования
        /// </summary>
        public string GetDescription()
        {
            return $"{equipmentName} ({equipmentType}) - {machineId}\nСтатус: {status}\nРасположение: {workstationArea}";
        }
    }
}
