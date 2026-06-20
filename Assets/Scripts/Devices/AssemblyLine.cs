using UnityEngine;
using FactoryDigitalTwin.Core;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Devices
{
    public enum AssemblyLineType { PreAssembly, Main, Final, Testing }

    /// <summary>
    /// Компонент сборочной линии
    /// </summary>
    public class AssemblyLine : ProductionEquipmentBase
    {
        [Header("Assembly Line Specific")]
        public AssemblyLineType lineType = AssemblyLineType.Final;

        [Tooltip("Количество рабочих станций")]
        public int workstationCount = 12;

        [Tooltip("Активных рабочих")]
        public int activeWorkers = 8;

        [Tooltip("Эффективность линии (%)")]
        [Range(0f, 100f)]
        public float lineEfficiency = 92f;

        public List<string> activeOperations = new List<string>();

        [Tooltip("Собрано единиц сегодня")]
        public int unitsCompletedToday = 0;

        protected override void InitializeDeviceData()
        {
            equipmentData = new ProductionEquipment(gameObject.name, EquipmentType.AssemblyLine);
            equipmentData.model = "AssemblyMaster Pro";
            equipmentData.maxProductionCapacity = 120; // единиц в час
            equipmentData.maxThroughput = 2f;
            equipmentData.workstationArea = "Цех В, Сборочный участок";
            equipmentData.machineId = $"MC-ASM-{Random.Range(1, 999):000}";
            equipmentData.serialNumber = $"SN-2024-{Random.Range(10000, 99999)}";
            equipmentData.softwareVersion = "v3.1.0";

            activeOperations.Add("Сборка корпуса");
            activeOperations.Add("Установка компонентов");
            activeOperations.Add("Проверка качества");
        }

        protected override void UpdateMetrics()
        {
            base.UpdateMetrics();
            unitsCompletedToday += Random.Range(0, 3);
            lineEfficiency = Random.Range(85f, 98f);
        }

        public override string GetInfo()
        {
            return base.GetInfo() +
                   $"\n\nТип: Сборочная линия ({lineType})" +
                   $"\nСтанций: {workstationCount}" +
                   $"\nРабочих: {activeWorkers}" +
                   $"\nЭффективность: {lineEfficiency:F1}%" +
                   $"\nСобрано сегодня: {unitsCompletedToday}";
        }
    }
}
