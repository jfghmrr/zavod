using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace FactoryDigitalTwin.Managers
{
    /// <summary>
    /// Менеджер переходов между сценами
    /// </summary>
    public class SceneTransitionManager : MonoBehaviour
    {
        private static SceneTransitionManager instance;
        public static SceneTransitionManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("SceneTransitionManager");
                    instance = go.AddComponent<SceneTransitionManager>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        [Header("Scenes")]
        public const string SPLASH = "00_Splash";
        public const string MAIN_MENU = "01_MainMenu";
        public const string OVERVIEW_3D = "02_Overview3D";
        public const string NETWORK_TOPOLOGY = "03_NetworkTopology";
        public const string CONTROL_ROOM = "04_ControlRoom";
        public const string SIMULATION_EDITOR = "05_SimulationEditor";

        [Header("Loading")]
        public bool isLoading = false;
        public float loadingProgress = 0f;

        // События
        public delegate void SceneLoadHandler(string sceneName);
        public event SceneLoadHandler OnSceneLoadStart;
        public event SceneLoadHandler OnSceneLoadComplete;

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
        /// Загрузить сцену
        /// </summary>
        public void LoadScene(string sceneName)
        {
            if (isLoading)
            {
                Debug.LogWarning($"Уже идёт загрузка сцены");
                return;
            }

            StartCoroutine(LoadSceneAsync(sceneName));
        }

        /// <summary>
        /// Асинхронная загрузка сцены
        /// </summary>
        private IEnumerator LoadSceneAsync(string sceneName)
        {
            isLoading = true;
            loadingProgress = 0f;

            OnSceneLoadStart?.Invoke(sceneName);
            Debug.Log($"Загрузка сцены: {sceneName}");

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            operation.allowSceneActivation = false;

            while (!operation.isDone)
            {
                // Progress 0-0.9 = загрузка, 0.9-1.0 = активация
                loadingProgress = Mathf.Clamp01(operation.progress / 0.9f);

                // Когда загрузка завершена (0.9), активируем сцену
                if (operation.progress >= 0.9f)
                {
                    loadingProgress = 1f;
                    yield return new WaitForSeconds(0.5f); // Небольшая задержка
                    operation.allowSceneActivation = true;
                }

                yield return null;
            }

            isLoading = false;
            OnSceneLoadComplete?.Invoke(sceneName);
            Debug.Log($"Сцена {sceneName} загружена");
        }

        // Удобные методы для каждой сцены
        public void LoadMainMenu() => LoadScene(MAIN_MENU);
        public void LoadOverview3D() => LoadScene(OVERVIEW_3D);
        public void LoadNetworkTopology() => LoadScene(NETWORK_TOPOLOGY);
        public void LoadControlRoom() => LoadScene(CONTROL_ROOM);
        public void LoadSimulationEditor() => LoadScene(SIMULATION_EDITOR);

        /// <summary>
        /// Получить текущую сцену
        /// </summary>
        public string GetCurrentScene()
        {
            return SceneManager.GetActiveScene().name;
        }

        /// <summary>
        /// Перезагрузить текущую сцену
        /// </summary>
        public void ReloadCurrentScene()
        {
            LoadScene(GetCurrentScene());
        }

        /// <summary>
        /// Выход из приложения
        /// </summary>
        public void QuitApplication()
        {
            Debug.Log("Выход из приложения");
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }
    }
}
