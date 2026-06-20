using System;
using System.Collections.Generic;
using UnityEngine;

namespace FactoryDigitalTwin.Core
{
    /// <summary>
    /// Точка телеметрии - единица измерения метрики в момент времени
    /// </summary>
    [Serializable]
    public class TelemetryPoint
    {
        public string equipmentId;
        public DateTime timestamp;
        public Dictionary<string, float> metrics;

        public TelemetryPoint()
        {
            timestamp = DateTime.Now;
            metrics = new Dictionary<string, float>();
        }

        public TelemetryPoint(string equipmentId)
        {
            this.equipmentId = equipmentId;
            timestamp = DateTime.Now;
            metrics = new Dictionary<string, float>();
        }

        // Legacy compatibility
        [System.Obsolete("Use equipmentId instead")]
        public string deviceId
        {
            get => equipmentId;
            set => equipmentId = value;
        }

        /// <summary>
        /// Получить значение метрики
        /// </summary>
        public float GetMetric(string name, float defaultValue = 0f)
        {
            return metrics.ContainsKey(name) ? metrics[name] : defaultValue;
        }

        /// <summary>
        /// Установить значение метрики
        /// </summary>
        public void SetMetric(string name, float value)
        {
            metrics[name] = value;
        }

        /// <summary>
        /// Есть ли метрика
        /// </summary>
        public bool HasMetric(string name)
        {
            return metrics.ContainsKey(name);
        }

        /// <summary>
        /// Создать из JSON
        /// </summary>
        public static TelemetryPoint FromJson(string json)
        {
            return JsonUtility.FromJson<TelemetryPoint>(json);
        }

        /// <summary>
        /// Преобразовать в JSON
        /// </summary>
        public string ToJson()
        {
            return JsonUtility.ToJson(this);
        }
    }

    /// <summary>
    /// Состояние устройства
    /// </summary>
    public enum DeviceState
    {
        Normal,      // Нормальное
        Warning,     // Предупреждение
        Critical,    // Критическое
        Offline,     // Не в сети
        Maintenance  // Обслуживание
    }
}
