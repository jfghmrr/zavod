using UnityEngine;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Контроллер LOD для оборудования
    /// Автоматически переключает между иконкой и 3D-моделью
    /// на основе расстояния от камеры
    /// </summary>
    [RequireComponent(typeof(LODGroup))]
    public class EquipmentLODController : MonoBehaviour
    {
        [Header("LOD Meshes")]
        [Tooltip("Детальная 3D модель (близко)")]
        public GameObject detailedMesh;

        [Tooltip("Упрощенная модель (средне)")]
        public GameObject simplifiedMesh;

        [Tooltip("Иконка (далеко)")]
        public GameObject iconSprite;

        [Header("LOD Distances")]
        [Tooltip("Расстояние переключения на simplified")]
        public float simplifiedDistance = 10f;

        [Tooltip("Расстояние переключения на icon")]
        public float iconDistance = 30f;

        [Header("Icon Settings")]
        public Sprite iconTexture;
        public Color iconColor = Color.white;
        public float iconSize = 1f;

        private LODGroup lodGroup;
        private Camera mainCamera;
        private float currentDistance;

        void Awake()
        {
            lodGroup = GetComponent<LODGroup>();
            mainCamera = Camera.main;

            SetupLOD();
        }

        void Start()
        {
            // Создаем иконку если нет
            if (iconSprite == null)
            {
                CreateIconSprite();
            }
        }

        /// <summary>
        /// Настроить LOD Group
        /// </summary>
        private void SetupLOD()
        {
            if (lodGroup == null) return;

            LOD[] lods = new LOD[3];

            // LOD 0 - детальная модель (0% - 33%)
            if (detailedMesh != null)
            {
                lods[0] = new LOD(0.33f, detailedMesh.GetComponentsInChildren<Renderer>());
            }

            // LOD 1 - упрощенная модель (33% - 16%)
            if (simplifiedMesh != null)
            {
                lods[1] = new LOD(0.16f, simplifiedMesh.GetComponentsInChildren<Renderer>());
            }

            // LOD 2 - иконка (16% - 0%)
            if (iconSprite != null)
            {
                lods[2] = new LOD(0.01f, iconSprite.GetComponentsInChildren<Renderer>());
            }

            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();

            // Устанавливаем размер для расчета LOD
            lodGroup.size = CalculateBoundsSize();
        }

        /// <summary>
        /// Создать иконку-спрайт
        /// </summary>
        private void CreateIconSprite()
        {
            iconSprite = new GameObject("Icon");
            iconSprite.transform.SetParent(transform);
            iconSprite.transform.localPosition = Vector3.zero;

            // Создаем billboard спрайт
            var spriteRenderer = iconSprite.AddComponent<SpriteRenderer>();

            if (iconTexture != null)
            {
                spriteRenderer.sprite = iconTexture;
            }
            else
            {
                // Создаем простую иконку квадратом
                iconTexture = CreateSimpleIconSprite();
                spriteRenderer.sprite = iconTexture;
            }

            spriteRenderer.color = iconColor;
            iconSprite.transform.localScale = Vector3.one * iconSize;

            // Billboard эффект
            var billboard = iconSprite.AddComponent<Billboard>();
        }

        /// <summary>
        /// Создать простую иконку
        /// </summary>
        private Sprite CreateSimpleIconSprite()
        {
            // Создаем текстуру 64x64
            Texture2D tex = new Texture2D(64, 64);
            Color[] pixels = new Color[64 * 64];

            // Заполняем цветом с рамкой
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    bool isBorder = x < 2 || x > 61 || y < 2 || y > 61;
                    pixels[y * 64 + x] = isBorder ? Color.white : iconColor;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// Рассчитать размер bounds для LOD
        /// </summary>
        private float CalculateBoundsSize()
        {
            Bounds bounds = new Bounds(transform.position, Vector3.one);

            if (detailedMesh != null)
            {
                var renderers = detailedMesh.GetComponentsInChildren<Renderer>();
                foreach (var r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            return bounds.size.magnitude;
        }

        /// <summary>
        /// Получить текущий уровень LOD
        /// </summary>
        public int GetCurrentLODLevel()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;

            if (mainCamera == null || lodGroup == null)
                return 0;

            currentDistance = Vector3.Distance(transform.position, mainCamera.transform.position);

            if (currentDistance < simplifiedDistance)
                return 0; // Detailed
            else if (currentDistance < iconDistance)
                return 1; // Simplified
            else
                return 2; // Icon
        }

        /// <summary>
        /// Принудительно установить LOD уровень
        /// </summary>
        public void ForceLOD(int level)
        {
            if (lodGroup != null)
            {
                lodGroup.ForceLOD(level);
            }
        }

        void OnDrawGizmosSelected()
        {
            // Показываем сферы расстояний LOD
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, simplifiedDistance);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, iconDistance);
        }
    }

    /// <summary>
    /// Компонент для billboard эффекта (иконка всегда смотрит в камеру)
    /// </summary>
    public class Billboard : MonoBehaviour
    {
        private Camera mainCamera;

        void Start()
        {
            mainCamera = Camera.main;
        }

        void LateUpdate()
        {
            if (mainCamera != null)
            {
                transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.forward,
                                mainCamera.transform.rotation * Vector3.up);
            }
        }
    }
}
