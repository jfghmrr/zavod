using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.ScriptableObjects;
using FactoryDigitalTwin.Devices;

namespace FactoryDigitalTwin.Simulation
{
    /// <summary>
    /// Проигрыватель сценариев симуляции
    /// </summary>
    public class ScenarioPlayer : MonoBehaviour
    {
        [Header("Scenario")]
        public Scenario currentScenario;

        [Header("Playback")]
        public bool isPlaying = false;
        public float currentTime = 0f;
        public float playbackSpeed = 1f;

        [Header("Settings")]
        public bool autoRestoreAfterScenario = true;

        private Coroutine playbackCoroutine;
        private List<string> affectedEquipmentIds = new List<string>();
        private Dictionary<string, ProductionEquipmentBase> equipmentCache = new Dictionary<string, ProductionEquipmentBase>();

        // События
        public delegate void ScenarioEventHandler(ScenarioEvent evt);
        public event ScenarioEventHandler OnEventStart;
        public event ScenarioEventHandler OnEventEnd;

        public delegate void ScenarioHandler(Scenario scenario);
        public event ScenarioHandler OnScenarioStart;
        public event ScenarioHandler OnScenarioComplete;

        void Start()
        {
            CacheDevices();
        }

        /// <summary>
        /// Кэшировать ссылки на оборудование
        /// </summary>
        private void CacheDevices()
        {
            equipmentCache.Clear();

            // Ищем всё оборудование
            var equipment = FindObjectsByType<ProductionEquipmentBase>(FindObjectsSortMode.None);
            foreach (var eq in equipment)
            {
                if (eq.equipmentData != null && !string.IsNullOrEmpty(eq.equipmentData.equipmentId))
                {
                    equipmentCache[eq.equipmentData.equipmentId] = eq;
                }
            }

            Debug.Log($"ScenarioPlayer: найдено {equipmentCache.Count} единиц оборудования");
        }

        /// <summary>
        /// Загрузить и проиграть сценарий
        /// </summary>
        public void PlayScenario(Scenario scenario)
        {
            if (isPlaying)
            {
                Debug.LogWarning("Сценарий уже проигрывается");
                return;
            }

            if (scenario == null)
            {
                Debug.LogError("Сценарий не задан");
                return;
            }

            // Валидация
            if (!scenario.Validate(out string error))
            {
                Debug.LogError($"Ошибка валидации сценария: {error}");
                return;
            }

            currentScenario = scenario;
            StartPlayback();
        }

        /// <summary>
        /// Запустить воспроизведение
        /// </summary>
        private void StartPlayback()
        {
            if (playbackCoroutine != null)
            {
                StopCoroutine(playbackCoroutine);
            }

            isPlaying = true;
            currentTime = 0f;
            affectedEquipmentIds.Clear();

            OnScenarioStart?.Invoke(currentScenario);

            Debug.Log($"═══════════════════════════════════════");
            Debug.Log($"Запуск сценария: {currentScenario.scenarioName}");
            Debug.Log($"Длительность: {currentScenario.totalDuration}с");
            Debug.Log($"События: {currentScenario.events.Count}");
            Debug.Log($"═══════════════════════════════════════");

            playbackCoroutine = StartCoroutine(PlaybackLoop());
        }

        /// <summary>
        /// Цикл воспроизведения
        /// </summary>
        private IEnumerator PlaybackLoop()
        {
            HashSet<ScenarioEvent> activeEvents = new HashSet<ScenarioEvent>();
            HashSet<ScenarioEvent> completedEvents = new HashSet<ScenarioEvent>();

            while (isPlaying && currentTime < currentScenario.totalDuration)
            {
                // Проверяем события, которые должны начаться
                foreach (var evt in currentScenario.events)
                {
                    if (completedEvents.Contains(evt)) continue;

                    // Событие начинается
                    if (evt.startTime <= currentTime && !activeEvents.Contains(evt))
                    {
                        activeEvents.Add(evt);
                        ExecuteEvent(evt);
                        OnEventStart?.Invoke(evt);
                    }

                    // Событие заканчивается
                    if ((evt.startTime + evt.duration) <= currentTime && activeEvents.Contains(evt))
                    {
                        activeEvents.Remove(evt);
                        completedEvents.Add(evt);
                        EndEvent(evt);
                        OnEventEnd?.Invoke(evt);
                    }
                }

                currentTime += Time.deltaTime * playbackSpeed;
                yield return null;
            }

            // Сценарий завершён
            Complete();
        }

        /// <summary>
        /// Выполнить событие
        /// </summary>
        private void ExecuteEvent(ScenarioEvent evt)
        {
            Debug.Log($"[{currentTime:F1}s] Событие: {evt.eventName} ({evt.type})");

            if (!equipmentCache.ContainsKey(evt.targetEquipmentId))
            {
                Debug.LogWarning($"Оборудование {evt.targetEquipmentId} не найдено");
                return;
            }

            var equipment = equipmentCache[evt.targetEquipmentId];

            switch (evt.type)
            {
                case ScenarioEventType.DeviceFailure:
                    equipment.SimulateFailure();
                    affectedEquipmentIds.Add(evt.targetEquipmentId);
                    break;

                case ScenarioEventType.HighLoad:
                    SimulateHighLoad(equipment, evt);
                    affectedEquipmentIds.Add(evt.targetEquipmentId);
                    break;

                case ScenarioEventType.Maintenance:
                    equipment.SetMaintenance(true);
                    affectedEquipmentIds.Add(evt.targetEquipmentId);
                    break;

                case ScenarioEventType.Recovery:
                    equipment.Recover();
                    break;
            }
        }

        /// <summary>
        /// Завершить событие
        /// </summary>
        private void EndEvent(ScenarioEvent evt)
        {
            Debug.Log($"[{currentTime:F1}s] Завершено: {evt.eventName}");

            if (!equipmentCache.ContainsKey(evt.targetEquipmentId)) return;

            var equipment = equipmentCache[evt.targetEquipmentId];

            // Автовосстановление после события
            if (evt.type == ScenarioEventType.DeviceFailure ||
                evt.type == ScenarioEventType.HighLoad ||
                evt.type == ScenarioEventType.Maintenance)
            {
                if (currentScenario.autoRecover)
                {
                    equipment.Recover();
                }
            }
        }

        /// <summary>
        /// Симулировать высокую нагрузку
        /// </summary>
        private void SimulateHighLoad(ProductionEquipmentBase equipment, ScenarioEvent evt)
        {
            float motorLoad = evt.parameters.ContainsKey("motor_load") ? evt.parameters["motor_load"] : 95f;

            // Устанавливаем производственные метрики с высокой нагрузкой
            equipment.equipmentData.metrics.motorLoad = motorLoad;
            equipment.equipmentData.metrics.bufferFillLevel = Random.Range(80f, 95f);
            equipment.equipmentData.metrics.operatingTemperature = Random.Range(70f, 85f);
            equipment.equipmentData.status = EquipmentStatus.Warning;

            // Публикуем телеметрию с высокой нагрузкой
            var telemetry = new TelemetryPoint(equipment.equipmentData.equipmentId);
            telemetry.SetMetric("motorLoad", motorLoad);
            telemetry.SetMetric("bufferFillLevel", equipment.equipmentData.metrics.bufferFillLevel);
            telemetry.SetMetric("operatingTemperature", equipment.equipmentData.metrics.operatingTemperature);

            TelemetryBus.Instance?.Publish(telemetry);
        }

        /// <summary>
        /// Завершение сценария
        /// </summary>
        private void Complete()
        {
            isPlaying = false;

            Debug.Log($"═══════════════════════════════════════");
            Debug.Log($"Сценарий завершён: {currentScenario.scenarioName}");
            Debug.Log($"═══════════════════════════════════════");

            // Восстанавливаем все устройства
            if (autoRestoreAfterScenario)
            {
                RestoreAllDevices();
            }

            OnScenarioComplete?.Invoke(currentScenario);
        }

        /// <summary>
        /// Восстановить всё затронутое оборудование
        /// </summary>
        private void RestoreAllDevices()
        {
            foreach (var equipmentId in affectedEquipmentIds)
            {
                if (equipmentCache.ContainsKey(equipmentId))
                {
                    equipmentCache[equipmentId].Recover();
                }
            }

            affectedEquipmentIds.Clear();
            Debug.Log("Всё оборудование восстановлено");
        }

        /// <summary>
        /// Остановить воспроизведение
        /// </summary>
        public void Stop()
        {
            if (playbackCoroutine != null)
            {
                StopCoroutine(playbackCoroutine);
            }

            isPlaying = false;
            RestoreAllDevices();
            Debug.Log("Сценарий остановлен");
        }

        /// <summary>
        /// Пауза
        /// </summary>
        public void Pause()
        {
            playbackSpeed = 0f;
        }

        /// <summary>
        /// Продолжить
        /// </summary>
        public void Resume()
        {
            playbackSpeed = 1f;
        }

        /// <summary>
        /// Установить скорость
        /// </summary>
        public void SetSpeed(float speed)
        {
            playbackSpeed = Mathf.Clamp(speed, 0.1f, 10f);
        }

        void OnDestroy()
        {
            Stop();
        }
    }
}
