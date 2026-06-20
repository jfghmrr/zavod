using UnityEngine;
using FactoryDigitalTwin.Core;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Devices
{
    /// <summary>
    /// Базовый MonoBehaviour компонент для всего производственного оборудования.
    /// Управляет визуализацией, обновлением метрик и проверкой критических состояний.
    /// </summary>
    /// <remarks>
    /// Все конкретные типы оборудования (станки, конвейеры, роботы) наследуются от этого класса.
    /// Класс автоматически обновляет метрики каждые <see cref="metricsUpdateInterval"/> секунд.
    /// </remarks>
    [RequireComponent(typeof(MeshRenderer))]
    public abstract class ProductionEquipmentBase : MonoBehaviour
    {
        [Header("Equipment Data")]
        public ProductionEquipment equipmentData;

        [Header("Visual Settings")]
        public Material normalMaterial;
        public Material warningMaterial;
        public Material criticalMaterial;
        public Material offlineMaterial;

        [Header("Connections")]
        public List<string> connectedEquipmentIds = new List<string>();

        protected MeshRenderer meshRenderer;
        protected Color currentColor;

        [Header("Update Settings")]
        [Tooltip("Интервал обновления метрик в секундах")]
        public float metricsUpdateInterval = 2f;

        private float nextUpdateTime;

        protected virtual void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();

            if (equipmentData == null)
            {
                InitializeDeviceData();
            }

            equipmentData.position = transform.position;
        }

        protected virtual void Start()
        {
            UpdateVisuals();
        }

        protected virtual void Update()
        {
            if (Time.time >= nextUpdateTime)
            {
                UpdateMetrics();
                equipmentData.UpdateStatus();
                UpdateVisuals();
                CheckForAlerts();

                nextUpdateTime = Time.time + metricsUpdateInterval;
            }
        }

        /// <summary>
        /// Инициализация данных оборудования (переопределяется в наследниках)
        /// </summary>
        protected abstract void InitializeDeviceData();

        /// <summary>
        /// Обновление метрик оборудования
        /// </summary>
        protected virtual void UpdateMetrics()
        {
            // В реальной системе здесь будет запрос к SCADA/MES системе
            // Для демонстрации генерируем случайные метрики
            equipmentData.metrics.GenerateRandomMetrics();
        }

        /// <summary>
        /// Обновление визуального представления оборудования
        /// </summary>
        protected virtual void UpdateVisuals()
        {
            if (meshRenderer == null) return;

            Material targetMaterial = GetMaterialForStatus(equipmentData.status);
            if (targetMaterial != null && meshRenderer.material != targetMaterial)
            {
                meshRenderer.material = targetMaterial;
            }

            // Можно добавить анимацию или другие визуальные эффекты
            UpdateStatusIndicator();
        }

        /// <summary>
        /// Получить материал для текущего статуса
        /// </summary>
        protected Material GetMaterialForStatus(EquipmentStatus status)
        {
            return status switch
            {
                EquipmentStatus.Active => normalMaterial,
                EquipmentStatus.Warning => warningMaterial,
                EquipmentStatus.Critical => criticalMaterial,
                EquipmentStatus.Offline => offlineMaterial,
                EquipmentStatus.Maintenance => offlineMaterial,
                _ => normalMaterial
            };
        }

        /// <summary>
        /// Обновить индикатор статуса (можно использовать для LED индикатора)
        /// </summary>
        protected virtual void UpdateStatusIndicator()
        {
            // Находим индикатор статуса (если он есть)
            Transform indicator = transform.Find("StatusIndicator");
            if (indicator != null)
            {
                Renderer indicatorRenderer = indicator.GetComponent<Renderer>();
                if (indicatorRenderer != null)
                {
                    Material indicatorMat = indicatorRenderer.material;

                    // Устанавливаем цвет индикатора в соответствии со статусом
                    Color indicatorColor = equipmentData.status switch
                    {
                        EquipmentStatus.Active => new Color(0.2f, 1f, 0.3f), // Зеленый
                        EquipmentStatus.Warning => new Color(1f, 0.6f, 0f), // Оранжевый
                        EquipmentStatus.Critical => new Color(1f, 0.1f, 0.1f), // Красный
                        EquipmentStatus.Offline => new Color(0.3f, 0.3f, 0.3f), // Серый
                        _ => new Color(0.5f, 0.5f, 0.5f)
                    };

                    indicatorMat.color = indicatorColor;

                    // Добавляем эмиссию для свечения
                    if (equipmentData.status != EquipmentStatus.Offline)
                    {
                        indicatorMat.EnableKeyword("_EMISSION");

                        // Мигание для критического статуса
                        if (equipmentData.status == EquipmentStatus.Critical)
                        {
                            float pulse = Mathf.PingPong(Time.time * 2f, 1f);
                            indicatorMat.SetColor("_EmissionColor", indicatorColor * pulse * 3f);
                        }
                        else
                        {
                            indicatorMat.SetColor("_EmissionColor", indicatorColor * 2f);
                        }
                    }
                    else
                    {
                        indicatorMat.DisableKeyword("_EMISSION");
                    }
                }
            }
        }

        /// <summary>
        /// Проверка критических метрик и создание уведомлений
        /// </summary>
        protected virtual void CheckForAlerts()
        {
            if (equipmentData.metrics.motorLoad > 90f)
            {
                AlertSystem.Instance.CreateAlert(
                    equipmentData.equipmentId,
                    equipmentData.equipmentName,
                    AlertPriority.High,
                    "Перегрузка двигателя",
                    $"Загрузка двигателя: {equipmentData.metrics.motorLoad:F1}%"
                );
            }

            if (equipmentData.metrics.operatingTemperature > 80f)
            {
                AlertSystem.Instance.CreateAlert(
                    equipmentData.equipmentId,
                    equipmentData.equipmentName,
                    AlertPriority.Critical,
                    "Перегрев оборудования",
                    $"Температура оборудования: {equipmentData.metrics.operatingTemperature:F1}°C"
                );
            }

            if (equipmentData.metrics.defectRate > 2f)
            {
                AlertSystem.Instance.CreateAlert(
                    equipmentData.equipmentId,
                    equipmentData.equipmentName,
                    AlertPriority.High,
                    "Критический уровень брака",
                    $"Процент брака: {equipmentData.metrics.defectRate:F2}%"
                );
            }
        }

        /// <summary>
        /// Добавить соединение с другим оборудованием
        /// </summary>
        public virtual void AddConnection(string equipmentId)
        {
            if (!connectedEquipmentIds.Contains(equipmentId))
            {
                connectedEquipmentIds.Add(equipmentId);
            }
        }

        /// <summary>
        /// Удалить соединение с оборудованием
        /// </summary>
        public virtual void RemoveConnection(string equipmentId)
        {
            connectedEquipmentIds.Remove(equipmentId);
        }

        /// <summary>
        /// Установить оборудование в режим обслуживания
        /// </summary>
        public virtual void SetMaintenance(bool enabled)
        {
            equipmentData.status = enabled ? EquipmentStatus.Maintenance : EquipmentStatus.Active;
            if (enabled)
            {
                equipmentData.lastMaintenanceDate = System.DateTime.Now;
            }
            UpdateVisuals();
        }

        /// <summary>
        /// Симуляция отказа оборудования
        /// </summary>
        public virtual void SimulateFailure()
        {
            equipmentData.status = EquipmentStatus.Offline;
            AlertSystem.Instance.CreateAlert(
                equipmentData.equipmentId,
                equipmentData.equipmentName,
                AlertPriority.Critical,
                "Оборудование остановлено",
                "Оборудование перестало отвечать"
            );
            UpdateVisuals();
        }

        /// <summary>
        /// Восстановление оборудования после отказа
        /// </summary>
        public virtual void Recover()
        {
            equipmentData.status = EquipmentStatus.Active;
            UpdateVisuals();
        }

        /// <summary>
        /// Получить информацию об оборудовании для UI
        /// </summary>
        public virtual string GetInfo()
        {
            return equipmentData.GetDescription() +
                   $"\n\nЗагрузка двигателя: {equipmentData.metrics.motorLoad:F1}%" +
                   $"\nЗаполнение буфера: {equipmentData.metrics.bufferFillLevel:F1}%" +
                   $"\nТемпература: {equipmentData.metrics.operatingTemperature:F1}°C" +
                   $"\nСоединения: {equipmentData.metrics.activeProductionLines}";
        }

        protected virtual void OnDrawGizmos()
        {
            // Отрисовка соединений в редакторе
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }
    }
}
