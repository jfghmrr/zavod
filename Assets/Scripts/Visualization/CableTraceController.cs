using UnityEngine;
using System.Collections;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Контроллер кабельной трассы
    /// Визуализация физических соединений между оборудованием
    /// с анимацией потока данных и цветовой кодировкой состояния
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class CableTraceController : MonoBehaviour
    {
        [Header("Connection")]
        public Transform source;
        public Transform target;

        [Header("Cable Type")]
        public CableType cableType = CableType.Ethernet;

        [Header("Visual Settings")]
        public float cableWidth = 0.05f;
        public Color normalColor = new Color(0.3f, 0.3f, 0.3f);
        public Color activeColor = new Color(0.2f, 0.8f, 0.2f);
        public Color warningColor = new Color(1f, 0.8f, 0f);
        public Color criticalColor = new Color(1f, 0.2f, 0.2f);

        [Header("Flow Animation")]
        public bool animateFlow = true;
        public float flowSpeed = 2f;
        public float flowDashLength = 0.5f;
        public Texture flowTexture;

        [Header("Load Visualization")]
        [Tooltip("Изменять толщину кабеля в зависимости от нагрузки")]
        public bool visualizeLoad = true;
        [Range(0f, 100f)]
        public float currentLoad = 0f;
        public float minWidth = 0.03f;
        public float maxWidth = 0.15f;

        [Header("State")]
        public CableState state = CableState.Normal;
        public bool isActive = true;

        private LineRenderer lineRenderer;
        private Material cableMaterial;
        private float flowOffset = 0f;

        void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            SetupLineRenderer();
        }

        void Start()
        {
            UpdateCablePath();
            UpdateCableVisual();
        }

        void Update()
        {
            UpdateCablePath();

            if (animateFlow && isActive)
            {
                AnimateFlow();
            }

            if (visualizeLoad)
            {
                UpdateCableThickness();
            }
        }

        /// <summary>
        /// Настроить LineRenderer
        /// </summary>
        private void SetupLineRenderer()
        {
            if (lineRenderer == null) return;

            lineRenderer.useWorldSpace = true;
            lineRenderer.positionCount = 2;

            // Создаем материал для кабеля
            if (cableMaterial == null)
            {
                cableMaterial = new Material(Shader.Find("Sprites/Default"));
                cableMaterial.color = normalColor;

                if (flowTexture != null)
                {
                    cableMaterial.mainTexture = flowTexture;
                    cableMaterial.SetTextureScale("_MainTex", new Vector2(1, 1));
                }
            }

            lineRenderer.material = cableMaterial;
            lineRenderer.startWidth = cableWidth;
            lineRenderer.endWidth = cableWidth;

            // Настройка для плавных углов
            lineRenderer.numCornerVertices = 5;
            lineRenderer.numCapVertices = 5;
        }

        /// <summary>
        /// Обновить путь кабеля
        /// </summary>
        private void UpdateCablePath()
        {
            if (lineRenderer == null || source == null || target == null)
                return;

            Vector3 startPos = source.position;
            Vector3 endPos = target.position;

            if (cableType == CableType.CableTray)
            {
                float ceilingY = Mathf.Max(startPos.y, endPos.y) + 2.5f;
                Vector3 legUp = new Vector3(startPos.x, ceilingY, startPos.z);
                Vector3 legDown = new Vector3(endPos.x, ceilingY, endPos.z);
                lineRenderer.positionCount = 4;
                lineRenderer.SetPosition(0, startPos);
                lineRenderer.SetPosition(1, legUp);
                lineRenderer.SetPosition(2, legDown);
                lineRenderer.SetPosition(3, endPos);
            }
            else
            {
                if (lineRenderer.positionCount != 2)
                    lineRenderer.positionCount = 2;
                lineRenderer.SetPosition(0, startPos);
                lineRenderer.SetPosition(1, endPos);
            }
        }

        /// <summary>
        /// Обновить визуал кабеля
        /// </summary>
        private void UpdateCableVisual()
        {
            if (lineRenderer == null) return;

            Color targetColor = GetStateColor();
            lineRenderer.startColor = targetColor;
            lineRenderer.endColor = targetColor;

            if (cableMaterial != null)
            {
                cableMaterial.color = targetColor;
            }
        }

        /// <summary>
        /// Получить цвет по состоянию
        /// </summary>
        private Color GetStateColor()
        {
            if (!isActive)
                return normalColor * 0.5f;

            return state switch
            {
                CableState.Normal => activeColor,
                CableState.Warning => warningColor,
                CableState.Critical => criticalColor,
                CableState.Offline => normalColor,
                _ => normalColor
            };
        }

        /// <summary>
        /// Анимация потока данных
        /// </summary>
        private void AnimateFlow()
        {
            flowOffset += flowSpeed * Time.deltaTime;

            if (cableMaterial != null && flowTexture != null)
            {
                cableMaterial.SetTextureOffset("_MainTex", new Vector2(flowOffset, 0));
            }
            else
            {
                // Альтернативная анимация через изменение цвета
                float pulse = Mathf.PingPong(Time.time * flowSpeed, 1f);
                Color baseColor = GetStateColor();
                Color animatedColor = Color.Lerp(baseColor * 0.6f, baseColor, pulse);

                lineRenderer.startColor = animatedColor;
                lineRenderer.endColor = animatedColor;
            }
        }

        /// <summary>
        /// Обновить толщину кабеля по нагрузке
        /// </summary>
        private void UpdateCableThickness()
        {
            float normalizedLoad = currentLoad / 100f;
            float width = Mathf.Lerp(minWidth, maxWidth, normalizedLoad);

            lineRenderer.startWidth = width;
            lineRenderer.endWidth = width;
        }

        /// <summary>
        /// Установить соединение
        /// </summary>
        public void SetConnection(Transform sourceTransform, Transform targetTransform)
        {
            source = sourceTransform;
            target = targetTransform;
            UpdateCablePath();
        }

        /// <summary>
        /// Установить состояние
        /// </summary>
        public void SetState(CableState newState)
        {
            state = newState;
            UpdateCableVisual();
        }

        /// <summary>
        /// Установить нагрузку (0-100%)
        /// </summary>
        public void SetLoad(float load)
        {
            currentLoad = Mathf.Clamp(load, 0f, 100f);

            // Автоматически обновляем состояние по нагрузке
            if (currentLoad > 90f)
                SetState(CableState.Critical);
            else if (currentLoad > 70f)
                SetState(CableState.Warning);
            else
                SetState(CableState.Normal);
        }

        /// <summary>
        /// Включить/выключить кабель
        /// </summary>
        public void SetActive(bool active)
        {
            isActive = active;
            UpdateCableVisual();
        }

        /// <summary>
        /// Получить длину кабеля
        /// </summary>
        public float GetCableLength()
        {
            if (source == null || target == null)
                return 0f;

            return Vector3.Distance(source.position, target.position);
        }

        void OnDrawGizmos()
        {
            if (source != null && target != null)
            {
                Gizmos.color = isActive ? Color.green : Color.red;
                Gizmos.DrawLine(source.position, target.position);
            }
        }
    }

    public enum CableType
    {
        Ethernet,       // Сетевой кабель
        Fiber,          // Оптоволокно
        Power,          // Силовой кабель
        CableTray,      // Кабельный лоток
        Underground,    // Подземная трасса
        Aerial          // Воздушная линия
    }

    public enum CableState
    {
        Normal,         // Нормальное состояние
        Warning,        // Предупреждение (высокая нагрузка)
        Critical,       // Критическое (перегрузка)
        Offline         // Отключено
    }
}
