using UnityEngine;
using UnityEngine.UI;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.Devices;
using System;

namespace FactoryDigitalTwin.UI
{
    /// <summary>
    /// Панель информации об оборудовании
    /// </summary>
    public class EquipmentInfoPanel : MonoBehaviour
    {
        [Header("UI Elements")]
        public Text equipmentNameText;
        public Text equipmentInfoText;
        public GameObject panel;

        [Header("Update Settings")]
        public float updateInterval = 0.5f;

        private ProductionEquipmentBase selectedEquipment;
        private float nextUpdateTime;

        public void ShowEquipmentInfo(ProductionEquipmentBase equipment)
        {
            if (equipment == null) return;

            selectedEquipment = equipment;

            if (equipmentNameText != null)
                equipmentNameText.text = $"⚙️ {equipment.equipmentData.equipmentName}";

            UpdateInfo();

            if (panel != null)
                panel.SetActive(true);
        }

        public void Hide()
        {
            if (panel != null)
                panel.SetActive(false);

            selectedEquipment = null;
        }

        void Update()
        {
            if (selectedEquipment != null && Time.time >= nextUpdateTime)
            {
                UpdateInfo();
                nextUpdateTime = Time.time + updateInterval;
            }
        }

        private void UpdateInfo()
        {
            if (selectedEquipment == null || equipmentInfoText == null) return;

            var eq = selectedEquipment.equipmentData;
            var metrics = eq.metrics;

            // Формируем детальную информацию
            string info = $"<b>Тип:</b> {GetEquipmentTypeName(eq.equipmentType)}\n";
            info += $"<b>ID машины:</b> {eq.machineId}\n";
            info += $"<b>Серийный номер:</b> {eq.serialNumber}\n";
            info += $"<b>Модель:</b> {eq.model}\n";
            info += $"<b>ПО:</b> {eq.softwareVersion}\n\n";

            info += $"<b>Расположение:</b> {eq.workstationArea}\n\n";

            info += "<b>📊 МЕТРИКИ:</b>\n";
            info += $"Загрузка двигателя: <color={GetColorForValue(metrics.motorLoad, 85f)}>{metrics.motorLoad:F1}%</color>\n";
            info += $"Буфер: <color={GetColorForValue(metrics.bufferFillLevel, 90f)}>{metrics.bufferFillLevel:F1}%</color>\n";
            info += $"Температура: <color={GetColorForValue(metrics.operatingTemperature, 80f)}>{metrics.operatingTemperature:F1}°C</color>\n";
            info += $"Производительность: {metrics.unitsPerMinute} ед/мин\n";
            info += $"Процент брака: <color={GetDefectColor(metrics.defectRate)}>{metrics.defectRate:F2}%</color>\n";
            info += $"OEE: <color={GetOEEColor(metrics.oeeScore)}>{metrics.oeeScore:F1}%</color>\n";
            info += $"Произведено: {metrics.unitsProduced} ед.\n";
            info += $"Энергопотребление: {metrics.powerConsumption:F1} кВт\n\n";

            info += $"<b>Статус:</b> <color={GetStatusColor(eq.status)}>{GetStatusName(eq.status)}</color>\n";
            info += $"<b>Время работы:</b> {FormatUptime(metrics.operationalTime)}\n";

            int connectedCount = selectedEquipment.connectedEquipmentIds?.Count ?? 0;
            info += $"<b>Соединения:</b> {connectedCount} активных\n";

            // Добавляем специфичную информацию оборудования
            string specificInfo = selectedEquipment.GetInfo();
            if (!string.IsNullOrEmpty(specificInfo))
            {
                // Извлекаем только специфичную часть после "Тип:"
                int typeIndex = specificInfo.IndexOf("\n\nТип:");
                if (typeIndex >= 0)
                {
                    info += specificInfo.Substring(typeIndex);
                }
            }

            equipmentInfoText.text = info;
        }

        private string GetEquipmentTypeName(EquipmentType type)
        {
            return type switch
            {
                EquipmentType.CNCMachine => "Станок ЧПУ",
                EquipmentType.ConveyorBelt => "Конвейер",
                EquipmentType.AssemblyLine => "Сборочная линия",
                EquipmentType.WeldingRobot => "Сварочный робот",
                EquipmentType.PressMachine => "Пресс",
                EquipmentType.QualityControl => "Контроль качества",
                EquipmentType.MaterialHandler => "Погрузчик",
                EquipmentType.PackagingMachine => "Упаковочная машина",
                _ => "Неизвестно"
            };
        }

        private string GetStatusName(EquipmentStatus status)
        {
            return status switch
            {
                EquipmentStatus.Active => "Активно",
                EquipmentStatus.Warning => "Предупреждение",
                EquipmentStatus.Critical => "Критическое",
                EquipmentStatus.Offline => "Оффлайн",
                EquipmentStatus.Maintenance => "Обслуживание",
                _ => "Неизвестно"
            };
        }

        private string GetStatusColor(EquipmentStatus status)
        {
            return status switch
            {
                EquipmentStatus.Active => "green",
                EquipmentStatus.Warning => "yellow",
                EquipmentStatus.Critical => "red",
                EquipmentStatus.Offline => "gray",
                EquipmentStatus.Maintenance => "orange",
                _ => "white"
            };
        }

        private string GetColorForValue(float value, float threshold)
        {
            if (value >= threshold) return "red";
            if (value >= threshold * 0.85f) return "yellow";
            return "green";
        }

        private string GetDefectColor(float defectRate)
        {
            if (defectRate >= 5f) return "red";
            if (defectRate >= 2f) return "yellow";
            return "green";
        }

        private string GetOEEColor(float oee)
        {
            if (oee >= 85f) return "green";
            if (oee >= 70f) return "yellow";
            return "red";
        }

        private string FormatUptime(long seconds)
        {
            TimeSpan time = TimeSpan.FromSeconds(seconds);
            if (time.TotalDays >= 1)
                return $"{time.Days}д {time.Hours}ч {time.Minutes}м";
            else if (time.TotalHours >= 1)
                return $"{time.Hours}ч {time.Minutes}м";
            else
                return $"{time.Minutes}м {time.Seconds}с";
        }

        // Legacy compatibility
        public Text deviceNameText
        {
            get => equipmentNameText;
            set => equipmentNameText = value;
        }

        public Text deviceInfoText
        {
            get => equipmentInfoText;
            set => equipmentInfoText = value;
        }

        [System.Obsolete("Use ShowEquipmentInfo() instead")]
        public void ShowDeviceInfo(ProductionEquipmentBase equipment) => ShowEquipmentInfo(equipment);
    }
}
