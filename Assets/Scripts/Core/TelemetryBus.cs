using System;
using System.Collections.Generic;
using UnityEngine;

namespace FactoryDigitalTwin.Core
{
    /// <summary>
    /// Центральная шина телеметрии - pub/sub паттерн
    /// Все телеметрические данные проходят через неё
    /// </summary>
    public class TelemetryBus : MonoBehaviour
    {
        private static TelemetryBus instance;
        public static TelemetryBus Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("TelemetryBus");
                    instance = go.AddComponent<TelemetryBus>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        // Подписчики на конкретные устройства
        private Dictionary<string, List<Action<TelemetryPoint>>> deviceSubscribers =
            new Dictionary<string, List<Action<TelemetryPoint>>>();

        // Подписчики на все устройства
        private List<Action<TelemetryPoint>> globalSubscribers = new List<Action<TelemetryPoint>>();

        // Буфер последних значений для каждого устройства
        private Dictionary<string, TelemetryPoint> lastValues = new Dictionary<string, TelemetryPoint>();

        // Статистика
        public int TotalPublished { get; private set; }
        public int TotalSubscribers => CountTotalSubscribers();

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Опубликовать телеметрию для устройства
        /// </summary>
        public void Publish(TelemetryPoint telemetry)
        {
            if (telemetry == null || string.IsNullOrEmpty(telemetry.equipmentId))
            {
                Debug.LogWarning("TelemetryBus: попытка опубликовать пустую телеметрию");
                return;
            }

            // Сохраняем последнее значение
            lastValues[telemetry.equipmentId] = telemetry;
            TotalPublished++;

            // Уведомляем подписчиков на конкретное устройство
            if (deviceSubscribers.ContainsKey(telemetry.equipmentId))
            {
                var subscribers = deviceSubscribers[telemetry.equipmentId];
                foreach (var callback in subscribers.ToArray()) // ToArray для безопасности
                {
                    try
                    {
                        callback?.Invoke(telemetry);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"TelemetryBus: ошибка в callback для {telemetry.equipmentId}: {ex.Message}");
                    }
                }
            }

            // Уведомляем глобальных подписчиков
            foreach (var callback in globalSubscribers.ToArray())
            {
                try
                {
                    callback?.Invoke(telemetry);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"TelemetryBus: ошибка в глобальном callback: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Подписаться на телеметрию конкретного устройства
        /// </summary>
        public void Subscribe(string deviceId, Action<TelemetryPoint> callback)
        {
            if (string.IsNullOrEmpty(deviceId) || callback == null) return;

            if (!deviceSubscribers.ContainsKey(deviceId))
            {
                deviceSubscribers[deviceId] = new List<Action<TelemetryPoint>>();
            }

            if (!deviceSubscribers[deviceId].Contains(callback))
            {
                deviceSubscribers[deviceId].Add(callback);
            }

            // Отправляем последнее значение, если оно есть
            if (lastValues.ContainsKey(deviceId))
            {
                callback?.Invoke(lastValues[deviceId]);
            }
        }

        /// <summary>
        /// Подписаться на всю телеметрию (все устройства)
        /// </summary>
        public void SubscribeGlobal(Action<TelemetryPoint> callback)
        {
            if (callback == null) return;

            if (!globalSubscribers.Contains(callback))
            {
                globalSubscribers.Add(callback);
            }
        }

        /// <summary>
        /// Отписаться от устройства
        /// </summary>
        public void Unsubscribe(string deviceId, Action<TelemetryPoint> callback)
        {
            if (deviceSubscribers.ContainsKey(deviceId))
            {
                deviceSubscribers[deviceId].Remove(callback);

                // Удаляем пустой список
                if (deviceSubscribers[deviceId].Count == 0)
                {
                    deviceSubscribers.Remove(deviceId);
                }
            }
        }

        /// <summary>
        /// Отписаться от глобальных уведомлений
        /// </summary>
        public void UnsubscribeGlobal(Action<TelemetryPoint> callback)
        {
            globalSubscribers.Remove(callback);
        }

        /// <summary>
        /// Получить последнее значение телеметрии для устройства
        /// </summary>
        public TelemetryPoint GetLastValue(string deviceId)
        {
            return lastValues.ContainsKey(deviceId) ? lastValues[deviceId] : null;
        }

        /// <summary>
        /// Очистить все подписки и данные
        /// </summary>
        public void Clear()
        {
            deviceSubscribers.Clear();
            globalSubscribers.Clear();
            lastValues.Clear();
            TotalPublished = 0;
            Debug.Log("TelemetryBus: все данные очищены");
        }

        private int CountTotalSubscribers()
        {
            int count = globalSubscribers.Count;
            foreach (var list in deviceSubscribers.Values)
            {
                count += list.Count;
            }
            return count;
        }

        /// <summary>
        /// Получить статистику
        /// </summary>
        public string GetStats()
        {
            return $"TelemetryBus Stats:\n" +
                   $"Опубликовано: {TotalPublished}\n" +
                   $"Подписчиков: {TotalSubscribers}\n" +
                   $"Устройств с данными: {lastValues.Count}\n" +
                   $"Устройств с подписчиками: {deviceSubscribers.Count}";
        }

        void OnDestroy()
        {
            Clear();
        }
    }
}
