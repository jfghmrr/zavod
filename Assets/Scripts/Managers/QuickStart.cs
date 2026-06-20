using UnityEngine;

namespace FactoryDigitalTwin.Managers
{
    /// <summary>
    /// Быстрый запуск - создает всё необходимое одной кнопкой
    /// Добавьте этот компонент на любой GameObject и нажмите Play
    /// </summary>
    public class QuickStart : MonoBehaviour
    {
        [Header("Quick Start")]
        [Tooltip("Автоматически настроить сцену при запуске")]
        public bool autoSetup = true;

        [Header("Network Configuration")]
        [Tooltip("Количество маршрутизаторов")]
        public int cncs = 2;

        [Tooltip("Количество коммутаторов")]
        public int conveyors = 3;

        [Tooltip("Количество серверов")]
        public int assemblyLines = 4;

        [Tooltip("Количество точек доступа")]
        public int robots = 2;

        [Header("Features")]
        [Tooltip("Включить автоматические соединения")]
        public bool autoConnections = true;

        [Tooltip("Включить симуляцию случайных отказов")]
        public bool enableRandomFailures = false;

        [Tooltip("Включить синхронизацию с API")]
        public bool enableAPISync = false;

        void Start()
        {
            if (autoSetup)
            {
                Debug.Log("╔═══════════════════════════════════════════════════════╗");
                Debug.Log("║   ЦИФРОВОЙ ДВОЙНИК ТЕЛЕКОМ ИНФРАСТРУКТУРЫ - ЗАПУСК   ║");
                Debug.Log("╚═══════════════════════════════════════════════════════╝");

                PerformQuickStart();
            }
        }

        [ContextMenu("Quick Start - Настроить всё")]
        public void PerformQuickStart()
        {
            // Шаг 1: Создаем SceneSetup если его нет
            SceneSetup sceneSetup = FindAnyObjectByType<SceneSetup>();
            if (sceneSetup == null)
            {
                GameObject setupObj = new GameObject("SceneSetup");
                sceneSetup = setupObj.AddComponent<SceneSetup>();
            }

            // Настраиваем параметры
            sceneSetup.cncCount = cncs;
            sceneSetup.conveyorCount = conveyors;
            sceneSetup.assemblyLineCount = assemblyLines;
            sceneSetup.robotCount = robots;

            // Запускаем настройку сцены
            sceneSetup.SetupScene();

            // Шаг 2: Настраиваем FactoryManager
            FactoryManager networkManager = FactoryManager.Instance;
            networkManager.Initialize();

            // Шаг 3: Настраиваем визуализацию
            if (autoConnections)
            {
                var visualizer = FindAnyObjectByType<Visualization.ProductionVisualizer>();
                if (visualizer != null)
                {
                    visualizer.autoCreateConnections = true;
                    visualizer.CreateProductionFlows();
                }
            }

            // Шаг 4: Настраиваем симулятор отказов
            if (enableRandomFailures)
            {
                var simulator = FindAnyObjectByType<Simulation.EquipmentFailureSimulator>();
                if (simulator != null)
                {
                    simulator.enableRandomFailures = true;
                    simulator.failureInterval = 30f;
                    simulator.failureProbability = 0.2f;
                }
            }

            // Шаг 5: Настраиваем API синхронизацию
            if (enableAPISync)
            {
                Monitoring.RealTimeSync.Instance.enableSync = true;
                Monitoring.RealTimeSync.Instance.apiBaseUrl = "http://localhost:8080/api";
            }

            PrintInstructions();
        }

        private void PrintInstructions()
        {
            Debug.Log("\n╔═══════════════════════════════════════════════════════╗");
            Debug.Log("║                  СИСТЕМА ЗАПУЩЕНА!                    ║");
            Debug.Log("╚═══════════════════════════════════════════════════════╝\n");

            Debug.Log("<color=green><b>✓ Сцена настроена</b></color>");
            Debug.Log($"  • Создано устройств: {cncs + conveyors + assemblyLines + robots}");
            Debug.Log($"  • Камера настроена");
            Debug.Log($"  • UI создан");
            Debug.Log($"  • Мониторинг запущен\n");

            Debug.Log("<color=cyan><b>УПРАВЛЕНИЕ:</b></color>");
            Debug.Log("  • WASD - перемещение камеры");
            Debug.Log("  • QE - вверх/вниз");
            Debug.Log("  • Правая кнопка мыши - вращение");
            Debug.Log("  • Колесо мыши - зум");
            Debug.Log("  • ЛКМ по устройству - информация\n");

            Debug.Log("<color=yellow><b>ПАНЕЛИ:</b></color>");
            Debug.Log("  • Левая панель - статистика сети");
            Debug.Log("  • Правая панель - информация об устройстве\n");

            Debug.Log("<color=magenta><b>КОНСОЛЬНЫЕ КОМАНДЫ:</b></color>");
            Debug.Log("  • FactoryManager.Instance.StartMonitoring()");
            Debug.Log("  • FactoryManager.Instance.StopMonitoring()");
            Debug.Log("  • DataProvider.Instance.GetProductionStatistics()");
            Debug.Log("  • AlertSystem.Instance.GetUnacknowledgedAlerts()\n");

            Debug.Log("═══════════════════════════════════════════════════════\n");
        }

        void OnGUI()
        {
            // Простой UI для быстрых действий
            GUILayout.BeginArea(new Rect(10, 10, 200, 200));
            GUILayout.BeginVertical("box");

            GUILayout.Label("<b>Быстрые действия</b>");

            if (GUILayout.Button("Симулировать отказ"))
            {
                var simulator = FindAnyObjectByType<Simulation.EquipmentFailureSimulator>();
                if (simulator != null)
                {
                    simulator.SimulateRandomFailure();
                }
            }

            if (GUILayout.Button("Восстановить всё"))
            {
                var simulator = FindAnyObjectByType<Simulation.EquipmentFailureSimulator>();
                if (simulator != null)
                {
                    simulator.RecoverAllEquipment();
                }
            }

            if (GUILayout.Button("Показать статистику"))
            {
                var stats = Monitoring.DataProvider.Instance.GetProductionStatistics();
                Debug.Log(stats.ToString());
            }

            if (GUILayout.Button("Очистить уведомления"))
            {
                Core.AlertSystem.Instance.ClearAllAlerts();
                Debug.Log("Уведомления очищены");
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
