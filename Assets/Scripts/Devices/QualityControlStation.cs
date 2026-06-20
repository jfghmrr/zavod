using UnityEngine;
using FactoryDigitalTwin.Core;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Devices
{
    /// <summary>
    /// Компонент станции контроля качества
    /// </summary>
    public class QualityControlStation : ProductionEquipmentBase
    {
        [Header("Quality Control Specific")]
        [Tooltip("Проверено единиц")]
        public int inspectedUnits = 0;

        [Tooltip("Найдено дефектов")]
        public int defectsFound = 0;

        [Tooltip("Процент прохождения (%)")]
        [Range(0f, 100f)]
        public float passRate = 97.5f;

        public List<string> activeTests = new List<string>();

        protected override void InitializeDeviceData()
        {
            equipmentData = new ProductionEquipment(gameObject.name, EquipmentType.QualityControl);
            equipmentData.model = "QCMaster 2000";
            equipmentData.maxProductionCapacity = 240; // проверок в час
            equipmentData.maxThroughput = 4f;
            equipmentData.workstationArea = "Цех Е, Контроль качества";
            equipmentData.machineId = $"MC-QC-{Random.Range(1, 999):000}";
            equipmentData.serialNumber = $"SN-2024-{Random.Range(10000, 99999)}";
            equipmentData.softwareVersion = "v1.9.2";

            activeTests.Add("Визуальный осмотр");
            activeTests.Add("Измерения");
            activeTests.Add("Функциональный тест");
        }

        protected override void UpdateMetrics()
        {
            base.UpdateMetrics();
            inspectedUnits += Random.Range(0, 5);
            if (Random.value < 0.05f) defectsFound++;
            passRate = (inspectedUnits > 0) ? ((inspectedUnits - defectsFound) / (float)inspectedUnits) * 100f : 100f;
        }

        public override string GetInfo()
        {
            return base.GetInfo() +
                   $"\n\nТип: Контроль качества" +
                   $"\nПроверено: {inspectedUnits}" +
                   $"\nДефектов: {defectsFound}" +
                   $"\nПрохождение: {passRate:F1}%";
        }
    }
}
