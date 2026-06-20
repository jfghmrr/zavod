using UnityEngine;
using FactoryDigitalTwin.UI;
using FactoryDigitalTwin.Visualization;
using TelecomDigitalTwin;
using TelecomDigitalTwin.Devices;
using TelecomDigitalTwin.UI;
using TelecomDigitalTwin.Visualization;
using TelecomDigitalTwin.Monitoring;

namespace FactoryDigitalTwin.Managers
{
    /// <summary>
    /// Главный загрузчик сцены. Инициализирует все подсистемы цифрового двойника
    /// телекоммуникационной инфраструктуры завода.
    /// </summary>
    public class SceneSetup : MonoBehaviour
    {
        [Header("Setup Options")]
        public bool setupOnStart = true;

        // Keep for backward compat
        public int cncCount = 2;
        public int conveyorCount = 3;
        public int assemblyLineCount = 4;
        public int robotCount = 2;

        void Start()
        {
            if (setupOnStart)
                SetupScene();
        }

        [ContextMenu("Setup Scene")]
        public void SetupScene()
        {
            Debug.Log("=== [SceneSetup] Запуск инициализации цифрового двойника завода ===");

            SetupCamera();
            SetupLighting();
            SetupRealMetrics();
            SetupManagers();
            BuildFactory();
            CreateEnvironment();
            SetupUI();
            SetupInterBuilding();

            Debug.Log("=== [SceneSetup] Инициализация завершена! ===");
        }

        // ──────────────────────────────────────────────
        // CAMERA
        // ──────────────────────────────────────────────
        private void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }

            cam.transform.position = new Vector3(0, 60, -80);
            cam.transform.rotation = Quaternion.Euler(38, 0, 0);
            // Используем скайбокс вместо сплошного цвета — окружение не будет пустым
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 800f;

            // КРИТИЧНО: Main Camera должна рендериться последней (поверх всех остальных).
            // MCP-пакеты, Preview и Editor-расширения иногда добавляют служебные камеры
            // (__capCam и подобные) с depth>=0 и targetDisplay=0 — они перекрывают
            // нашу камеру и пользователь не видит её view несмотря на то, что transform двигается.
            cam.depth = 100f;
            cam.targetDisplay = 0;
            cam.targetTexture = null;

            if (cam.GetComponent<CameraController>() == null)
                cam.gameObject.AddComponent<CameraController>();

            // Гарантируем что управление включено сразу после создания
            var camCtrl = cam.GetComponent<CameraController>();
            if (camCtrl != null) camCtrl.isControlEnabled = true;

            if (cam.GetComponent<CameraFocusManager>() == null)
                cam.gameObject.AddComponent<CameraFocusManager>();

            var transparency = cam.GetComponent<BuildingTransparencyController>();
            if (transparency == null)
                transparency = cam.gameObject.AddComponent<BuildingTransparencyController>();
            transparency.fadeStart = 100f;  // стены начинают прозрачнеть с 100 м (было 60)
            transparency.fadeEnd = 35f;     // полностью прозрачны на 35 м (было 22)
            transparency.minAlpha = 0.03f;  // почти полностью прозрачны → свет проходит внутрь (было 0.12)

            // Kill-switch: Esc всегда останавливает сценарий и возвращает камеру в общий вид
            if (cam.GetComponent<EscapeKillSwitch>() == null)
                cam.gameObject.AddComponent<EscapeKillSwitch>();

#if UNITY_EDITOR
            // macOS Editor: при потере фокуса Game window InputSystem по умолчанию
            // сбрасывает все нажатые клавиши (ResetAndDisableNonBackgroundDevices).
            // IgnoreFocus = ввод работает даже когда фокус на Console/Inspector.
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior =
                UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
#endif

            Debug.Log("[SceneSetup] Камера настроена");
        }

        // ──────────────────────────────────────────────
        // LIGHTING
        // ──────────────────────────────────────────────
        private void SetupLighting()
        {
            // Main directional light (имитация солнца — тёплый свет с запада)
            var existingLight = FindAnyObjectByType<Light>();
            GameObject lightObj = existingLight != null
                ? existingLight.gameObject
                : new GameObject("MainDirectionalLight");

            var mainLight = lightObj.GetComponent<Light>() ?? lightObj.AddComponent<Light>();
            mainLight.type = LightType.Directional;
            mainLight.transform.rotation = Quaternion.Euler(42, -35, 0);
            mainLight.color = new Color(1f, 0.96f, 0.88f);   // тёплый дневной свет (чуть холоднее для яркости)
            mainLight.intensity = 2.6f;                       // ярче (было 1.5)
            mainLight.shadows = LightShadows.Soft;

            // Fill light (небесный свет — голубоватый)
            var fillObj = new GameObject("FillLight");
            var fill = fillObj.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(-25, 140, 0);
            fill.color = new Color(0.55f, 0.70f, 1f);
            fill.intensity = 0.9f;   // ярче (было 0.4)
            fill.shadows = LightShadows.None;

            // Ambient (трёхточечное: небо / горизонт / земля)
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            // Сильно поднятый ambient — равномерно подсвечивает интерьеры цехов
            RenderSettings.ambientSkyColor     = new Color(0.95f, 1.00f, 1.05f);
            RenderSettings.ambientEquatorColor = new Color(0.65f, 0.70f, 0.80f);
            RenderSettings.ambientGroundColor  = new Color(0.28f, 0.30f, 0.34f);
            RenderSettings.ambientIntensity    = 1.4f;

            // Создаём процедурный скайбокс (индустриальное небо, слегка пасмурное)
            SetupSkybox();

            // Туман: линейный, мягкий — деревья и холмы видны, но горизонт уходит в дымку
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.50f, 0.55f, 0.63f); // серо-голубой (совпадает со скайбоксом)
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 200f;  // ближе 200 м — без тумана (завод чёткий)
            RenderSettings.fogEndDistance   = 500f;  // к 500 м — дальние холмы тают

            Debug.Log("[SceneSetup] Освещение настроено");
        }

        private void SetupSkybox()
        {
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null)
            {
                Debug.LogWarning("[SceneSetup] Шейдер Skybox/Procedural не найден.");
                return;
            }

            var skyMat = new Material(skyShader);
            // Индустриальное облачное небо — без яркого солнца, нейтральная серо-голубая палитра
            skyMat.SetFloat("_SunDisk",             0);     // убираем солнечный диск (перегруженный вид)
            skyMat.SetFloat("_SunSize",             0.04f);
            skyMat.SetFloat("_AtmosphereThickness", 0.25f); // минимальная атмосфера = нет жёлто-зелёного градиента
            skyMat.SetColor("_SkyTint",    new Color(0.42f, 0.50f, 0.62f)); // сдержанный серо-синий
            skyMat.SetColor("_GroundColor",new Color(0.18f, 0.18f, 0.16f)); // тёмная земля (совпадает с terrain)
            skyMat.SetFloat("_Exposure",   0.85f);                           // немного тише

            RenderSettings.skybox = skyMat;
            DynamicGI.UpdateEnvironment();
        }

        // ──────────────────────────────────────────────
        // ENVIRONMENT
        // ──────────────────────────────────────────────
        private void CreateEnvironment()
        {
            var envRoot = new GameObject("Environment");

            // ── Вспомогательный метод создания URP материала ─
            // ВАЖНО: URP/Lit требует SetColor("_BaseColor"), а не .color
            var matTerrain = MakeUrpMat(new Color(0.22f, 0.24f, 0.20f)); // тёмно-зелёно-серый
            var matHill    = MakeUrpMat(new Color(0.20f, 0.22f, 0.19f)); // чуть темнее (тень склонов)
            var matTree    = MakeUrpMat(new Color(0.12f, 0.22f, 0.12f)); // тёмно-зелёный хвойный
            var matTrunk   = MakeUrpMat(new Color(0.25f, 0.18f, 0.12f)); // коричневый ствол
            var matPole    = MakeUrpMat(new Color(0.48f, 0.48f, 0.50f)); // серый бетон
            var matWire    = MakeUrpMat(new Color(0.15f, 0.15f, 0.15f)); // тёмные провода

            // ── 1. Большая плоскость земли (закрывает пустоту у горизонта) ──
            // Unity Plane = 10×10 ед., scale 80×80 → 800×800 ед. территории
            var terrain = GameObject.CreatePrimitive(PrimitiveType.Plane);
            terrain.name = "Terrain";
            terrain.transform.SetParent(envRoot.transform);
            terrain.transform.position   = new Vector3(0, -0.08f, 80f); // чуть ниже заводского пола
            terrain.transform.localScale = new Vector3(80, 1, 80);
            terrain.GetComponent<Renderer>().material = matTerrain;
            Destroy(terrain.GetComponent<Collider>());

            // ── 2. Дальние холмы — ПЛОСКИЕ, далеко, большей частью под землёй ─
            // Формула: позиция y = -(scaleY/2 - peekHeight), где peekHeight = 5-8 ед.
            // Холмы видны только как пологие возвышенности у горизонта, не как горы
            CreateHill(envRoot.transform, matHill, new Vector3(-180, -28f, 320), new Vector3(320, 38, 110));
            CreateHill(envRoot.transform, matHill, new Vector3( 160, -24f, 300), new Vector3(260, 32,  90));
            CreateHill(envRoot.transform, matHill, new Vector3( -50, -30f, 360), new Vector3(300, 40, 100));
            CreateHill(envRoot.transform, matHill, new Vector3( 100, -26f, 340), new Vector3(240, 34,  95));
            // Боковые (скрадывают края)
            CreateHill(envRoot.transform, matHill, new Vector3(-320, -20f, 100), new Vector3(200, 28,  80));
            CreateHill(envRoot.transform, matHill, new Vector3( 320, -20f,  80), new Vector3(190, 26,  80));
            CreateHill(envRoot.transform, matHill, new Vector3(-300, -22f, 220), new Vector3(220, 30,  90));
            CreateHill(envRoot.transform, matHill, new Vector3( 300, -22f, 200), new Vector3(210, 28,  90));

            // ── 3. Деревья по периметру завода ──────────────────────────────
            // Задний ряд (два ряда — ближний и дальний для объёма)
            for (int i = -4; i <= 4; i++)
            {
                CreateTree(envRoot.transform, matTree, matTrunk, new Vector3(i * 24f,  0, 120f), Random.Range(9f, 15f));
                CreateTree(envRoot.transform, matTree, matTrunk, new Vector3(i * 30f - 12f, 0, 155f), Random.Range(11f, 18f));
            }
            // Левый ряд
            for (int i = -2; i <= 4; i++)
            {
                CreateTree(envRoot.transform, matTree, matTrunk, new Vector3(-120f, 0, i * 22f), Random.Range(8f, 13f));
                CreateTree(envRoot.transform, matTree, matTrunk, new Vector3(-150f, 0, i * 26f + 10f), Random.Range(10f, 16f));
            }
            // Правый ряд
            for (int i = -2; i <= 4; i++)
            {
                CreateTree(envRoot.transform, matTree, matTrunk, new Vector3(120f,  0, i * 22f), Random.Range(8f, 13f));
                CreateTree(envRoot.transform, matTree, matTrunk, new Vector3(148f,  0, i * 26f - 8f), Random.Range(10f, 16f));
            }
            // Передний ряд
            for (int i = -3; i <= 3; i++)
                CreateTree(envRoot.transform, matTree, matTrunk, new Vector3(i * 26f, 0, -100f), Random.Range(8f, 14f));

            // ── 4. Дальние деревья на холмах (сливаются с горизонтом) ───────
            var farTrees = new Vector3[] {
                new Vector3(-160, 7, 310), new Vector3(-120, 6, 330), new Vector3( -80, 5, 350),
                new Vector3(  10, 6, 355), new Vector3(  60, 7, 340), new Vector3( 110, 6, 320),
                new Vector3( 160, 7, 305), new Vector3(-220, 5, 260), new Vector3( 220, 5, 250),
            };
            foreach (var p in farTrees)
                CreateTree(envRoot.transform, matTree, matTrunk, p, Random.Range(12f, 20f));

            // ── 5. Линия электропередач ──────────────────────────────────────
            CreatePowerLine(envRoot.transform, matPole, matWire);

            Debug.Log("[SceneSetup] Окружение создано");
        }

        /// <summary>
        /// Создаёт URP-материал с правильно заданным цветом.
        /// В URP/Lit нужно SetColor("_BaseColor"), иначе объект будет белым.
        /// </summary>
        private Material MakeUrpMat(Color col)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", col);
            mat.color = col; // на случай Standard fallback
            return mat;
        }

        /// <summary>
        /// Холм = уплощённая сфера, большей частью под землёй.
        /// Видна только верхушка — пологий бугор у горизонта.
        /// </summary>
        private void CreateHill(Transform parent, Material mat, Vector3 pos, Vector3 size)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = "Hill";
            obj.transform.SetParent(parent);
            obj.transform.position   = pos;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().material = mat;
            Destroy(obj.GetComponent<Collider>());
        }

        /// <summary>Хвойное дерево: цилиндр-ствол + пирамида из 3 сфер.</summary>
        private void CreateTree(Transform parent, Material matLeaf, Material matTrunk, Vector3 pos, float height)
        {
            var root = new GameObject("Tree");
            root.transform.SetParent(parent);
            root.transform.position = pos;

            // Ствол
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(root.transform);
            trunk.transform.localPosition = new Vector3(0, height * 0.22f, 0);
            trunk.transform.localScale    = new Vector3(0.35f, height * 0.22f, 0.35f);
            trunk.GetComponent<Renderer>().material = matTrunk;
            Destroy(trunk.GetComponent<Collider>());

            // Крона (3 яруса — пирамидальная форма хвойного дерева)
            float[] yFrac = { 0.45f, 0.62f, 0.80f };
            float[] sFrac = { 0.32f, 0.24f, 0.16f };
            for (int i = 0; i < 3; i++)
            {
                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.transform.SetParent(root.transform);
                crown.transform.localPosition = new Vector3(0, height * yFrac[i], 0);
                float s = height * sFrac[i];
                crown.transform.localScale = new Vector3(s, s * 1.3f, s);
                crown.GetComponent<Renderer>().material = matLeaf;
                Destroy(crown.GetComponent<Collider>());
            }
        }

        /// <summary>Линия электропередач вдоль правой стороны территории.</summary>
        private void CreatePowerLine(Transform parent, Material matPole, Material matWire)
        {
            var lineRoot = new GameObject("PowerLine");
            lineRoot.transform.SetParent(parent);

            Vector3[] poles = {
                new Vector3(105, 0, -65),
                new Vector3(105, 0, -25),
                new Vector3(105, 0,  15),
                new Vector3(105, 0,  55),
                new Vector3(105, 0,  95),
            };

            foreach (var pp in poles)
            {
                // Столб
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.transform.SetParent(lineRoot.transform);
                pole.transform.position   = pp + new Vector3(0, 6.5f, 0);
                pole.transform.localScale = new Vector3(0.28f, 6.5f, 0.28f);
                pole.GetComponent<Renderer>().material = matPole;
                Destroy(pole.GetComponent<Collider>());

                // Траверса
                var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                arm.transform.SetParent(lineRoot.transform);
                arm.transform.position   = pp + new Vector3(0, 12.5f, 0);
                arm.transform.localScale = new Vector3(3.2f, 0.18f, 0.18f);
                arm.GetComponent<Renderer>().material = matPole;
                Destroy(arm.GetComponent<Collider>());
            }

            // Провода
            for (int i = 0; i < poles.Length - 1; i++)
            {
                CreateWireSegment(lineRoot.transform, matWire,
                    poles[i]   + new Vector3( 0.9f, 12.5f, 0),
                    poles[i+1] + new Vector3( 0.9f, 12.5f, 0));
                CreateWireSegment(lineRoot.transform, matWire,
                    poles[i]   + new Vector3(-0.9f, 12.5f, 0),
                    poles[i+1] + new Vector3(-0.9f, 12.5f, 0));
            }
        }

        private void CreateWireSegment(Transform parent, Material mat, Vector3 from, Vector3 to)
        {
            var wire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wire.transform.SetParent(parent);
            wire.transform.position   = (from + to) * 0.5f;
            float length = Vector3.Distance(from, to);
            wire.transform.localScale = new Vector3(0.055f, length * 0.5f, 0.055f);
            wire.transform.LookAt(to);
            wire.transform.Rotate(90f, 0, 0);
            wire.GetComponent<Renderer>().material = mat;
            Destroy(wire.GetComponent<Collider>());
        }

        // ──────────────────────────────────────────────
        // REAL METRICS
        // ──────────────────────────────────────────────
        private void SetupRealMetrics()
        {
            var rmpGo = new GameObject("RealMetricsProvider");
            rmpGo.AddComponent<RealMetricsProvider>();
            Debug.Log("[SceneSetup] RealMetricsProvider запущен — реальные метрики сети активны");
        }

        // MANAGERS
        // ──────────────────────────────────────────────
        private void SetupManagers()
        {
            var mgr = new GameObject("SystemManagers");

            // Telecom systems
            mgr.AddComponent<TelecomAlertSystem>();
            mgr.AddComponent<NetworkSimulator>();
            mgr.AddComponent<DemoScenarioManager>();

            Debug.Log("[SceneSetup] Системные менеджеры созданы");
        }

        // ──────────────────────────────────────────────
        // FACTORY BUILD
        // ──────────────────────────────────────────────
        private void BuildFactory()
        {
            var factoryRoot = new GameObject("Factory");
            var builder = factoryRoot.AddComponent<FactorySceneBuilder>();
            builder.Build();

            // Connect inter-building network after build
            // (cables registered after builder creates NetworkCableRenderer)

            Debug.Log("[SceneSetup] Завод построен");
        }

        // ──────────────────────────────────────────────
        // UI
        // ──────────────────────────────────────────────
        private void SetupUI()
        {
            var uiRoot = new GameObject("UI");
            var dashboard = uiRoot.AddComponent<TelecomDashboard>();
            dashboard.BuildUI();

            Debug.Log("[SceneSetup] UI настроен");
        }

        // ──────────────────────────────────────────────
        // INTER-BUILDING CONNECTIONS
        // ──────────────────────────────────────────────
        private void SetupInterBuilding()
        {
            // This runs after BuildFactory — connect Distribution Switches across buildings
            StartCoroutine(ConnectInterBuildingDelayed());
        }

        private System.Collections.IEnumerator ConnectInterBuildingDelayed()
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            var builder = FindAnyObjectByType<FactorySceneBuilder>();
            if (builder == null) yield break;

            var cableRenderer = FindAnyObjectByType<NetworkCableRenderer>();
            if (cableRenderer == null) yield break;

            var dswCore = builder.BuildingBDswCore;
            var dswAdmin = builder.BuildingCDswAdmin;

            // Connect core switch to distribution switches in other buildings
            // Find Production distribution switch
            foreach (var d in TelecomDigitalTwin.Devices.NetworkDevice.AllDevices)
            {
                if (d is TelecomDigitalTwin.Devices.NetworkSwitch sw && sw.isDistribution)
                {
                    if (d.deviceId == "DSW-PROD-01" && dswCore != null)
                    {
                        cableRenderer.RegisterConnection(dswCore, d);
                        dswCore.connectedDevices.Add(d);
                        d.connectedDevices.Add(dswCore);
                    }
                    else if (d.deviceId == "DSW-ADMIN-01" && dswCore != null)
                    {
                        cableRenderer.RegisterConnection(dswCore, d);
                        dswCore.connectedDevices.Add(d);
                        d.connectedDevices.Add(dswCore);
                    }
                }
            }

            Debug.Log("[SceneSetup] Межкорпусные соединения установлены");
        }
    }

    // ──────────────────────────────────────────────
    // Billboard — компонент поворота к камере
    // ──────────────────────────────────────────────
    public class Billboard : MonoBehaviour
    {
        private Camera mainCamera;

        void Start() => mainCamera = Camera.main;

        void LateUpdate()
        {
            if (mainCamera != null)
                transform.LookAt(
                    transform.position + mainCamera.transform.rotation * Vector3.forward,
                    mainCamera.transform.rotation * Vector3.up);
        }
    }

    // ──────────────────────────────────────────────
    // StatsDisplay — для обратной совместимости
    // ──────────────────────────────────────────────
    public class StatsDisplay : MonoBehaviour
    {
        void Start() { } // Functionality moved to TelecomDashboard
    }

    // ──────────────────────────────────────────────
    // EscapeKillSwitch — Esc прерывает сценарий и возвращает в общий вид.
    // Этот компонент работает ВСЕГДА (его enabled не выключается сценарием),
    // поэтому пользователь не остаётся «запертым» во время длинной анимации.
    // ──────────────────────────────────────────────
    public class EscapeKillSwitch : MonoBehaviour
    {
        private UnityEngine.InputSystem.Keyboard keyboard;

        void Start()
        {
            keyboard = UnityEngine.InputSystem.Keyboard.current;
        }

        void Update()
        {
            keyboard ??= UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                var sm = TelecomDigitalTwin.DemoScenarioManager.Instance;
                if (sm != null) sm.StopCurrentScenario();
                else
                {
                    var focus = TelecomDigitalTwin.UI.CameraFocusManager.Instance;
                    if (focus != null) focus.FocusOverview();
                }
            }
        }
    }

}
