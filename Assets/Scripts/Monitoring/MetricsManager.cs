using UnityEngine;
using FactoryDigitalTwin.Core;
using System.Collections.Generic;
using System.Linq;

namespace FactoryDigitalTwin.Monitoring
{
    /// <summary>
    /// Менеджер для анализа и агрегации метрик
    /// </summary>
    public class MetricsManager : MonoBehaviour
    {
        private static MetricsManager instance;
        public static MetricsManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("MetricsManager");
                    instance = go.AddComponent<MetricsManager>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        [Header("Thresholds")]
        [Tooltip("Порог предупреждения для CPU (%)")]
        [Range(0f, 100f)]
        public float cpuWarningThreshold = 80f;

        [Tooltip("Порог критического состояния для CPU (%)")]
        [Range(0f, 100f)]
        public float cpuCriticalThreshold = 90f;

        [Tooltip("Порог предупреждения для памяти (%)")]
        [Range(0f, 100f)]
        public float memoryWarningThreshold = 85f;

        [Tooltip("Порог критического состояния для памяти (%)")]
        [Range(0f, 100f)]
        public float memoryCriticalThreshold = 95f;

        [Tooltip("Порог предупреждения для температуры (°C)")]
        public float temperatureWarningThreshold = 70f;

        [Tooltip("Порог критического состояния для температуры (°C)")]
        public float temperatureCriticalThreshold = 80f;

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
        /// Проверить метрики на превышение порогов
        /// </summary>
        public void CheckMetricsThresholds(ProductionMetrics metrics, string deviceId, string deviceName)
        {
            // Проверка CPU
            if (metrics.motorLoad >= cpuCriticalThreshold)
            {
                AlertSystem.Instance.CreateAlert(
                    deviceId, deviceName, AlertPriority.Critical,
                    "Критическая загрузка CPU",
                    $"CPU: {metrics.motorLoad:F1}% (порог: {cpuCriticalThreshold}%)"
                );
            }
            else if (metrics.motorLoad >= cpuWarningThreshold)
            {
                AlertSystem.Instance.CreateAlert(
                    deviceId, deviceName, AlertPriority.High,
                    "Высокая загрузка CPU",
                    $"CPU: {metrics.motorLoad:F1}% (порог: {cpuWarningThreshold}%)"
                );
            }

            // Проверка памяти
            if (metrics.bufferFillLevel >= memoryCriticalThreshold)
            {
                AlertSystem.Instance.CreateAlert(
                    deviceId, deviceName, AlertPriority.Critical,
                    "Критическое использование памяти",
                    $"RAM: {metrics.bufferFillLevel:F1}% (порог: {memoryCriticalThreshold}%)"
                );
            }
            else if (metrics.bufferFillLevel >= memoryWarningThreshold)
            {
                AlertSystem.Instance.CreateAlert(
                    deviceId, deviceName, AlertPriority.High,
                    "Высокое использование памяти",
                    $"RAM: {metrics.bufferFillLevel:F1}% (порог: {memoryWarningThreshold}%)"
                );
            }

            // Проверка температуры
            if (metrics.operatingTemperature >= temperatureCriticalThreshold)
            {
                AlertSystem.Instance.CreateAlert(
                    deviceId, deviceName, AlertPriority.Critical,
                    "Критическая температура",
                    $"Температура: {metrics.operatingTemperature:F1}°C (порог: {temperatureCriticalThreshold}°C)"
                );
            }
            else if (metrics.operatingTemperature >= temperatureWarningThreshold)
            {
                AlertSystem.Instance.CreateAlert(
                    deviceId, deviceName, AlertPriority.Medium,
                    "Повышенная температура",
                    $"Температура: {metrics.operatingTemperature:F1}°C (порог: {temperatureWarningThreshold}°C)"
                );
            }
        }

        /// <summary>
        /// Рассчитать средние метрики для списка
        /// </summary>
        public ProductionMetrics CalculateAverageMetrics(List<ProductionMetrics> metricsList)
        {
            if (metricsList == null || metricsList.Count == 0)
                return new ProductionMetrics();

            ProductionMetrics avg = new ProductionMetrics
            {
                motorLoad = metricsList.Average(m => m.motorLoad),
                bufferFillLevel = metricsList.Average(m => m.bufferFillLevel),
                operatingTemperature = metricsList.Average(m => m.operatingTemperature),
                inputRate = metricsList.Average(m => m.inputRate),
                outputRate = metricsList.Average(m => m.outputRate),
                unitsPerMinute = (int)metricsList.Average(m => m.unitsPerMinute),
                defectRate = metricsList.Average(m => m.defectRate),
                cycleTime = metricsList.Average(m => m.cycleTime),
                activeProductionLines = (int)metricsList.Average(m => m.activeProductionLines),
                defectCount = (int)metricsList.Average(m => m.defectCount),
                lastUpdate = System.DateTime.Now
            };

            return avg;
        }

        /// <summary>
        /// Получить максимальные значения метрик
        /// </summary>
        public ProductionMetrics GetMaxMetrics(List<ProductionMetrics> metricsList)
        {
            if (metricsList == null || metricsList.Count == 0)
                return new ProductionMetrics();

            ProductionMetrics max = new ProductionMetrics
            {
                motorLoad = metricsList.Max(m => m.motorLoad),
                bufferFillLevel = metricsList.Max(m => m.bufferFillLevel),
                operatingTemperature = metricsList.Max(m => m.operatingTemperature),
                inputRate = metricsList.Max(m => m.inputRate),
                outputRate = metricsList.Max(m => m.outputRate),
                unitsPerMinute = metricsList.Max(m => m.unitsPerMinute),
                defectRate = metricsList.Max(m => m.defectRate),
                cycleTime = metricsList.Max(m => m.cycleTime),
                activeProductionLines = metricsList.Max(m => m.activeProductionLines),
                defectCount = metricsList.Max(m => m.defectCount),
                lastUpdate = System.DateTime.Now
            };

            return max;
        }

        /// <summary>
        /// Получить минимальные значения метрик
        /// </summary>
        public ProductionMetrics GetMinMetrics(List<ProductionMetrics> metricsList)
        {
            if (metricsList == null || metricsList.Count == 0)
                return new ProductionMetrics();

            ProductionMetrics min = new ProductionMetrics
            {
                motorLoad = metricsList.Min(m => m.motorLoad),
                bufferFillLevel = metricsList.Min(m => m.bufferFillLevel),
                operatingTemperature = metricsList.Min(m => m.operatingTemperature),
                inputRate = metricsList.Min(m => m.inputRate),
                outputRate = metricsList.Min(m => m.outputRate),
                unitsPerMinute = metricsList.Min(m => m.unitsPerMinute),
                defectRate = metricsList.Min(m => m.defectRate),
                cycleTime = metricsList.Min(m => m.cycleTime),
                activeProductionLines = metricsList.Min(m => m.activeProductionLines),
                defectCount = metricsList.Min(m => m.defectCount),
                lastUpdate = System.DateTime.Now
            };

            return min;
        }

        /// <summary>
        /// Рассчитать здоровье сети (0-100%)
        /// </summary>
        public float CalculateNetworkHealth(List<ProductionMetrics> metricsList)
        {
            if (metricsList == null || metricsList.Count == 0)
                return 100f;

            float avgCpu = metricsList.Average(m => m.motorLoad);
            float avgMemory = metricsList.Average(m => m.bufferFillLevel);
            float avgTemp = metricsList.Average(m => m.operatingTemperature);
            float avgPacketLoss = metricsList.Average(m => m.defectRate);

            // Рассчитываем здоровье как среднее от инвертированных метрик
            float cpuHealth = Mathf.Clamp(100f - avgCpu, 0f, 100f);
            float memoryHealth = Mathf.Clamp(100f - avgMemory, 0f, 100f);
            float tempHealth = Mathf.Clamp(100f - (avgTemp / 100f * 100f), 0f, 100f);
            float packetLossHealth = Mathf.Clamp(100f - avgPacketLoss * 10f, 0f, 100f);

            float overallHealth = (cpuHealth + memoryHealth + tempHealth + packetLossHealth) / 4f;
            return overallHealth;
        }

        /// <summary>
        /// Предсказать будущую загрузку на основе тренда
        /// </summary>
        public float PredictFutureLoad(List<ProductionMetrics> metricsList, System.Func<ProductionMetrics, float> selector, int minutesAhead = 10)
        {
            if (metricsList == null || metricsList.Count < 2)
                return 0f;

            // Простая линейная регрессия для предсказания
            var values = metricsList.Select(selector).ToList();
            float sum = values.Sum();
            float avg = sum / values.Count;

            // Расчет тренда (упрощенный)
            float trend = (values[values.Count - 1] - values[0]) / values.Count;
            float prediction = values[values.Count - 1] + (trend * minutesAhead);

            return Mathf.Clamp(prediction, 0f, 100f);
        }

        /// <summary>
        /// Обнаружить аномалии в метриках
        /// </summary>
        public bool DetectAnomaly(ProductionMetrics current, List<ProductionMetrics> history)
        {
            if (history == null || history.Count < 10)
                return false;

            // Рассчитываем среднее и стандартное отклонение
            float avgCpu = history.Average(m => m.motorLoad);
            float stdDevCpu = CalculateStandardDeviation(history.Select(m => m.motorLoad).ToList());

            // Аномалия если значение отличается больше чем на 2 стандартных отклонения
            if (Mathf.Abs(current.motorLoad - avgCpu) > stdDevCpu * 2f)
                return true;

            return false;
        }

        private float CalculateStandardDeviation(List<float> values)
        {
            float avg = values.Average();
            float sumOfSquares = values.Sum(v => (v - avg) * (v - avg));
            return Mathf.Sqrt(sumOfSquares / values.Count);
        }
    }
}
