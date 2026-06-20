using System;
using UnityEngine;

namespace FactoryDigitalTwin.Core
{
    /// <summary>
    /// Данные о потоке материалов между оборудованием
    /// </summary>
    [Serializable]
    public class MaterialFlowConnection
    {
        [Header("Соединение")]
        public string flowId;
        public string sourceEquipmentId;
        public string targetEquipmentId;
        public MaterialFlowType flowType;

        [Header("Параметры")]
        [Tooltip("Пропускная способность в единицах/мин")]
        public float throughput;

        [Tooltip("Активен ли поток")]
        public bool isActive;

        [Tooltip("Текущая загрузка потока в процентах")]
        [Range(0f, 100f)]
        public float utilization;

        [Header("Статистика")]
        public long unitsTransferred;
        public long batchesTransferred;
        public DateTime createdAt;
        public DateTime lastActivityTime;

        public MaterialFlowConnection()
        {
            flowId = Guid.NewGuid().ToString();
            isActive = true;
            createdAt = DateTime.Now;
            lastActivityTime = DateTime.Now;
        }

        public MaterialFlowConnection(string sourceId, string targetId, MaterialFlowType type, float tp)
        {
            flowId = Guid.NewGuid().ToString();
            sourceEquipmentId = sourceId;
            targetEquipmentId = targetId;
            flowType = type;
            throughput = tp;
            isActive = true;
            createdAt = DateTime.Now;
            lastActivityTime = DateTime.Now;
        }

        /// <summary>
        /// Обновляет статистику потока
        /// </summary>
        public void UpdateActivity(long units, long batches)
        {
            unitsTransferred += units;
            batchesTransferred += batches;
            lastActivityTime = DateTime.Now;

            // Расчет загрузки (примерный)
            utilization = Mathf.Clamp((units / (throughput * 60f)) * 100f, 0f, 100f);
        }

        /// <summary>
        /// Проверяет, перегружен ли поток
        /// </summary>
        public bool IsOverloaded()
        {
            return utilization > 90f;
        }

        /// <summary>
        /// Получить цвет для визуализации на основе типа потока
        /// </summary>
        public Color GetVisualizationColor()
        {
            if (!isActive)
                return Color.gray;

            switch (flowType)
            {
                case MaterialFlowType.ConveyorBelt:
                    return Color.blue;
                case MaterialFlowType.ManualTransport:
                    return Color.yellow;
                case MaterialFlowType.RoboticTransport:
                    return Color.green;
                case MaterialFlowType.PipelineFlow:
                    return Color.cyan;
                default:
                    return Color.white;
            }
        }

        /// <summary>
        /// Получить цвет по загрузке
        /// </summary>
        public Color GetUtilizationColor()
        {
            if (!isActive)
                return Color.gray;

            if (utilization > 90f)
                return Color.red;
            else if (utilization > 70f)
                return Color.yellow;
            else
                return Color.green;
        }
    }
}
