using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Devices
{
    /// <summary>
    /// Компонент конвейера
    /// </summary>
    public class ConveyorBelt : ProductionEquipmentBase
    {
        [Header("Conveyor Specific")]
        [Tooltip("Скорость ленты (м/с)")]
        public float beltSpeed = 1.5f;

        [Tooltip("Длина ленты (метров)")]
        public float beltLength = 15f;

        [Tooltip("Текущая загрузка (единиц на ленте)")]
        public int currentLoad = 0;

        [Tooltip("Максимальная грузоподъемность")]
        public int maxLoadCapacity = 50;

        [Tooltip("Экстренная остановка")]
        public bool emergencyStop = false;

        protected override void InitializeDeviceData()
        {
            equipmentData = new ProductionEquipment(gameObject.name, EquipmentType.ConveyorBelt);
            equipmentData.model = "BeltMaster 3000";
            equipmentData.maxProductionCapacity = 200; // единиц в час
            equipmentData.maxThroughput = 3.33f; // единиц в минуту
            equipmentData.workstationArea = "Цех Б, Транспортная зона";
            equipmentData.machineId = $"MC-CNV-{Random.Range(1, 999):000}";
            equipmentData.serialNumber = $"SN-2024-{Random.Range(10000, 99999)}";
            equipmentData.softwareVersion = "v1.8.2";
        }

        protected override void UpdateMetrics()
        {
            base.UpdateMetrics();

            currentLoad = Random.Range(0, maxLoadCapacity);
            float utilizationPercent = (currentLoad / (float)maxLoadCapacity) * 100f;

            if (utilizationPercent > 90f)
            {
                AlertSystem.Instance.CreateAlert(
                    equipmentData.equipmentId,
                    equipmentData.equipmentName,
                    AlertPriority.Medium,
                    "Перегрузка конвейера",
                    $"Загрузка: {currentLoad}/{maxLoadCapacity} единиц"
                );
            }
        }

        public override string GetInfo()
        {
            return base.GetInfo() +
                   $"\n\nТип: Конвейер" +
                   $"\nСкорость: {beltSpeed:F1} м/с" +
                   $"\nДлина: {beltLength} м" +
                   $"\nЗагрузка: {currentLoad}/{maxLoadCapacity}";
        }

        protected override void OnDrawGizmos()
        {
            base.OnDrawGizmos();

            Gizmos.color = Color.blue;
            Gizmos.DrawWireCube(transform.position, new Vector3(6f, 1f, 1f));
        }
    }
}
