using UnityEngine;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.Devices;
using System.Collections;
using UnityEngine.Networking;

namespace FactoryDigitalTwin.Monitoring
{
    /// <summary>
    /// Синхронизация данных с реальными системами мониторинга
    /// </summary>
    public class RealTimeSync : MonoBehaviour
    {
        private static RealTimeSync instance;
        public static RealTimeSync Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("RealTimeSync");
                    instance = go.AddComponent<RealTimeSync>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        [Header("API Configuration")]
        [Tooltip("URL API сервера мониторинга")]
        public string apiBaseUrl = "http://localhost:8080/api";

        [Tooltip("API ключ для аутентификации")]
        public string apiKey = "";

        [Tooltip("Интервал синхронизации в секундах")]
        public float syncInterval = 10f;

        [Tooltip("Таймаут запроса в секундах")]
        public float requestTimeout = 5f;

        [Header("Sync Settings")]
        [Tooltip("Включить синхронизацию")]
        public bool enableSync = false;

        [Tooltip("Использовать тестовые данные если API недоступен")]
        public bool useMockDataOnFailure = true;

        private float nextSyncTime;
        private bool isSyncing = false;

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

        void Update()
        {
            if (enableSync && !isSyncing && Time.time >= nextSyncTime)
            {
                StartCoroutine(SyncAllDevices());
                nextSyncTime = Time.time + syncInterval;
            }
        }

        /// <summary>
        /// Синхронизировать всё оборудование
        /// </summary>
        private IEnumerator SyncAllDevices()
        {
            isSyncing = true;

            var equipment = ProductionDataCollector.Instance.GetMonitoredEquipment();

            foreach (var eq in equipment)
            {
                if (eq != null)
                {
                    yield return StartCoroutine(SyncDevice(eq));
                }
            }

            isSyncing = false;
        }

        /// <summary>
        /// Синхронизировать конкретное устройство
        /// </summary>
        private IEnumerator SyncDevice(ProductionEquipmentBase device)
        {
            if (device == null || device.equipmentData == null)
                yield break;

            string url = $"{apiBaseUrl}/devices/{device.equipmentData.equipmentId}/metrics";

            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                // Добавляем заголовки
                if (!string.IsNullOrEmpty(apiKey))
                {
                    request.SetRequestHeader("Authorization", $"Bearer {apiKey}");
                }

                request.timeout = (int)requestTimeout;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    // Парсим JSON ответ
                    string jsonResponse = request.downloadHandler.text;
                    ProcessMetricsData(device, jsonResponse);
                }
                else
                {
                    Debug.LogWarning($"Ошибка синхронизации {device.equipmentData.equipmentName}: {request.error}");

                    if (useMockDataOnFailure)
                    {
                        // Используем случайные данные
                        device.equipmentData.metrics.GenerateRandomMetrics();
                    }
                }
            }
        }

        /// <summary>
        /// Обработать полученные метрики
        /// </summary>
        private void ProcessMetricsData(ProductionEquipmentBase device, string jsonData)
        {
            try
            {
                // Парсим JSON (упрощенная версия)
                // В реальном проекте используйте JsonUtility или Newtonsoft.Json
                var metrics = JsonUtility.FromJson<ProductionMetrics>(jsonData);

                if (metrics != null)
                {
                    device.equipmentData.metrics = metrics;
                    device.equipmentData.UpdateStatus();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Ошибка парсинга данных: {ex.Message}");

                if (useMockDataOnFailure)
                {
                    device.equipmentData.metrics.GenerateRandomMetrics();
                }
            }
        }

        /// <summary>
        /// Отправить событие на сервер
        /// </summary>
        public void SendEvent(string deviceId, string eventType, string message)
        {
            StartCoroutine(SendEventCoroutine(deviceId, eventType, message));
        }

        private IEnumerator SendEventCoroutine(string deviceId, string eventType, string message)
        {
            string url = $"{apiBaseUrl}/events";

            // Создаем JSON данные
            var eventData = new
            {
                deviceId = deviceId,
                eventType = eventType,
                message = message,
                timestamp = System.DateTime.Now.ToString("o")
            };

            string jsonData = JsonUtility.ToJson(eventData);

            using (UnityWebRequest request = UnityWebRequest.Post(url, jsonData, "application/json"))
            {
                if (!string.IsNullOrEmpty(apiKey))
                {
                    request.SetRequestHeader("Authorization", $"Bearer {apiKey}");
                }

                request.timeout = (int)requestTimeout;

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"Ошибка отправки события: {request.error}");
                }
            }
        }

        /// <summary>
        /// Проверить подключение к API
        /// </summary>
        public void TestConnection()
        {
            StartCoroutine(TestConnectionCoroutine());
        }

        private IEnumerator TestConnectionCoroutine()
        {
            string url = $"{apiBaseUrl}/health";

            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.timeout = (int)requestTimeout;

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    Debug.Log($"Подключение к API успешно: {request.downloadHandler.text}");
                    AlertSystem.Instance.CreateAlert(
                        "system", "API Connection",
                        AlertPriority.Low,
                        "API подключен",
                        "Соединение с сервером мониторинга установлено"
                    );
                }
                else
                {
                    Debug.LogError($"Ошибка подключения к API: {request.error}");
                    AlertSystem.Instance.CreateAlert(
                        "system", "API Connection",
                        AlertPriority.High,
                        "API недоступен",
                        $"Не удалось подключиться к серверу: {request.error}"
                    );
                }
            }
        }

        /// <summary>
        /// Включить/выключить синхронизацию
        /// </summary>
        public void SetSyncEnabled(bool enabled)
        {
            enableSync = enabled;
            Debug.Log($"Синхронизация {(enabled ? "включена" : "отключена")}");
        }
    }
}
