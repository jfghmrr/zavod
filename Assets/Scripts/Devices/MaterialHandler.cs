using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Devices
{
    /// <summary>
    /// Компонент погрузчика/транспортировщика материалов
    /// </summary>
    public class MaterialHandler : ProductionEquipmentBase
    {
        [Header("Material Handler Specific")]
        [Tooltip("Грузоподъемность (кг)")]
        public float loadCapacity = 2000f;

        [Tooltip("Текущая загрузка (кг)")]
        public float currentLoad = 0f;

        [Tooltip("Уровень заряда батареи (%)")]
        [Range(0f, 100f)]
        public float batteryLevel = 85f;

        [Tooltip("Поездок сегодня")]
        public int tripsToday = 0;

        [Tooltip("Скорость перемещения (м/с)")]
        public float travelSpeed = 2.5f;

        protected override void InitializeDeviceData()
        {
            equipmentData = new ProductionEquipment(gameObject.name, EquipmentType.MaterialHandler);
            equipmentData.model = "Forklift FL-3000";
            equipmentData.maxProductionCapacity = 60; // поездок в час
            equipmentData.maxThroughput = 1f;
            equipmentData.workstationArea = "Склад, Логистическая зона";
            equipmentData.machineId = $"MC-MH-{Random.Range(1, 999):000}";
            equipmentData.serialNumber = $"SN-2024-{Random.Range(10000, 99999)}";
            equipmentData.softwareVersion = "v1.3.0";
        }

        protected override void UpdateMetrics()
        {
            base.UpdateMetrics();
            batteryLevel = Mathf.Max(0f, batteryLevel - Random.Range(0f, 0.2f));
            currentLoad = Random.Range(0f, loadCapacity);

            if (batteryLevel < 20f)
            {
                AlertSystem.Instance.CreateAlert(
                    equipmentData.equipmentId,
                    equipmentData.equipmentName,
                    AlertPriority.Medium,
                    "Низкий заряд батареи",
                    $"Заряд: {batteryLevel:F1}%"
                );
            }
        }

        public override string GetInfo()
        {
            return base.GetInfo() +
                   $"\n\nТип: Погрузчик" +
                   $"\nГрузоподъемность: {loadCapacity:F0} кг" +
                   $"\nТекущая загрузка: {currentLoad:F0} кг" +
                   $"\nБатарея: {batteryLevel:F1}%" +
                   $"\nПоездок сегодня: {tripsToday}";
        }
    }
}
