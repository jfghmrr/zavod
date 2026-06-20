using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.ScriptableObjects
{
    /// <summary>
    /// ScriptableObject конфигурация оборудования
    /// Статические данные, которые не меняются
    /// </summary>
    [CreateAssetMenu(fileName = "NewEquipment", menuName = "Twin/Equipment Config", order = 1)]
    public class EquipmentConfig : ScriptableObject
    {
        [Header("Identity")]
        public string equipmentId;
        public string displayName;
        public EquipmentType equipmentType;

        [Header("Production")]
        public string machineId;
        public string serialNumber;
        public string model;
        public string softwareVersion;

        [Header("Location")]
        public string workstationArea;
        public string floor;
        public string sector;
        public Vector3 localPosition;

        [Header("Specifications")]
        public int maxProductionCapacity = 100; // единиц в час
        public float maxThroughput = 50f; // ед/мин
        public float nominalPower = 15f; // кВт
        public int operatorCount = 2;

        [Header("Visualization")]
        public GameObject prefab;
        public Sprite icon;

        /// <summary>
        /// Создать runtime экземпляр ProductionEquipment из конфига
        /// </summary>
        public ProductionEquipment CreateRuntimeEquipment()
        {
            var equipment = new ProductionEquipment(displayName, equipmentType)
            {
                equipmentId = this.equipmentId,
                machineId = this.machineId,
                serialNumber = this.serialNumber,
                model = this.model,
                softwareVersion = this.softwareVersion,
                workstationArea = this.workstationArea,
                position = this.localPosition,
                maxProductionCapacity = this.maxProductionCapacity,
                maxThroughput = this.maxThroughput
            };

            return equipment;
        }

        void OnValidate()
        {
            // Автогенерация ID если пустой
            if (string.IsNullOrEmpty(equipmentId))
            {
                equipmentId = System.Guid.NewGuid().ToString().Substring(0, 8);
            }

            // Автоматическое имя если пустое
            if (string.IsNullOrEmpty(displayName))
            {
                displayName = $"{equipmentType}_{equipmentId}";
            }
        }

        // Legacy compatibility
        [System.Obsolete("Use CreateRuntimeEquipment() instead")]
        public ProductionEquipment CreateRuntimeDevice() => CreateRuntimeEquipment();
    }

    // Legacy alias
    [System.Obsolete("Use EquipmentConfig instead")]
    public class DeviceConfig : EquipmentConfig { }
}
