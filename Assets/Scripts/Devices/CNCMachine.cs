using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Devices
{
    /// <summary>
    /// Компонент станка ЧПУ (CNC Machine)
    /// </summary>
    public class CNCMachine : ProductionEquipmentBase
    {
        [Header("CNC Specific")]
        [Tooltip("Количество осей")]
        public int axisCount = 5;

        [Tooltip("Скорость шпинделя (RPM)")]
        public float spindleSpeed = 12000f;

        [Tooltip("Износ инструмента (%)")]
        [Range(0f, 100f)]
        public float toolLife = 85f;

        [Tooltip("Текущая программа")]
        public string currentProgram = "PROG-001.nc";

        [Tooltip("Инструментов в магазине")]
        public int toolsInMagazine = 20;

        protected override void InitializeDeviceData()
        {
            equipmentData = new ProductionEquipment(gameObject.name, EquipmentType.CNCMachine);
            equipmentData.model = "Haas VF-4";
            equipmentData.maxProductionCapacity = 50; // деталей в час
            equipmentData.maxThroughput = 0.83f; // деталей в минуту
            equipmentData.workstationArea = "Цех А, Зона обработки";
            equipmentData.machineId = $"MC-CNC-{Random.Range(1, 999):000}";
            equipmentData.serialNumber = $"SN-2024-{Random.Range(10000, 99999)}";
            equipmentData.softwareVersion = "v2.3.1";
        }

        protected override void UpdateMetrics()
        {
            base.UpdateMetrics();

            // Специфичные метрики для станка ЧПУ
            spindleSpeed = Random.Range(8000f, 15000f);
            toolLife = Mathf.Max(0f, toolLife - Random.Range(0f, 0.5f)); // Износ инструмента

            if (toolLife < 20f)
            {
                AlertSystem.Instance.CreateAlert(
                    equipmentData.equipmentId,
                    equipmentData.equipmentName,
                    AlertPriority.Medium,
                    "Требуется замена инструмента",
                    $"Износ инструмента: {toolLife:F1}%"
                );
            }
        }

        public override string GetInfo()
        {
            return base.GetInfo() +
                   $"\n\nТип: Станок ЧПУ" +
                   $"\nОсей: {axisCount}" +
                   $"\nШпиндель: {spindleSpeed:F0} RPM" +
                   $"\nИзнос инструмента: {toolLife:F1}%" +
                   $"\nТекущая программа: {currentProgram}" +
                   $"\nИнструментов: {toolsInMagazine}";
        }

        protected override void OnDrawGizmos()
        {
            base.OnDrawGizmos();

            // Рисуем иконку станка
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(0.8f, 2f, 0.8f));
        }
    }
}
