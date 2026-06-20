using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Utils
{
    /// <summary>
    /// Вспомогательные функции для производственных расчетов и форматирования
    /// </summary>
    public static class Utils
    {
        // ═══════════════════════════════════════
        // Production-specific methods
        // ═══════════════════════════════════════

        /// <summary>
        /// Рассчитать OEE (Overall Equipment Effectiveness)
        /// </summary>
        /// <param name="availability">Доступность оборудования (0-100%)</param>
        /// <param name="performance">Производительность (0-100%)</param>
        /// <param name="quality">Качество (0-100%)</param>
        /// <returns>OEE значение (0-100%)</returns>
        public static float CalculateOEE(float availability, float performance, float quality)
        {
            // OEE = Availability × Performance × Quality
            return (availability / 100f) * (performance / 100f) * (quality / 100f) * 100f;
        }

        /// <summary>
        /// Форматировать производительность
        /// </summary>
        public static string FormatProductionRate(float rate)
        {
            if (rate >= 1000f)
                return $"{rate / 1000f:F2}K ед/мин";
            return $"{rate:F0} ед/мин";
        }

        /// <summary>
        /// Форматировать время работы
        /// </summary>
        public static string FormatUptime(long seconds)
        {
            if (seconds < 60)
                return $"{seconds}с";

            long minutes = seconds / 60;
            if (minutes < 60)
                return $"{minutes}м";

            long hours = minutes / 60;
            long remainingMinutes = minutes % 60;

            if (hours < 24)
                return $"{hours}ч {remainingMinutes}м";

            long days = hours / 24;
            long remainingHours = hours % 24;
            return $"{days}д {remainingHours}ч";
        }

        /// <summary>
        /// Форматировать энергопотребление
        /// </summary>
        public static string FormatPowerConsumption(float kW)
        {
            if (kW >= 1000f)
                return $"{kW / 1000f:F2} МВт";
            return $"{kW:F1} кВт";
        }

        /// <summary>
        /// Получить иконку для типа оборудования (эмодзи)
        /// </summary>
        public static string GetEquipmentTypeIcon(EquipmentType type)
        {
            return type switch
            {
                EquipmentType.CNCMachine => "🔧",
                EquipmentType.ConveyorBelt => "📦",
                EquipmentType.AssemblyLine => "🏭",
                EquipmentType.WeldingRobot => "🤖",
                EquipmentType.PressMachine => "⚙️",
                EquipmentType.QualityControl => "🔍",
                EquipmentType.MaterialHandler => "🚜",
                EquipmentType.PackagingMachine => "📦",
                _ => "❓"
            };
        }

        /// <summary>
        /// Получить цвет для статуса оборудования
        /// </summary>
        public static Color GetStatusColor(EquipmentStatus status)
        {
            return status switch
            {
                EquipmentStatus.Active => new Color(0.2f, 0.8f, 0.2f),    // Зеленый
                EquipmentStatus.Idle => new Color(0.6f, 0.6f, 0.6f),      // Серый
                EquipmentStatus.Warning => new Color(1f, 0.8f, 0f),       // Желтый
                EquipmentStatus.Critical => new Color(1f, 0.3f, 0.2f),    // Красный
                EquipmentStatus.Maintenance => new Color(0.4f, 0.6f, 1f), // Синий
                EquipmentStatus.Offline => new Color(0.3f, 0.3f, 0.3f),   // Темно-серый
                _ => Color.white
            };
        }

        /// <summary>
        /// Получить цвет для уровня брака
        /// </summary>
        public static Color GetDefectRateColor(float defectRate)
        {
            if (defectRate >= 5f) return new Color(1f, 0.2f, 0.2f);  // Критический
            if (defectRate >= 2f) return new Color(1f, 0.8f, 0f);    // Предупреждение
            if (defectRate >= 1f) return new Color(1f, 1f, 0.6f);    // Внимание
            return new Color(0.2f, 0.8f, 0.2f);                       // Хорошо
        }

        /// <summary>
        /// Получить цвет для OEE
        /// </summary>
        public static Color GetOEEColor(float oee)
        {
            if (oee >= 85f) return new Color(0.2f, 0.8f, 0.2f);      // Отлично
            if (oee >= 70f) return new Color(0.6f, 0.8f, 0.3f);      // Хорошо
            if (oee >= 50f) return new Color(1f, 0.8f, 0f);          // Приемлемо
            return new Color(1f, 0.3f, 0.2f);                         // Плохо
        }

        // ═══════════════════════════════════════
        // Legacy network methods (backward compatibility)
        // ═══════════════════════════════════════

        /// <summary>
        /// Форматировать байты (legacy)
        /// </summary>
        public static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;

            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }

            return $"{len:0.##} {sizes[order]}";
        }

        /// <summary>
        /// Форматировать полосу пропускания (legacy)
        /// </summary>
        public static string FormatBandwidth(float mbps)
        {
            if (mbps >= 1000f)
                return $"{mbps / 1000f:F2} Гбит/с";
            return $"{mbps:F2} Мбит/с";
        }

        /// <summary>
        /// Получить цвет для процента (универсальный)
        /// </summary>
        public static Color GetColorForPercentage(float percentage, bool inverse = false)
        {
            if (inverse) percentage = 100f - percentage;

            if (percentage >= 90f) return Color.red;
            if (percentage >= 70f) return Color.yellow;
            return Color.green;
        }
    }
}

