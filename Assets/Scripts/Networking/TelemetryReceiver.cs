using UnityEngine;
using System;
using System.Collections;
using FactoryDigitalTwin.Core;

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endif

namespace FactoryDigitalTwin.Networking
{
    /// <summary>
    /// Получение телеметрии через WebSocket
    /// </summary>
    public class TelemetryReceiver : MonoBehaviour
    {
        [Header("Connection")]
        public string serverUrl = "ws://localhost:8080/telemetry";
        public bool autoConnect = false;
        public float reconnectDelay = 5f;

        [Header("Status")]
        public bool isConnected = false;
        public int messagesReceived = 0;
        public string lastError = "";

        #if !UNITY_WEBGL || UNITY_EDITOR
        private ClientWebSocket webSocket;
        private CancellationTokenSource cancellationTokenSource;
        #endif

        void Start()
        {
            if (autoConnect)
            {
                Connect();
            }
        }

        /// <summary>
        /// Подключиться к серверу
        /// </summary>
        public void Connect()
        {
            #if !UNITY_WEBGL || UNITY_EDITOR
            if (isConnected)
            {
                Debug.LogWarning("WebSocket уже подключён");
                return;
            }

            StartCoroutine(ConnectCoroutine());
            #else
            Debug.LogWarning("WebSocket не поддерживается в WebGL билде");
            #endif
        }

        #if !UNITY_WEBGL || UNITY_EDITOR
        private IEnumerator ConnectCoroutine()
        {
            Debug.Log($"Подключение к {serverUrl}...");

            webSocket = new ClientWebSocket();
            cancellationTokenSource = new CancellationTokenSource();

            var connectTask = webSocket.ConnectAsync(new System.Uri(serverUrl), cancellationTokenSource.Token);

            while (!connectTask.IsCompleted)
            {
                yield return null;
            }

            if (connectTask.IsFaulted)
            {
                lastError = connectTask.Exception?.Message ?? "Unknown error";
                Debug.LogError($"Ошибка подключения: {lastError}");

                // Попытка переподключения
                if (autoConnect)
                {
                    yield return new WaitForSeconds(reconnectDelay);
                    Connect();
                }
                yield break;
            }

            isConnected = true;
            Debug.Log("WebSocket подключён успешно!");

            // Запускаем получение сообщений
            StartCoroutine(ReceiveMessages());
        }

        private IEnumerator ReceiveMessages()
        {
            var buffer = new byte[1024 * 4];

            while (isConnected && webSocket.State == WebSocketState.Open)
            {
                var segment = new ArraySegment<byte>(buffer);
                var receiveTask = webSocket.ReceiveAsync(segment, cancellationTokenSource.Token);

                while (!receiveTask.IsCompleted)
                {
                    yield return null;
                }

                if (receiveTask.IsFaulted)
                {
                    lastError = receiveTask.Exception?.Message ?? "Receive error";
                    Debug.LogError($"Ошибка получения: {lastError}");
                    Disconnect();
                    yield break;
                }

                var result = receiveTask.Result;

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    string message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    ProcessMessage(message);
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    Debug.Log("Сервер закрыл соединение");
                    Disconnect();
                    yield break;
                }
            }
        }
        #endif

        /// <summary>
        /// Обработать полученное сообщение
        /// </summary>
        private void ProcessMessage(string json)
        {
            try
            {
                // Парсим JSON в TelemetryPoint
                var telemetry = JsonUtility.FromJson<TelemetryPoint>(json);

                if (telemetry != null)
                {
                    // Публикуем в шину
                    TelemetryBus.Instance.Publish(telemetry);
                    messagesReceived++;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Ошибка парсинга телеметрии: {ex.Message}\nJSON: {json}");
            }
        }

        /// <summary>
        /// Отключиться от сервера
        /// </summary>
        public void Disconnect()
        {
            #if !UNITY_WEBGL || UNITY_EDITOR
            if (!isConnected) return;

            Debug.Log("Отключение от WebSocket...");

            isConnected = false;

            if (webSocket != null && webSocket.State == WebSocketState.Open)
            {
                var closeTask = webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", CancellationToken.None);
                // Не ждём завершения, чтобы не блокировать
            }

            cancellationTokenSource?.Cancel();
            webSocket?.Dispose();
            webSocket = null;

            Debug.Log("WebSocket отключён");
            #endif
        }

        void OnDestroy()
        {
            Disconnect();
        }

        void OnApplicationQuit()
        {
            Disconnect();
        }
    }
}
