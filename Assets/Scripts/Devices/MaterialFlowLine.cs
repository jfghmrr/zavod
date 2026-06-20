using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Devices
{
    /// <summary>
    /// Визуализация потока материалов между производственным оборудованием
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class MaterialFlowLine : MonoBehaviour
    {
        [Header("Connection Data")]
        public MaterialFlowConnection connectionData;

        [Header("Connected Equipment")]
        public Transform source;
        public Transform target;

        [Header("Flow Type")]
        public MaterialFlowType flowType = MaterialFlowType.ConveyorBelt;
        public Color flowColor = Color.blue;

        [Header("Visual Settings")]
        public float lineWidth = 0.1f;
        public Material cableMaterial;

        [Header("Animation")]
        public bool animateFlow = true;
        public float animationSpeed = 2f;

        private LineRenderer lineRenderer;
        private float flowOffset = 0f;

        [Header("Color Settings")]
        public Color activeColor = Color.green;
        public Color warningColor = Color.yellow;
        public Color criticalColor = Color.red;
        public Color inactiveColor = Color.gray;

        void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            SetupLineRenderer();
        }

        void Start()
        {
            if (connectionData == null && source != null && target != null)
            {
                // Создаем данные соединения, если их нет
                connectionData = new MaterialFlowConnection(
                    source.GetComponent<ProductionEquipmentBase>()?.equipmentData.equipmentId ?? "unknown",
                    target.GetComponent<ProductionEquipmentBase>()?.equipmentData.equipmentId ?? "unknown",
                    MaterialFlowType.ConveyorBelt,
                    50f // 50 единиц в минуту по умолчанию
                );
            }

            UpdateCableVisuals();
        }

        void Update()
        {
            if (source != null && target != null)
            {
                UpdateCablePosition();
                UpdateCableColor();

                if (animateFlow && connectionData.isActive)
                {
                    AnimateFlowAnimation();
                }
            }
        }

        private void SetupLineRenderer()
        {
            if (lineRenderer == null) return;

            lineRenderer.positionCount = 2;
            lineRenderer.startWidth = lineWidth;
            lineRenderer.endWidth = lineWidth;
            lineRenderer.useWorldSpace = true;

            if (cableMaterial != null)
            {
                lineRenderer.material = cableMaterial;
            }
        }

        private void UpdateCablePosition()
        {
            if (lineRenderer == null || source == null || target == null) return;

            Vector3 startPos = source.position;
            Vector3 endPos = target.position;

            lineRenderer.SetPosition(0, startPos);
            lineRenderer.SetPosition(1, endPos);
        }

        private void UpdateCableColor()
        {
            if (lineRenderer == null || connectionData == null) return;

            Color targetColor = GetColorForConnection();
            lineRenderer.startColor = targetColor;
            lineRenderer.endColor = targetColor;
        }

        private Color GetColorForConnection()
        {
            if (!connectionData.isActive)
                return inactiveColor;

            if (connectionData.utilization > 90f)
                return criticalColor;
            else if (connectionData.utilization > 70f)
                return warningColor;
            else
                return activeColor;
        }

        private void AnimateFlowAnimation()
        {
            flowOffset += animationSpeed * Time.deltaTime;

            if (cableMaterial != null)
            {
                cableMaterial.SetFloat("_Offset", flowOffset);
            }

            // Альтернативная анимация через цвет
            if (lineRenderer != null && flowColor != Color.clear)
            {
                float pulse = Mathf.PingPong(Time.time * animationSpeed, 1f);
                Color animatedColor = Color.Lerp(flowColor * 0.5f, flowColor, pulse);
                lineRenderer.startColor = animatedColor;
                lineRenderer.endColor = animatedColor;
            }
        }

        private void UpdateCableVisuals()
        {
            UpdateCablePosition();
            UpdateCableColor();
        }

        /// <summary>
        /// Установить источник и цель соединения
        /// </summary>
        public void SetConnection(Transform source, Transform target, MaterialFlowConnection data = null)
        {
            this.source = source;
            this.target = target;

            if (data != null)
            {
                connectionData = data;
            }
            else
            {
                // Создаем новые данные соединения
                var sourceDev = source.GetComponent<ProductionEquipmentBase>();
                var targetDev = target.GetComponent<ProductionEquipmentBase>();

                if (sourceDev != null && targetDev != null)
                {
                    connectionData = new MaterialFlowConnection(
                        sourceDev.equipmentData.equipmentId,
                        targetDev.equipmentData.equipmentId,
                        flowType,
                        50f // 50 единиц в минуту по умолчанию
                    );
                }
            }

            UpdateCableVisuals();
        }

        /// <summary>
        /// Симуляция передачи данных
        /// </summary>
        public void SimulateDataTransfer(long bytes, long packets)
        {
            if (connectionData != null)
            {
                connectionData.UpdateActivity(bytes, packets);
            }
        }

        /// <summary>
        /// Включить/выключить соединение
        /// </summary>
        public void SetActive(bool active)
        {
            if (connectionData != null)
            {
                connectionData.isActive = active;
                UpdateCableColor();
            }
        }

        /// <summary>
        /// Получить информацию о потоке материалов
        /// </summary>
        public string GetInfo()
        {
            if (connectionData == null) return "Нет данных";

            string flowTypeName = flowType switch
            {
                MaterialFlowType.ConveyorBelt => "Конвейер",
                MaterialFlowType.ManualTransport => "Ручная транспортировка",
                MaterialFlowType.RoboticTransport => "Роботизированный транспорт",
                MaterialFlowType.PipelineFlow => "Трубопровод",
                _ => "Неизвестно"
            };

            return $"Тип потока: {flowTypeName}\n" +
                   $"Пропускная способность: {connectionData.throughput:F0} ед/мин\n" +
                   $"Загрузка: {connectionData.utilization:F1}%\n" +
                   $"Передано единиц: {connectionData.unitsTransferred}\n" +
                   $"Партий: {connectionData.batchesTransferred}\n" +
                   $"Статус: {(connectionData.isActive ? "Активно" : "Неактивно")}";
        }

        void OnDrawGizmos()
        {
            if (source != null && target != null)
            {
                Gizmos.color = connectionData?.isActive == true ? Color.green : Color.red;
                Gizmos.DrawLine(source.position, target.position);
            }
        }
    }
}
