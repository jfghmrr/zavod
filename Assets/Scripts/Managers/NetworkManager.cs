using UnityEngine;
using FactoryDigitalTwin.Monitoring;
using FactoryDigitalTwin.Visualization;
using FactoryDigitalTwin.Simulation;

namespace FactoryDigitalTwin.Managers
{
    /// <summary>
    /// Главный менеджер системы цифрового двойника завода
    /// </summary>
    public class FactoryManager : MonoBehaviour
    {
        private static FactoryManager instance;
        public static FactoryManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("FactoryManager");
                    instance = go.AddComponent<FactoryManager>();
                }
                return instance;
            }
        }

        [Header("Components")]
        public ProductionDataCollector productionDataCollector;
        public ProductionVisualizer productionVisualizer;
        public EquipmentFailureSimulator equipmentFailureSimulator;

        [Header("Settings")]
        public bool initializeOnStart = true;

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

        void Start()
        {
            if (initializeOnStart)
            {
                Initialize();
            }
        }

        public void Initialize()
        {
            Debug.Log("Инициализация системы цифрового двойника завода...");

            // Инициализация компонентов
            if (productionDataCollector == null)
                productionDataCollector = ProductionDataCollector.Instance;

            productionDataCollector.DiscoverEquipment();

            Debug.Log("Система цифрового двойника завода инициализирована");
        }

        public void StartMonitoring()
        {
            if (productionDataCollector != null)
            {
                productionDataCollector.autoCollect = true;
                Debug.Log("Мониторинг производства запущен");
            }
        }

        public void StopMonitoring()
        {
            if (productionDataCollector != null)
            {
                productionDataCollector.autoCollect = false;
                Debug.Log("Мониторинг производства остановлен");
            }
        }

        // Legacy compatibility
        [System.Obsolete("Use productionDataCollector instead")]
        public ProductionDataCollector dataCollector => productionDataCollector;

        [System.Obsolete("Use productionVisualizer instead")]
        public ProductionVisualizer visualizer => productionVisualizer;

        [System.Obsolete("Use equipmentFailureSimulator instead")]
        public EquipmentFailureSimulator failureSimulator => equipmentFailureSimulator;
    }

    // Legacy alias
    [System.Obsolete("Use FactoryManager instead")]
    public class NetworkManager : FactoryManager { }
}
