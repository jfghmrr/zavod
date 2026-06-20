using System;
using UnityEngine;

namespace FactoryDigitalTwin.Core
{
    /// <summary>
    /// Метрики производительности производственного оборудования
    /// </summary>
    [Serializable]
    public class ProductionMetrics
    {
        [Header("Основные метрики")]
        [Tooltip("Загрузка двигателя в процентах (0-100)")]
        [Range(0f, 100f)]
        public float motorLoad;

        [Tooltip("Заполнение буфера в процентах (0-100)")]
        [Range(0f, 100f)]
        public float bufferFillLevel;

        [Tooltip("Рабочая температура в градусах Цельсия")]
        public float operatingTemperature;

        [Header("Производственные метрики")]
        [Tooltip("Входной поток в единицах/мин")]
        public float inputRate;

        [Tooltip("Выходной поток в единицах/мин")]
        public float outputRate;

        [Tooltip("Количество единиц в минуту")]
        public int unitsPerMinute;

        [Tooltip("Процент брака")]
        [Range(0f, 100f)]
        public float defectRate;

        [Tooltip("Время цикла в секундах")]
        public float cycleTime;

        [Header("Статистика")]
        [Tooltip("Время работы оборудования в секундах")]
        public long operationalTime;

        [Tooltip("Количество активных производственных линий")]
        public int activeProductionLines;

        [Tooltip("Количество брака")]
        public int defectCount;

        [Header("Дополнительные метрики")]
        [Tooltip("Общая эффективность оборудования (OEE) в процентах")]
        [Range(0f, 100f)]
        public float oeeScore;

        [Tooltip("Произведено единиц за день")]
        public int unitsProduced;

        [Tooltip("Потребление энергии в кВт")]
        public float powerConsumption;

        [Tooltip("Уровень вибрации в мм/с")]
        public float vibrationLevel;

        /// <summary>
        /// Время последнего обновления метрик
        /// </summary>
        public DateTime lastUpdate;

        public ProductionMetrics()
        {
            lastUpdate = DateTime.Now;
        }

        /// <summary>
        /// Проверяет, находятся ли метрики в нормальном диапазоне
        /// </summary>
        public bool IsHealthy()
        {
            return motorLoad < 85f &&
                   bufferFillLevel < 90f &&
                   operatingTemperature < 80f &&
                   defectRate < 2f;
        }

        /// <summary>
        /// Получить общий статус на основе метрик
        /// </summary>
        public EquipmentStatus GetStatus()
        {
            if (motorLoad > 95f || bufferFillLevel > 95f || operatingTemperature > 90f || defectRate > 5f)
                return EquipmentStatus.Critical;

            if (motorLoad > 85f || bufferFillLevel > 90f || operatingTemperature > 80f || defectRate > 2f)
                return EquipmentStatus.Warning;

            return EquipmentStatus.Active;
        }

        /// <summary>
        /// Генерирует случайные метрики для тестирования
        /// </summary>
        public void GenerateRandomMetrics()
        {
            motorLoad = UnityEngine.Random.Range(10f, 95f);
            bufferFillLevel = UnityEngine.Random.Range(20f, 90f);
            operatingTemperature = UnityEngine.Random.Range(35f, 85f);
            inputRate = UnityEngine.Random.Range(10f, 100f);
            outputRate = UnityEngine.Random.Range(10f, 100f);
            unitsPerMinute = UnityEngine.Random.Range(10, 150);
            defectRate = UnityEngine.Random.Range(0f, 3f);
            cycleTime = UnityEngine.Random.Range(5f, 60f);
            activeProductionLines = UnityEngine.Random.Range(1, 10);
            defectCount = UnityEngine.Random.Range(0, 15);
            oeeScore = UnityEngine.Random.Range(70f, 98f);
            unitsProduced = UnityEngine.Random.Range(100, 2000);
            powerConsumption = UnityEngine.Random.Range(5f, 150f);
            vibrationLevel = UnityEngine.Random.Range(0.5f, 8f);
            lastUpdate = DateTime.Now;
        }
    }
}
