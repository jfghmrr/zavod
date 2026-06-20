using UnityEngine;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.Devices;
using System.Collections;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Simulation
{
    /// <summary>
    /// Симуляция отказов производственного оборудования
    /// </summary>
    public class EquipmentFailureSimulator : MonoBehaviour
    {
        [Header("Failure Settings")]
        [Tooltip("Включить случайные отказы")]
        public bool enableRandomFailures = false;

        [Tooltip("Интервал между случайными отказами (секунды)")]
        public float failureInterval = 60f;

        [Tooltip("Вероятность отказа (0-1)")]
        [Range(0f, 1f)]
        public float failureProbability = 0.1f;

        [Header("Auto Recovery")]
        [Tooltip("Автоматическое восстановление после отказа")]
        public bool autoRecover = true;

        [Tooltip("Время до восстановления (секунды)")]
        public float recoveryTime = 30f;

        private List<ProductionEquipmentBase> failedEquipment = new List<ProductionEquipmentBase>();

        void Start()
        {
            if (enableRandomFailures)
            {
                StartCoroutine(RandomFailureRoutine());
            }
        }

        private IEnumerator RandomFailureRoutine()
        {
            while (enableRandomFailures)
            {
                yield return new WaitForSeconds(failureInterval);

                if (Random.value < failureProbability)
                {
                    SimulateRandomFailure();
                }
            }
        }

        /// <summary>
        /// Симулировать случайный отказ оборудования
        /// </summary>
        public void SimulateRandomFailure()
        {
            var equipment = FindObjectsByType<ProductionEquipmentBase>(FindObjectsSortMode.None);
            if (equipment.Length == 0) return;

            var randomEquipment = equipment[Random.Range(0, equipment.Length)];

            // Выбираем случайный тип отказа на основе типа оборудования
            string failureType = GetRandomFailureType(randomEquipment.equipmentData.equipmentType);
            SimulateEquipmentFailure(randomEquipment, failureType);
        }

        /// <summary>
        /// Получить случайный тип отказа для оборудования
        /// </summary>
        private string GetRandomFailureType(EquipmentType type)
        {
            return type switch
            {
                EquipmentType.CNCMachine => new[] {
                    "Износ инструмента",
                    "Перегрев шпинделя",
                    "Сбой программы ЧПУ",
                    "Поломка оси"
                }[Random.Range(0, 4)],

                EquipmentType.ConveyorBelt => new[] {
                    "Застревание ленты",
                    "Обрыв ремня",
                    "Перегрузка конвейера",
                    "Отказ двигателя"
                }[Random.Range(0, 4)],

                EquipmentType.AssemblyLine => new[] {
                    "Остановка линии",
                    "Нехватка компонентов",
                    "Сбой на станции",
                    "Критический дефект"
                }[Random.Range(0, 4)],

                EquipmentType.WeldingRobot => new[] {
                    "Закончилась проволока",
                    "Перегрев робота",
                    "Сбой калибровки",
                    "Утечка газа"
                }[Random.Range(0, 4)],

                EquipmentType.PressMachine => new[] {
                    "Падение давления",
                    "Перегрев гидравлики",
                    "Застревание детали",
                    "Превышение нагрузки"
                }[Random.Range(0, 4)],

                EquipmentType.QualityControl => new[] {
                    "Превышен уровень брака",
                    "Сбой датчиков",
                    "Ошибка калибровки",
                    "Отказ системы измерения"
                }[Random.Range(0, 4)],

                EquipmentType.MaterialHandler => new[] {
                    "Разряд батареи",
                    "Перегрузка погрузчика",
                    "Поломка подъемника",
                    "Отказ навигации"
                }[Random.Range(0, 4)],

                EquipmentType.PackagingMachine => new[] {
                    "Закончилась пленка",
                    "Застревание упаковки",
                    "Сбой системы",
                    "Датчик заклинил"
                }[Random.Range(0, 4)],

                _ => "Неизвестная ошибка"
            };
        }

        /// <summary>
        /// Симулировать отказ конкретного оборудования
        /// </summary>
        public void SimulateEquipmentFailure(ProductionEquipmentBase equipment, string failureType = "Общий отказ")
        {
            if (equipment != null && !failedEquipment.Contains(equipment))
            {
                equipment.SimulateFailure();
                failedEquipment.Add(equipment);

                AlertSystem.Instance.CreateAlert(
                    equipment.equipmentData.equipmentId,
                    equipment.equipmentData.equipmentName,
                    AlertPriority.Critical,
                    failureType,
                    $"Оборудование остановлено: {failureType}"
                );

                Debug.Log($"Симулирован отказ: {equipment.equipmentData.equipmentName} - {failureType}");

                // Автоматическое восстановление
                if (autoRecover)
                {
                    StartCoroutine(AutoRecoverRoutine(equipment, recoveryTime));
                }
            }
        }

        /// <summary>
        /// Корутина автоматического восстановления
        /// </summary>
        private IEnumerator AutoRecoverRoutine(ProductionEquipmentBase equipment, float delay)
        {
            yield return new WaitForSeconds(delay);
            RecoverEquipment(equipment);
        }

        /// <summary>
        /// Восстановить оборудование
        /// </summary>
        public void RecoverEquipment(ProductionEquipmentBase equipment)
        {
            if (equipment != null && failedEquipment.Contains(equipment))
            {
                equipment.Recover();
                failedEquipment.Remove(equipment);

                AlertSystem.Instance.CreateAlert(
                    equipment.equipmentData.equipmentId,
                    equipment.equipmentData.equipmentName,
                    AlertPriority.Low,
                    "Оборудование восстановлено",
                    "Работа возобновлена"
                );

                Debug.Log($"Оборудование восстановлено: {equipment.equipmentData.equipmentName}");
            }
        }

        /// <summary>
        /// Восстановить всё оборудование
        /// </summary>
        public void RecoverAllEquipment()
        {
            foreach (var equipment in failedEquipment.ToArray())
            {
                if (equipment != null)
                {
                    equipment.Recover();

                    AlertSystem.Instance.CreateAlert(
                        equipment.equipmentData.equipmentId,
                        equipment.equipmentData.equipmentName,
                        AlertPriority.Low,
                        "Массовое восстановление",
                        "Все оборудование восстановлено"
                    );
                }
            }
            failedEquipment.Clear();

            Debug.Log("Всё оборудование восстановлено");
        }

        /// <summary>
        /// Симулировать перегрузку оборудования
        /// </summary>
        public void SimulateOverload(ProductionEquipmentBase equipment)
        {
            if (equipment == null) return;

            equipment.equipmentData.status = EquipmentStatus.Warning;
            equipment.equipmentData.metrics.motorLoad = 95f;
            equipment.equipmentData.metrics.operatingTemperature = 85f;

            AlertSystem.Instance.CreateAlert(
                equipment.equipmentData.equipmentId,
                equipment.equipmentData.equipmentName,
                AlertPriority.High,
                "Перегрузка оборудования",
                "Критические показатели загрузки"
            );
        }

        /// <summary>
        /// Симулировать критический брак
        /// </summary>
        public void SimulateCriticalDefects(ProductionEquipmentBase equipment)
        {
            if (equipment == null) return;

            equipment.equipmentData.status = EquipmentStatus.Critical;
            equipment.equipmentData.metrics.defectRate = 8f;

            AlertSystem.Instance.CreateAlert(
                equipment.equipmentData.equipmentId,
                equipment.equipmentData.equipmentName,
                AlertPriority.Critical,
                "Критический уровень брака",
                $"Процент брака: {equipment.equipmentData.metrics.defectRate:F1}%"
            );
        }

        /// <summary>
        /// Получить список отказавшего оборудования
        /// </summary>
        public List<ProductionEquipmentBase> GetFailedEquipment()
        {
            return new List<ProductionEquipmentBase>(failedEquipment);
        }

        // Legacy compatibility
        [System.Obsolete("Use SimulateEquipmentFailure() instead")]
        public void SimulateDeviceFailure(ProductionEquipmentBase equipment) =>
            SimulateEquipmentFailure(equipment);

        [System.Obsolete("Use RecoverEquipment() instead")]
        public void RecoverDevice(ProductionEquipmentBase equipment) =>
            RecoverEquipment(equipment);

        [System.Obsolete("Use RecoverAllEquipment() instead")]
        public void RecoverAllDevices() => RecoverAllEquipment();
    }
}
