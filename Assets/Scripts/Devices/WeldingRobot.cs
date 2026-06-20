using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Devices
{
    public enum WeldType { MIG, TIG, Spot, Arc }

    /// <summary>
    /// Компонент сварочного робота
    /// </summary>
    public class WeldingRobot : ProductionEquipmentBase
    {
        [Header("Welding Robot Specific")]
        [Tooltip("Количество осей")]
        public int axisCount = 6;

        [Tooltip("Скорость сварки (см/мин)")]
        public float weldingSpeed = 25f;

        [Tooltip("Остаток сварочной проволоки (%)")]
        [Range(0f, 100f)]
        public float wireRemaining = 68f;

        [Tooltip("Скорость подачи газа (л/мин)")]
        public float gasFlowRate = 15f;

        [Tooltip("Сварных швов сегодня")]
        public int weldsCompletedToday = 0;

        public WeldType weldType = WeldType.MIG;

        protected override void InitializeDeviceData()
        {
            equipmentData = new ProductionEquipment(gameObject.name, EquipmentType.WeldingRobot);
            equipmentData.model = "KUKA KR 6 R900";
            equipmentData.maxProductionCapacity = 180; // швов в час
            equipmentData.maxThroughput = 3f;
            equipmentData.workstationArea = "Цех Г, Сварочная зона";
            equipmentData.machineId = $"MC-WLD-{Random.Range(1, 999):000}";
            equipmentData.serialNumber = $"SN-2024-{Random.Range(10000, 99999)}";
            equipmentData.softwareVersion = "v4.2.1";
        }

        protected override void UpdateMetrics()
        {
            base.UpdateMetrics();

            weldsCompletedToday += Random.Range(0, 5);
            wireRemaining = Mathf.Max(0f, wireRemaining - Random.Range(0f, 0.3f));

            if (wireRemaining < 15f)
            {
                AlertSystem.Instance.CreateAlert(
                    equipmentData.equipmentId,
                    equipmentData.equipmentName,
                    AlertPriority.Medium,
                    "Требуется замена проволоки",
                    $"Остаток проволоки: {wireRemaining:F1}%"
                );
            }
        }

        public override string GetInfo()
        {
            return base.GetInfo() +
                   $"\n\nТип: Сварочный робот" +
                   $"\nОсей: {axisCount}" +
                   $"\nМетод сварки: {weldType}" +
                   $"\nСкорость: {weldingSpeed:F1} см/мин" +
                   $"\nПроволока: {wireRemaining:F1}%" +
                   $"\nШвов сегодня: {weldsCompletedToday}";
        }
    }
}
