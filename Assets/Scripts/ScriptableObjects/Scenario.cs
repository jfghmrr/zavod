using UnityEngine;
using System;
using System.Collections.Generic;

namespace FactoryDigitalTwin.ScriptableObjects
{
    /// <summary>
    /// Тип события сценария
    /// </summary>
    public enum ScenarioEventType
    {
        DeviceFailure,      // Отказ устройства
        LinkFailure,        // Отказ соединения
        HighLoad,           // Высокая нагрузка
        PowerOutage,        // Отключение питания
        DDoSAttack,         // DDoS атака
        Maintenance,        // Плановое обслуживание
        Recovery,           // Восстановление
        Custom              // Пользовательское
    }

    /// <summary>
    /// Событие сценария
    /// </summary>
    [Serializable]
    public class ScenarioEvent
    {
        [Header("Event Info")]
        public string eventName = "New Event";
        public ScenarioEventType type = ScenarioEventType.DeviceFailure;

        [Header("Timing")]
        [Tooltip("Время начала события (секунды от старта сценария)")]
        public float startTime = 0f;

        [Tooltip("Длительность события (секунды)")]
        public float duration = 10f;

        [Header("Target")]
        [Tooltip("ID целевого оборудования")]
        public string targetEquipmentId;

        // Legacy compatibility
        [System.Obsolete("Use targetEquipmentId instead")]
        public string targetDeviceId
        {
            get => targetEquipmentId;
            set => targetEquipmentId = value;
        }

        [Header("Parameters")]
        [Tooltip("Параметры события (зависит от типа)")]
        public Dictionary<string, float> parameters = new Dictionary<string, float>();

        [Tooltip("Произвольные данные события")]
        public string customData;

        [TextArea(3, 5)]
        public string description;
    }

    /// <summary>
    /// ScriptableObject сценария симуляции
    /// </summary>
    [CreateAssetMenu(fileName = "NewScenario", menuName = "Twin/Scenario", order = 2)]
    public class Scenario : ScriptableObject
    {
        [Header("Scenario Info")]
        public string scenarioName = "New Scenario";

        [TextArea(3, 5)]
        public string scenarioDescription;

        [Tooltip("Общая длительность сценария")]
        public float totalDuration = 60f;

        [Header("Events")]
        public List<ScenarioEvent> events = new List<ScenarioEvent>();

        [Header("Settings")]
        [Tooltip("Автоматически восстанавливать устройства после сценария")]
        public bool autoRecover = true;

        [Tooltip("Записывать телеметрию во время сценария")]
        public bool recordTelemetry = true;

        /// <summary>
        /// Получить события в заданное время
        /// </summary>
        public List<ScenarioEvent> GetEventsAtTime(float time)
        {
            return events.FindAll(e => e.startTime <= time && (e.startTime + e.duration) >= time);
        }

        /// <summary>
        /// Добавить отказ оборудования
        /// </summary>
        public void AddDeviceFailure(string equipmentId, float startTime, float duration)
        {
            var evt = new ScenarioEvent
            {
                eventName = $"Equipment Failure - {equipmentId}",
                type = ScenarioEventType.DeviceFailure,
                startTime = startTime,
                duration = duration,
                targetEquipmentId = equipmentId,
                description = "Симуляция отказа оборудования"
            };
            events.Add(evt);
        }

        /// <summary>
        /// Добавить высокую нагрузку
        /// </summary>
        public void AddHighLoad(string equipmentId, float startTime, float duration, float motorLoad)
        {
            var evt = new ScenarioEvent
            {
                eventName = $"High Load - {equipmentId}",
                type = ScenarioEventType.HighLoad,
                startTime = startTime,
                duration = duration,
                targetEquipmentId = equipmentId,
                description = $"Симуляция высокой нагрузки двигателя: {motorLoad}%"
            };
            evt.parameters["motor_load"] = motorLoad;
            events.Add(evt);
        }

        /// <summary>
        /// Валидация сценария
        /// </summary>
        public bool Validate(out string error)
        {
            error = "";

            if (string.IsNullOrEmpty(scenarioName))
            {
                error = "Имя сценария не может быть пустым";
                return false;
            }

            if (events.Count == 0)
            {
                error = "Сценарий должен содержать хотя бы одно событие";
                return false;
            }

            // Проверяем события
            foreach (var evt in events)
            {
                if (evt.startTime < 0 || evt.startTime > totalDuration)
                {
                    error = $"Событие '{evt.eventName}': время начала вне диапазона";
                    return false;
                }

                if (evt.duration <= 0)
                {
                    error = $"Событие '{evt.eventName}': длительность должна быть > 0";
                    return false;
                }
            }

            return true;
        }

        void OnValidate()
        {
            // Сортируем события по времени
            events.Sort((a, b) => a.startTime.CompareTo(b.startTime));
        }
    }
}
