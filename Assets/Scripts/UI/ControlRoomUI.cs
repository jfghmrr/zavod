using UnityEngine;
using UnityEngine.UI;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.Monitoring;
using System.Collections.Generic;
using System.Linq;

namespace FactoryDigitalTwin.UI
{
    /// <summary>
    /// Главная панель управления Control Room
    /// Dashboard с KPI, событиями, управлением
    /// </summary>
    public class ControlRoomUI : MonoBehaviour
    {
        [Header("KPI Display")]
        public Text totalEquipmentText;
        public Text activeEquipmentText;
        public Text criticalEquipmentText;
        public Text factoryHealthText;
        public Image factoryHealthBar;

        [Header("Metrics Display")]
        public Text avgMotorLoadText;
        public Text avgBufferFillText;
        public Text avgTemperatureText;
        public Text productionRateText;
        public Text avgOEEText;
        public Text avgDefectRateText;
        public Text totalUnitsProducedText;

        // Legacy field names for backward compatibility
        [HideInInspector] public Text totalDevicesText;
        [HideInInspector] public Text activeDevicesText;
        [HideInInspector] public Text criticalDevicesText;
        [HideInInspector] public Text networkHealthText;
        [HideInInspector] public Image networkHealthBar;
        [HideInInspector] public Text avgCpuText;
        [HideInInspector] public Text avgMemoryText;
        [HideInInspector] public Text totalBandwidthText;

        [Header("Event Log")]
        public Transform eventLogContainer;
        public GameObject eventLogItemPrefab;
        public int maxLogItems = 50;

        [Header("Time Control")]
        public Text timeModeText;
        public Text currentTimeText;
        public Slider playbackSlider;
        public Text playbackSpeedText;

        [Header("Device List")]
        public Transform deviceListContainer;
        public GameObject deviceListItemPrefab;

        [Header("Update Settings")]
        public float updateInterval = 1f;

        private float nextUpdateTime;
        private List<GameObject> logItems = new List<GameObject>();
        private List<GameObject> deviceItems = new List<GameObject>();

        void Start()
        {
            Initialize();
            SubscribeToEvents();
        }

        void Update()
        {
            if (Time.time >= nextUpdateTime)
            {
                UpdateDisplay();
                nextUpdateTime = Time.time + updateInterval;
            }

            UpdateTimeDisplay();
        }

        /// <summary>
        /// Инициализация UI
        /// </summary>
        private void Initialize()
        {
            if (playbackSlider != null)
            {
                playbackSlider.onValueChanged.AddListener(OnPlaybackSliderChanged);
            }

            UpdateDisplay();
        }

        /// <summary>
        /// Подписка на события системы
        /// </summary>
        private void SubscribeToEvents()
        {
            // Подписка на alerts
            AlertSystem.Instance.OnAlertCreated += OnAlertCreated;

            // Подписка на изменения времени
            TimeController.Instance.OnTimeModeChanged += OnTimeModeChanged;
            TimeController.Instance.OnPlaybackSpeedChanged += OnPlaybackSpeedChanged;
        }

        /// <summary>
        /// Обновить весь дисплей
        /// </summary>
        private void UpdateDisplay()
        {
            UpdateKPIDisplay();
            UpdateMetricsDisplay();
            UpdateDeviceList();
        }

        /// <summary>
        /// Обновить KPI панель
        /// </summary>
        private void UpdateKPIDisplay()
        {
            var stats = DataProvider.Instance.GetProductionStatistics();

            // New field names
            if (totalEquipmentText != null)
                totalEquipmentText.text = stats.totalEquipment.ToString();

            if (activeEquipmentText != null)
                activeEquipmentText.text = $"<color=green>{stats.activeEquipment}</color>";

            if (criticalEquipmentText != null)
                criticalEquipmentText.text = $"<color=red>{stats.criticalEquipment}</color>";

            if (factoryHealthText != null)
                factoryHealthText.text = $"{stats.factoryHealth:F0}%";

            if (factoryHealthBar != null)
            {
                factoryHealthBar.fillAmount = stats.factoryHealth / 100f;
                factoryHealthBar.color = GetHealthColor(stats.factoryHealth);
            }

            // Legacy field names fallback
            if (totalDevicesText != null)
                totalDevicesText.text = stats.totalEquipment.ToString();

            if (activeDevicesText != null)
                activeDevicesText.text = $"<color=green>{stats.activeEquipment}</color>";

            if (criticalDevicesText != null)
                criticalDevicesText.text = $"<color=red>{stats.criticalEquipment}</color>";

            if (networkHealthText != null)
                networkHealthText.text = $"{stats.factoryHealth:F0}%";

            if (networkHealthBar != null)
            {
                networkHealthBar.fillAmount = stats.factoryHealth / 100f;
                networkHealthBar.color = GetHealthColor(stats.factoryHealth);
            }
        }

        /// <summary>
        /// Обновить метрики производства
        /// </summary>
        private void UpdateMetricsDisplay()
        {
            var stats = DataProvider.Instance.GetProductionStatistics();

            // New field names
            if (avgMotorLoadText != null)
                avgMotorLoadText.text = $"{stats.avgMotorLoad:F1}%";

            if (avgBufferFillText != null)
                avgBufferFillText.text = $"{stats.avgBufferFill:F1}%";

            if (avgTemperatureText != null)
                avgTemperatureText.text = $"{stats.avgTemperature:F1}°C";

            if (productionRateText != null)
                productionRateText.text = $"↓{stats.totalInputRate:F0} ↑{stats.totalOutputRate:F0} ед/мин";

            if (avgOEEText != null)
                avgOEEText.text = $"OEE: {stats.avgOEE:F1}%";

            if (avgDefectRateText != null)
                avgDefectRateText.text = $"Брак: {stats.avgDefectRate:F2}%";

            if (totalUnitsProducedText != null)
                totalUnitsProducedText.text = $"Произведено: {stats.totalUnitsProduced} ед.";

            // Legacy field names fallback
            if (avgCpuText != null)
                avgCpuText.text = $"{stats.avgMotorLoad:F1}%";

            if (avgMemoryText != null)
                avgMemoryText.text = $"{stats.avgBufferFill:F1}%";

            if (totalBandwidthText != null)
                totalBandwidthText.text = $"↓{stats.totalInputRate:F0} ↑{stats.totalOutputRate:F0} ед/мин";
        }

        /// <summary>
        /// Обновить список оборудования
        /// </summary>
        private void UpdateDeviceList()
        {
            if (deviceListContainer == null || deviceListItemPrefab == null) return;

            // Очищаем старый список
            foreach (var item in deviceItems)
            {
                if (item != null) Destroy(item);
            }
            deviceItems.Clear();

            // Получаем оборудование
            var equipment = DataProvider.Instance.GetAllEquipment();

            // Создаём элементы списка
            foreach (var eq in equipment.Take(20)) // Ограничиваем 20
            {
                GameObject item = Instantiate(deviceListItemPrefab, deviceListContainer);

                // Настраиваем текст
                var text = item.GetComponentInChildren<Text>();
                if (text != null)
                {
                    string statusColor = eq.equipmentData.status switch
                    {
                        EquipmentStatus.Active => "green",
                        EquipmentStatus.Warning => "yellow",
                        EquipmentStatus.Critical => "red",
                        _ => "gray"
                    };

                    text.text = $"<color={statusColor}>●</color> {eq.equipmentData.equipmentName}";
                }

                deviceItems.Add(item);
            }
        }

        /// <summary>
        /// Обновить отображение времени
        /// </summary>
        private void UpdateTimeDisplay()
        {
            if (currentTimeText != null)
            {
                currentTimeText.text = TimeController.Instance.GetCurrentTime().ToString("HH:mm:ss");
            }

            if (playbackSlider != null &&
                (TimeController.Instance.currentMode == TimeMode.Playback ||
                 TimeController.Instance.currentMode == TimeMode.Paused))
            {
                playbackSlider.SetValueWithoutNotify(TimeController.Instance.GetPlaybackPosition());
            }
        }

        /// <summary>
        /// Callback при создании alert
        /// </summary>
        private void OnAlertCreated(Alert alert)
        {
            AddLogEntry(alert);
        }

        /// <summary>
        /// Добавить запись в лог
        /// </summary>
        private void AddLogEntry(Alert alert)
        {
            if (eventLogContainer == null || eventLogItemPrefab == null) return;

            GameObject logItem = Instantiate(eventLogItemPrefab, eventLogContainer);
            logItem.transform.SetAsFirstSibling(); // Новые сверху

            var text = logItem.GetComponentInChildren<Text>();
            if (text != null)
            {
                string priorityColor = alert.priority switch
                {
                    AlertPriority.Critical => "red",
                    AlertPriority.High => "orange",
                    AlertPriority.Medium => "yellow",
                    _ => "white"
                };

                text.text = $"<color={priorityColor}>[{alert.timestamp:HH:mm:ss}]</color> " +
                           $"<b>{alert.equipmentName}:</b> {alert.title}";
            }

            logItems.Add(logItem);

            // Ограничиваем количество
            if (logItems.Count > maxLogItems)
            {
                var oldItem = logItems[0];
                logItems.RemoveAt(0);
                if (oldItem != null) Destroy(oldItem);
            }
        }

        /// <summary>
        /// Callback изменения режима времени
        /// </summary>
        private void OnTimeModeChanged(TimeMode mode)
        {
            if (timeModeText != null)
            {
                timeModeText.text = mode.ToString().ToUpper();
            }

            if (playbackSlider != null)
            {
                playbackSlider.interactable = (mode == TimeMode.Playback || mode == TimeMode.Paused);
            }
        }

        /// <summary>
        /// Callback изменения скорости воспроизведения
        /// </summary>
        private void OnPlaybackSpeedChanged(float speed)
        {
            if (playbackSpeedText != null)
            {
                playbackSpeedText.text = $"x{speed:F1}";
            }
        }

        /// <summary>
        /// Callback изменения slider
        /// </summary>
        private void OnPlaybackSliderChanged(float value)
        {
            if (TimeController.Instance.currentMode == TimeMode.Playback ||
                TimeController.Instance.currentMode == TimeMode.Paused)
            {
                TimeController.Instance.SetPlaybackPosition(value);
            }
        }

        /// <summary>
        /// Получить цвет здоровья сети
        /// </summary>
        private Color GetHealthColor(float health)
        {
            if (health >= 80f) return Color.green;
            if (health >= 50f) return Color.yellow;
            return Color.red;
        }

        /// <summary>
        /// UI кнопки управления
        /// </summary>
        public void OnLiveModeButton()
        {
            TimeController.Instance.SetLiveMode();
        }

        public void OnPauseButton()
        {
            TimeController.Instance.Pause();
        }

        public void OnPlayButton()
        {
            if (TimeController.Instance.currentMode == TimeMode.Paused)
            {
                TimeController.Instance.Resume();
            }
        }

        public void OnSpeedUpButton()
        {
            float newSpeed = TimeController.Instance.playbackSpeed * 2f;
            TimeController.Instance.SetPlaybackSpeed(newSpeed);
        }

        public void OnSpeedDownButton()
        {
            float newSpeed = TimeController.Instance.playbackSpeed * 0.5f;
            TimeController.Instance.SetPlaybackSpeed(newSpeed);
        }

        public void OnClearAlertsButton()
        {
            AlertSystem.Instance.ClearAllAlerts();

            // Очищаем визуальный лог
            foreach (var item in logItems)
            {
                if (item != null) Destroy(item);
            }
            logItems.Clear();
        }

        void OnDestroy()
        {
            // Отписываемся
            if (AlertSystem.Instance != null)
                AlertSystem.Instance.OnAlertCreated -= OnAlertCreated;

            if (TimeController.Instance != null)
            {
                TimeController.Instance.OnTimeModeChanged -= OnTimeModeChanged;
                TimeController.Instance.OnPlaybackSpeedChanged -= OnPlaybackSpeedChanged;
            }
        }
    }
}
