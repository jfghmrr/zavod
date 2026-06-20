using System;
using UnityEngine;

namespace FactoryDigitalTwin.Core
{
    /// <summary>
    /// Режимы работы времени
    /// </summary>
    public enum TimeMode
    {
        Live,      // Реальное время
        Paused,    // Пауза
        Playback   // Воспроизведение исторических данных
    }

    /// <summary>
    /// Глобальный контроллер времени для системы
    /// Управляет режимами: LIVE / PAUSE / PLAYBACK
    /// </summary>
    public class TimeController : MonoBehaviour
    {
        private static TimeController instance;
        public static TimeController Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("TimeController");
                    instance = go.AddComponent<TimeController>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        [Header("Time Settings")]
        public TimeMode currentMode = TimeMode.Live;

        [Tooltip("Скорость воспроизведения (1 = реальное время, 2 = ускорение x2)")]
        [Range(0.1f, 100f)]
        public float playbackSpeed = 1f;

        [Header("Playback Range")]
        public DateTime playbackStartTime;
        public DateTime playbackEndTime;
        public DateTime currentPlaybackTime;

        // События
        public event Action<TimeMode> OnTimeModeChanged;
        public event Action<float> OnPlaybackSpeedChanged;
        public event Action<DateTime> OnPlaybackTimeChanged;

        // Внутренние переменные
        private DateTime lastRealTime;
        private bool isInitialized = false;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            Initialize();
        }

        void Initialize()
        {
            lastRealTime = DateTime.Now;
            playbackStartTime = DateTime.Now.AddHours(-24); // По умолчанию последние 24 часа
            playbackEndTime = DateTime.Now;
            currentPlaybackTime = playbackStartTime;
            isInitialized = true;

            Debug.Log($"TimeController инициализирован. Режим: {currentMode}");
        }

        void Update()
        {
            if (!isInitialized) return;

            if (currentMode == TimeMode.Playback)
            {
                UpdatePlayback();
            }
        }

        /// <summary>
        /// Обновление времени воспроизведения
        /// </summary>
        private void UpdatePlayback()
        {
            // Добавляем время с учётом скорости
            TimeSpan delta = TimeSpan.FromSeconds(Time.deltaTime * playbackSpeed);
            currentPlaybackTime = currentPlaybackTime.Add(delta);

            // Проверяем границы
            if (currentPlaybackTime >= playbackEndTime)
            {
                currentPlaybackTime = playbackEndTime;
                Pause(); // Автопауза в конце
                Debug.Log("Playback завершён");
            }

            OnPlaybackTimeChanged?.Invoke(currentPlaybackTime);
        }

        /// <summary>
        /// Получить текущее время системы
        /// </summary>
        public DateTime GetCurrentTime()
        {
            return currentMode switch
            {
                TimeMode.Live => DateTime.Now,
                TimeMode.Playback => currentPlaybackTime,
                TimeMode.Paused => currentPlaybackTime,
                _ => DateTime.Now
            };
        }

        /// <summary>
        /// Переключить в режим Live
        /// </summary>
        public void SetLiveMode()
        {
            if (currentMode == TimeMode.Live) return;

            currentMode = TimeMode.Live;
            OnTimeModeChanged?.Invoke(currentMode);
            Debug.Log("Режим: LIVE");
        }

        /// <summary>
        /// Пауза
        /// </summary>
        public void Pause()
        {
            if (currentMode == TimeMode.Paused) return;

            currentMode = TimeMode.Paused;
            OnTimeModeChanged?.Invoke(currentMode);
            Debug.Log("Режим: PAUSED");
        }

        /// <summary>
        /// Воспроизведение исторических данных
        /// </summary>
        public void StartPlayback(DateTime startTime, DateTime endTime)
        {
            playbackStartTime = startTime;
            playbackEndTime = endTime;
            currentPlaybackTime = startTime;
            currentMode = TimeMode.Playback;

            OnTimeModeChanged?.Invoke(currentMode);
            OnPlaybackTimeChanged?.Invoke(currentPlaybackTime);

            Debug.Log($"Режим: PLAYBACK [{startTime:HH:mm:ss} - {endTime:HH:mm:ss}]");
        }

        /// <summary>
        /// Продолжить воспроизведение
        /// </summary>
        public void Resume()
        {
            if (currentMode != TimeMode.Paused) return;

            currentMode = TimeMode.Playback;
            OnTimeModeChanged?.Invoke(currentMode);
            Debug.Log("Воспроизведение возобновлено");
        }

        /// <summary>
        /// Установить позицию воспроизведения (slider)
        /// </summary>
        public void SetPlaybackPosition(float normalizedPosition)
        {
            if (currentMode != TimeMode.Playback && currentMode != TimeMode.Paused) return;

            normalizedPosition = Mathf.Clamp01(normalizedPosition);
            TimeSpan totalDuration = playbackEndTime - playbackStartTime;
            currentPlaybackTime = playbackStartTime.Add(TimeSpan.FromSeconds(totalDuration.TotalSeconds * normalizedPosition));

            OnPlaybackTimeChanged?.Invoke(currentPlaybackTime);
        }

        /// <summary>
        /// Получить нормализованную позицию (0-1) для slider
        /// </summary>
        public float GetPlaybackPosition()
        {
            if (currentMode != TimeMode.Playback && currentMode != TimeMode.Paused) return 0f;

            TimeSpan total = playbackEndTime - playbackStartTime;
            TimeSpan current = currentPlaybackTime - playbackStartTime;

            if (total.TotalSeconds == 0) return 0f;
            return (float)(current.TotalSeconds / total.TotalSeconds);
        }

        /// <summary>
        /// Установить скорость воспроизведения
        /// </summary>
        public void SetPlaybackSpeed(float speed)
        {
            playbackSpeed = Mathf.Clamp(speed, 0.1f, 100f);
            OnPlaybackSpeedChanged?.Invoke(playbackSpeed);
            Debug.Log($"Скорость воспроизведения: x{playbackSpeed:F1}");
        }

        /// <summary>
        /// Получить информацию о состоянии
        /// </summary>
        public string GetInfo()
        {
            return $"Режим: {currentMode}\n" +
                   $"Текущее время: {GetCurrentTime():yyyy-MM-dd HH:mm:ss}\n" +
                   $"Скорость: x{playbackSpeed:F1}\n" +
                   (currentMode == TimeMode.Playback || currentMode == TimeMode.Paused ?
                    $"Прогресс: {GetPlaybackPosition() * 100:F1}%" : "");
        }
    }
}
