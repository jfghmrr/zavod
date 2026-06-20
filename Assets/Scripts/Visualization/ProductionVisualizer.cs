using UnityEngine;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.Devices;
using FactoryDigitalTwin.Monitoring;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Визуализация потоков материалов и топологии производства
    /// </summary>
    public class ProductionVisualizer : MonoBehaviour
    {
        [Header("Visualization Settings")]
        public GameObject materialFlowPrefab;
        public bool autoCreateConnections = true;
        public float connectionDistance = 15f;

        [Header("Flow Colors by Type")]
        public Color conveyorBeltColor = Color.blue;
        public Color manualTransportColor = Color.yellow;
        public Color roboticTransportColor = Color.green;
        public Color pipelineFlowColor = Color.cyan;

        [Header("Animation Settings")]
        public bool animateFlows = true;
        public float flowAnimationSpeed = 2f;

        private List<MaterialFlowLine> materialFlows = new List<MaterialFlowLine>();

        void Start()
        {
            if (autoCreateConnections)
            {
                Invoke(nameof(CreateProductionFlows), 0.5f); // Небольшая задержка для инициализации
            }
        }

        /// <summary>
        /// Создать визуализацию потоков материалов
        /// </summary>
        public void CreateProductionFlows()
        {
            ClearConnections();

            if (ProductionDataCollector.Instance == null)
            {
                Debug.LogWarning("ProductionDataCollector не инициализирован");
                return;
            }

            var equipment = ProductionDataCollector.Instance.GetMonitoredEquipment();
            if (equipment == null || equipment.Count == 0)
            {
                Debug.LogWarning("Нет оборудования для визуализации");
                return;
            }

            Debug.Log($"ProductionVisualizer: Создание соединений для {equipment.Count} единиц оборудования");

            // Создаем логические связи между оборудованием
            CreateLogicalFlows(equipment);
        }

        /// <summary>
        /// Создать логические потоки между оборудованием
        /// </summary>
        private void CreateLogicalFlows(List<ProductionEquipmentBase> equipment)
        {
            // Группируем оборудование по типам для создания логичных потоков
            var cncMachines = equipment.FindAll(e => e.equipmentData.equipmentType == EquipmentType.CNCMachine);
            var conveyors = equipment.FindAll(e => e.equipmentData.equipmentType == EquipmentType.ConveyorBelt);
            var assemblyLines = equipment.FindAll(e => e.equipmentData.equipmentType == EquipmentType.AssemblyLine);
            var robots = equipment.FindAll(e => e.equipmentData.equipmentType == EquipmentType.WeldingRobot);
            var presses = equipment.FindAll(e => e.equipmentData.equipmentType == EquipmentType.PressMachine);
            var qcStations = equipment.FindAll(e => e.equipmentData.equipmentType == EquipmentType.QualityControl);
            var handlers = equipment.FindAll(e => e.equipmentData.equipmentType == EquipmentType.MaterialHandler);
            var packaging = equipment.FindAll(e => e.equipmentData.equipmentType == EquipmentType.PackagingMachine);

            // CNC -> Conveyor (ConveyorBelt flow)
            ConnectGroups(cncMachines, conveyors, MaterialFlowType.ConveyorBelt);

            // Conveyor -> Assembly (ConveyorBelt flow)
            ConnectGroups(conveyors, assemblyLines, MaterialFlowType.ConveyorBelt);

            // Press -> Conveyor (ConveyorBelt flow)
            ConnectGroups(presses, conveyors, MaterialFlowType.ConveyorBelt);

            // Robot -> Assembly (RoboticTransport)
            ConnectGroups(robots, assemblyLines, MaterialFlowType.RoboticTransport);

            // Assembly -> QC (ConveyorBelt flow)
            ConnectGroups(assemblyLines, qcStations, MaterialFlowType.ConveyorBelt);

            // QC -> Packaging (ConveyorBelt flow)
            ConnectGroups(qcStations, packaging, MaterialFlowType.ConveyorBelt);

            // Handler -> различные станции (ManualTransport)
            foreach (var handler in handlers)
            {
                // Handlers соединяются с несколькими станциями
                if (cncMachines.Count > 0)
                    CreateFlow(handler.transform, cncMachines[0].transform, MaterialFlowType.ManualTransport);
                if (assemblyLines.Count > 0)
                    CreateFlow(handler.transform, assemblyLines[0].transform, MaterialFlowType.ManualTransport);
            }

            // Дополнительные соединения по близости
            CreateProximityConnections(equipment);
        }

        /// <summary>
        /// Соединить группы оборудования
        /// </summary>
        private void ConnectGroups(List<ProductionEquipmentBase> sources, List<ProductionEquipmentBase> targets, MaterialFlowType flowType)
        {
            for (int i = 0; i < Mathf.Min(sources.Count, targets.Count); i++)
            {
                CreateFlow(sources[i].transform, targets[i].transform, flowType);
            }
        }

        /// <summary>
        /// Создать дополнительные соединения по близости
        /// </summary>
        private void CreateProximityConnections(List<ProductionEquipmentBase> equipment)
        {
            // Создаем соединения между близким оборудованием
            for (int i = 0; i < equipment.Count; i++)
            {
                for (int j = i + 1; j < equipment.Count; j++)
                {
                    float distance = Vector3.Distance(equipment[i].transform.position, equipment[j].transform.position);
                    if (distance < connectionDistance && distance > 1f)
                    {
                        // Определяем тип потока на основе типов оборудования
                        MaterialFlowType flowType = DetermineFlowType(
                            equipment[i].equipmentData.equipmentType,
                            equipment[j].equipmentData.equipmentType
                        );

                        // Избегаем дубликатов - проверяем, нет ли уже такого соединения
                        if (!HasConnection(equipment[i].transform, equipment[j].transform))
                        {
                            CreateFlow(equipment[i].transform, equipment[j].transform, flowType);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Определить тип потока на основе типов оборудования
        /// </summary>
        private MaterialFlowType DetermineFlowType(EquipmentType source, EquipmentType target)
        {
            // Роботы используют роботизированный транспорт
            if (source == EquipmentType.WeldingRobot || target == EquipmentType.WeldingRobot)
                return MaterialFlowType.RoboticTransport;

            // Погрузчики используют ручной транспорт
            if (source == EquipmentType.MaterialHandler || target == EquipmentType.MaterialHandler)
                return MaterialFlowType.ManualTransport;

            // Конвейеры используют конвейерный транспорт
            if (source == EquipmentType.ConveyorBelt || target == EquipmentType.ConveyorBelt)
                return MaterialFlowType.ConveyorBelt;

            // По умолчанию - конвейер
            return MaterialFlowType.ConveyorBelt;
        }

        /// <summary>
        /// Проверить, существует ли соединение
        /// </summary>
        private bool HasConnection(Transform source, Transform target)
        {
            foreach (var flow in materialFlows)
            {
                if (flow != null &&
                    ((flow.source == source && flow.target == target) ||
                     (flow.source == target && flow.target == source)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Создать поток материалов
        /// </summary>
        public MaterialFlowLine CreateFlow(Transform source, Transform target, MaterialFlowType flowType)
        {
            GameObject flowObj = materialFlowPrefab != null ?
                Instantiate(materialFlowPrefab, transform) :
                new GameObject("MaterialFlow");

            var flow = flowObj.GetComponent<MaterialFlowLine>();
            if (flow == null)
                flow = flowObj.AddComponent<MaterialFlowLine>();

            flow.SetConnection(source, target);
            flow.flowType = flowType;
            flow.flowColor = GetFlowColor(flowType);
            flow.animateFlow = animateFlows;
            flow.animationSpeed = flowAnimationSpeed;

            materialFlows.Add(flow);

            // Обновляем связи в оборудовании
            var sourceEquipment = source.GetComponent<ProductionEquipmentBase>();
            var targetEquipment = target.GetComponent<ProductionEquipmentBase>();
            if (sourceEquipment != null && targetEquipment != null)
            {
                sourceEquipment.AddConnection(targetEquipment.equipmentData.equipmentId);
            }

            return flow;
        }

        /// <summary>
        /// Получить цвет для типа потока
        /// </summary>
        private Color GetFlowColor(MaterialFlowType flowType)
        {
            return flowType switch
            {
                MaterialFlowType.ConveyorBelt => conveyorBeltColor,
                MaterialFlowType.ManualTransport => manualTransportColor,
                MaterialFlowType.RoboticTransport => roboticTransportColor,
                MaterialFlowType.PipelineFlow => pipelineFlowColor,
                _ => Color.white
            };
        }

        /// <summary>
        /// Очистить все соединения
        /// </summary>
        public void ClearConnections()
        {
            foreach (var flow in materialFlows)
            {
                if (flow != null)
                    Destroy(flow.gameObject);
            }
            materialFlows.Clear();
        }

        /// <summary>
        /// Обновить визуализацию
        /// </summary>
        public void RefreshVisualization()
        {
            CreateProductionFlows();
        }

        // Legacy compatibility
        [System.Obsolete("Use CreateProductionFlows() instead")]
        public void CreateNetworkConnections() => CreateProductionFlows();
    }
}
