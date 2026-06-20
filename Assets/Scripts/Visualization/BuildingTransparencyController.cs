using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Плавно делает стены и крышу зданий прозрачными при приближении камеры.
    /// Не трогает пол — он остаётся непрозрачным всегда.
    /// Добавляется к Main Camera через SceneSetup.SetupCamera().
    /// </summary>
    public class BuildingTransparencyController : MonoBehaviour
    {
        [Header("Fade Distances")]
        [Tooltip("При dist >= fadeStart стены полностью непрозрачны")]
        public float fadeStart = 60f;
        [Tooltip("При dist <= fadeEnd стены максимально прозрачны")]
        public float fadeEnd   = 22f;

        [Header("Transparency")]
        [Tooltip("Минимальная прозрачность (0=невидимый, 1=непрозрачный)")]
        public float minAlpha  = 0.15f;
        [Tooltip("Скорость интерполяции alpha")]
        public float fadeSpeed = 4f;

        // ── ВНУТРЕННИЕ СТРУКТУРЫ ───────────────────────────────────────────

        private struct RendererData
        {
            public Renderer  rend;
            public Color     baseColor; // исходный цвет (сохраняется при старте)
        }

        private struct BuildingData
        {
            public Vector3            center;
            public List<RendererData> renderers;
        }

        private List<BuildingData>            _buildings    = new List<BuildingData>();
        private Dictionary<Renderer, float>  _currentAlpha = new Dictionary<Renderer, float>();
        private Dictionary<Renderer, Material> _matCache   = new Dictionary<Renderer, Material>();

        // Имена корневых объектов зданий (заданы в FactorySceneBuilder)
        private static readonly string[] BuildingRootNames =
        {
            "Building_A_Production",
            "Building_B_ServerRoom",
            "Building_C_Administration"
        };

        // ── LIFECYCLE ──────────────────────────────────────────────────────

        void Start()
        {
            // Здания создаются в том же кадре что и этот компонент (в SceneSetup.Start).
            // Ждём два EndOfFrame — тот же паттерн что в SceneSetup.SetupInterBuilding.
            StartCoroutine(InitializeDelayed());
        }

        private IEnumerator InitializeDelayed()
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            InitializeBuildings();
        }

        private void InitializeBuildings()
        {
            foreach (var rootName in BuildingRootNames)
            {
                var root = GameObject.Find(rootName);
                if (root == null)
                {
                    Debug.LogWarning($"[BuildingTransparency] Здание не найдено: {rootName}");
                    continue;
                }

                var rendererList = CollectWallRoofRenderers(root);
                if (rendererList.Count == 0) continue;

                // Конвертируем материалы в URP Transparent (только один раз).
                // rd.rend.material создаёт инстанс — кэшируем, чтобы не плодить
                // новые экземпляры при каждом обращении в Update().
                foreach (var rd in rendererList)
                {
                    var inst = rd.rend.material;   // единственный вызов .material
                    _matCache[rd.rend] = inst;
                    MakeTransparent(inst);

                    // КРИТИЧНО: отключаем кастование теней у стен и крыши.
                    // Иначе при приближении камеры стены становятся прозрачными,
                    // но всё равно отбрасывают чёткую тень → внутри цеха «тёмный купол».
                    rd.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rd.rend.receiveShadows = false;

                    // КРИТИЧНО: отключаем коллайдеры стен/крыш. Иначе Physics.Raycast
                    // от ЛКМ-клика попадает в прозрачную крышу прежде, чем достигнет
                    // устройства внутри здания → клики по коммутаторам не регистрируются.
                    var col = rd.rend.GetComponent<Collider>();
                    if (col != null) col.enabled = false;
                }

                var data = new BuildingData
                {
                    center    = ComputeBoundingCenter(root),
                    renderers = rendererList
                };

                foreach (var rd in rendererList)
                    _currentAlpha[rd.rend] = 1f;

                _buildings.Add(data);
            }

            Debug.Log($"[BuildingTransparency] Инициализировано зданий: {_buildings.Count}");
        }

        // ── UPDATE ─────────────────────────────────────────────────────────

        void Update()
        {
            if (_buildings.Count == 0) return;

            Vector3 camPos = transform.position;

            foreach (var building in _buildings)
            {
                float dist = Vector3.Distance(camPos, building.center);

                // InverseLerp: 0 при dist=fadeEnd, 1 при dist=fadeStart
                float t           = Mathf.InverseLerp(fadeEnd, fadeStart, dist);
                float targetAlpha = Mathf.Lerp(minAlpha, 1f, t);

                foreach (var rd in building.renderers)
                {
                    if (rd.rend == null) continue;

                    // Плавная интерполяция alpha
                    float current = _currentAlpha.TryGetValue(rd.rend, out float ca) ? ca : 1f;
                    float next    = Mathf.Lerp(current, targetAlpha, Time.deltaTime * fadeSpeed);
                    _currentAlpha[rd.rend] = next;

                    // Берём кэшированный инстанс (не вызываем .material снова!)
                    if (!_matCache.TryGetValue(rd.rend, out var mat)) continue;
                    Color color = new Color(rd.baseColor.r, rd.baseColor.g, rd.baseColor.b, next);
                    mat.SetColor("_BaseColor", color);
                    mat.color = color;
                }
            }
        }

        // ── HELPERS ────────────────────────────────────────────────────────

        /// <summary>
        /// Собирает Renderer'ы объектов с именем Wall_* или Roof.
        /// Пропускает Floor, Room_*, NetworkRack, RackDoor, сетевые устройства.
        /// </summary>
        private List<RendererData> CollectWallRoofRenderers(GameObject root)
        {
            var result     = new List<RendererData>();
            var allRenderers = root.GetComponentsInChildren<Renderer>(true);

            foreach (var rend in allRenderers)
            {
                string n = rend.gameObject.name;

                bool isWall = n.StartsWith("Wall_");
                bool isRoof = n == "Roof";

                if (!isWall && !isRoof) continue;

                // Пропускаем объекты, у которых есть NetworkDevice в иерархии
                if (rend.GetComponentInParent<TelecomDigitalTwin.Devices.NetworkDevice>() != null)
                    continue;

                // Получаем базовый цвет; _BaseColor — URP, .color — Standard
                Color baseColor = Color.white;
                if (rend.sharedMaterial != null)
                {
                    if (rend.sharedMaterial.HasProperty("_BaseColor"))
                        baseColor = rend.sharedMaterial.GetColor("_BaseColor");
                    else
                        baseColor = rend.sharedMaterial.color;

                    // Если URP вернул белый, пробуем .color
                    if (baseColor == Color.white && rend.sharedMaterial.HasProperty("_Color"))
                        baseColor = rend.sharedMaterial.GetColor("_Color");
                }

                result.Add(new RendererData { rend = rend, baseColor = baseColor });
            }

            return result;
        }

        /// <summary>
        /// Вычисляет центр здания через объединение bounds всех Renderer'ов.
        /// </summary>
        private Vector3 ComputeBoundingCenter(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return root.transform.position;

            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);

            return b.center;
        }

        /// <summary>
        /// Переключает материал в URP Transparent (Surface Type = Transparent, Blend = Alpha).
        /// Вызывается один раз на старте. Использует renderer.material (instanced).
        /// </summary>
        private static void MakeTransparent(Material mat)
        {
            // Surface type: 0 = Opaque, 1 = Transparent
            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 1f);

            // Blend mode: 0 = Alpha
            if (mat.HasProperty("_Blend"))
                mat.SetFloat("_Blend", 0f);

            // Отключаем запись в depth buffer для прозрачных объектов
            if (mat.HasProperty("_ZWrite"))
                mat.SetInt("_ZWrite", 0);

            // GPU blend state — обязательно для URP 17 (Unity 6).
            // Без явного задания _SrcBlend/_DstBlend GPU не переключает режим смешения,
            // даже если _Surface=1 и keyword _SURFACE_TYPE_TRANSPARENT установлены.
            mat.SetInt("_SrcBlend",      (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend",      (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

            // URP Lit keywords
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHATEST_ON");

            // Standard shader keywords (fallback)
            mat.EnableKeyword("_ALPHABLEND_ON");

            // Render queue: Transparent = 3000
            mat.renderQueue = 3000;
        }
    }
}
