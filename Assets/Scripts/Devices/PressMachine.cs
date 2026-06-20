using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Devices
{
    /// <summary>
    /// Компонент гидравлического пресса
    /// </summary>
    public class PressMachine : ProductionEquipmentBase
    {
        [Header("Press Specific")]
        [Tooltip("Максимальное давление (тонн)")]
        public float pressureCapacity = 500f;

        [Tooltip("Текущее давление (тонн)")]
        public float currentPressure = 0f;

        [Tooltip("Циклов в минуту")]
        public int strokesPerMinute = 30;

        [Tooltip("Деталей произведено сегодня")]
        public int partsProducedToday = 0;

        [Tooltip("Гидравлическое давление (bar)")]
        public float hydraulicPressure = 200f;

        protected override void InitializeDeviceData()
        {
            equipmentData = new ProductionEquipment(gameObject.name, EquipmentType.PressMachine);
            equipmentData.model = "HydroPress HP-500";
            equipmentData.maxProductionCapacity = 1800; // циклов в час
            equipmentData.maxThroughput = 30f;
            equipmentData.workstationArea = "Цех Д, Участок штамповки";
            equipmentData.machineId = $"MC-PRS-{Random.Range(1, 999):000}";
            equipmentData.serialNumber = $"SN-2024-{Random.Range(10000, 99999)}";
            equipmentData.softwareVersion = "v2.5.3";
        }

        protected override void UpdateMetrics()
        {
            base.UpdateMetrics();
            currentPressure = Random.Range(100f, pressureCapacity);
            partsProducedToday += Random.Range(0, 10);
        }

        public override string GetInfo()
        {
            return base.GetInfo() +
                   $"\n\nТип: Гидравлический пресс" +
                   $"\nМаксимальное давление: {pressureCapacity:F0} т" +
                   $"\nТекущее давление: {currentPressure:F0} т" +
                   $"\nЦиклов/мин: {strokesPerMinute}" +
                   $"\nПроизведено сегодня: {partsProducedToday}";
        }
    }
}
