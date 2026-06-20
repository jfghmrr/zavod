using System;
using System.Collections.Generic;
using UnityEngine;

namespace FactoryDigitalTwin.Core
{
    /// <summary>
    /// Уведомление о событии в системе
    /// </summary>
    [Serializable]
    public class Alert
    {
        public string alertId;
        public string equipmentId;
        public string equipmentName;
        public AlertPriority priority;
        public string title;
        public string message;
        public DateTime timestamp;
        public bool isAcknowledged;

        public Alert(string eqId, string eqName, AlertPriority prio, string titleText, string msg)
        {
            alertId = Guid.NewGuid().ToString();
            equipmentId = eqId;
            equipmentName = eqName;
            priority = prio;
            title = titleText;
            message = msg;
            timestamp = DateTime.Now;
            isAcknowledged = false;
        }

        public string GetFormattedMessage()
        {
            return $"[{timestamp:HH:mm:ss}] [{priority}] {equipmentName}: {title}\n{message}";
        }
    }

    /// <summary>
    /// Система управления уведомлениями
    /// </summary>
    public class AlertSystem : MonoBehaviour
    {
        private static AlertSystem instance;
        public static AlertSystem Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("AlertSystem");
                    instance = go.AddComponent<AlertSystem>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        [Header("Настройки")]
        [Tooltip("Максимальное количество хранимых уведомлений")]
        public int maxAlerts = 100;

        [Tooltip("Воспроизводить звук при критических уведомлениях")]
        public bool playSoundOnCritical = true;

        [Tooltip("Клип для критического уведомления (опционально)")]
        public AudioClip criticalAlertSound;

        private List<Alert> alerts = new List<Alert>();
        private Queue<Alert> alertQueue = new Queue<Alert>();

        public delegate void AlertCreatedHandler(Alert alert);
        public event AlertCreatedHandler OnAlertCreated;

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
        /// Создать новое уведомление
        /// </summary>
        public void CreateAlert(string equipmentId, string equipmentName, AlertPriority priority,
                               string title, string message)
        {
            Alert alert = new Alert(equipmentId, equipmentName, priority, title, message);
            alerts.Add(alert);
            alertQueue.Enqueue(alert);

            // Ограничиваем размер списка
            if (alerts.Count > maxAlerts)
            {
                alerts.RemoveAt(0);
            }

            Debug.Log($"[Alert] {alert.GetFormattedMessage()}");

            OnAlertCreated?.Invoke(alert);

            // Воспроизвести звук для критических уведомлений
            if (playSoundOnCritical && priority == AlertPriority.Critical)
            {
                PlayAlertSound();
            }
        }

        /// <summary>
        /// Получить все уведомления
        /// </summary>
        public List<Alert> GetAllAlerts()
        {
            return new List<Alert>(alerts);
        }

        /// <summary>
        /// Получить непрочитанные уведомления
        /// </summary>
        public List<Alert> GetUnacknowledgedAlerts()
        {
            return alerts.FindAll(a => !a.isAcknowledged);
        }

        /// <summary>
        /// Подтвердить уведомление
        /// </summary>
        public void AcknowledgeAlert(string alertId)
        {
            Alert alert = alerts.Find(a => a.alertId == alertId);
            if (alert != null)
            {
                alert.isAcknowledged = true;
            }
        }

        /// <summary>
        /// Подтвердить все уведомления
        /// </summary>
        public void AcknowledgeAllAlerts()
        {
            foreach (var alert in alerts)
            {
                alert.isAcknowledged = true;
            }
        }

        /// <summary>
        /// Очистить все уведомления
        /// </summary>
        public void ClearAllAlerts()
        {
            alerts.Clear();
            alertQueue.Clear();
        }

        /// <summary>
        /// Получить количество непрочитанных уведомлений
        /// </summary>
        public int GetUnacknowledgedCount()
        {
            return alerts.FindAll(a => !a.isAcknowledged).Count;
        }

        private void PlayAlertSound()
        {
            if (criticalAlertSound == null) return;
            var cam = Camera.main;
            Vector3 pos = cam != null ? cam.transform.position : Vector3.zero;
            AudioSource.PlayClipAtPoint(criticalAlertSound, pos, 0.85f);
        }
    }
}
