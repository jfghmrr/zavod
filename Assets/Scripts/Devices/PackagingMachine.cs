using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Devices
{
    public enum PackagingType { Shrink, Box, Pallet, Wrap }

    /// <summary>
    /// Компонент упаковочной машины
    /// </summary>
    public class PackagingMachine : ProductionEquipmentBase
    {
        [Header("Packaging Specific")]
        [Tooltip("Упаковок в минуту")]
        public int packagesPerMinute = 20;

        [Tooltip("Остаток пленки/материала (%)")]
        [Range(0f, 100f)]
        public float filmRemaining = 45f;

        [Tooltip("Упаковок выполнено сегодня")]
        public int packagesCompletedToday = 0;

        public PackagingType packagingType = PackagingType.Shrink;

        protected override void InitializeDeviceData()
        {
            equipmentData = new ProductionEquipment(gameObject.name, EquipmentType.PackagingMachine);
            equipmentData.model = "PackMaster 5000";
            equipmentData.maxProductionCapacity = 1200; // упаковок в час
            equipmentData.maxThroughput = 20f;
            equipmentData.workstationArea = "Цех Ж, Упаковочный участок";
            equipmentData.machineId = $"MC-PKG-{Random.Range(1, 999):000}";
            equipmentData.serialNumber = $"SN-2024-{Random.Range(10000, 99999)}";
            equipmentData.softwareVersion = "v3.0.1";
        }

        protected override void UpdateMetrics()
        {
            base.UpdateMetrics();
            packagesCompletedToday += Random.Range(0, 5);
            filmRemaining = Mathf.Max(0f, filmRemaining - Random.Range(0f, 0.4f));

            if (filmRemaining < 15f)
            {
                AlertSystem.Instance.CreateAlert(
                    equipmentData.equipmentId,
                    equipmentData.equipmentName,
                    AlertPriority.Medium,
                    "Требуется замена материала",
                    $"Остаток пленки: {filmRemaining:F1}%"
                );
            }
        }

        public override string GetInfo()
        {
            return base.GetInfo() +
                   $"\n\nТип: Упаковочная машина" +
                   $"\nМетод: {packagingType}" +
                   $"\nПроизводительность: {packagesPerMinute} уп/мин" +
                   $"\nПленка: {filmRemaining:F1}%" +
                   $"\nУпаковано сегодня: {packagesCompletedToday}";
        }
    }
}
