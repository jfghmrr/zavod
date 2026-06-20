using UnityEngine;
using System.Collections.Generic;
using TelecomDigitalTwin.Devices;

namespace TelecomDigitalTwin.Visualization
{
    /// <summary>
    /// Рендерит кабельные соединения между сетевыми устройствами.
    /// Цвет кабеля отражает нагрузку на канал.
    /// </summary>
    public class NetworkCableRenderer : MonoBehaviour
    {
        public static NetworkCableRenderer Instance { get; private set; }

        [Header("Cable Settings")]
        public float cableWidth = 0.05f;
        public float updateInterval = 1f;
        public bool showCables = true;

        private readonly List<CableEntry> cables = new List<CableEntry>();
        private float nextUpdate = 0f;

        private class CableEntry
        {
            public NetworkDevice from;
            public NetworkDevice to;
            public LineRenderer lineRenderer;
            public GameObject gameObject;
            public AnimatedCableFlow flowAnimator;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Update()
        {
            if (Time.time >= nextUpdate)
            {
                UpdateCableColors();
                nextUpdate = Time.time + updateInterval;
            }
        }

        public void RegisterConnection(NetworkDevice from, NetworkDevice to)
        {
            // Check if already registered
            foreach (var c in cables)
                if ((c.from == from && c.to == to) || (c.from == to && c.to == from))
                    return;

            var go = new GameObject($"Cable_{from.deviceId}_{to.deviceId}");
            go.transform.SetParent(transform);

            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 3; // from, midpoint, to
            lr.startWidth = cableWidth;
            lr.endWidth = cableWidth;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;

            // Material
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var mat = new Material(sh);
            mat.color = Color.green;
            lr.material = mat;

            var entry = new CableEntry { from = from, to = to, lineRenderer = lr, gameObject = go };

            // Анимированный поток данных по кабелю
            var flow = go.AddComponent<AnimatedCableFlow>();
            Vector3 fromPos0 = from.transform.position + Vector3.up * 0.5f;
            Vector3 toPos0   = to.transform.position   + Vector3.up * 0.5f;
            Vector3 mid0     = (fromPos0 + toPos0) / 2f;
            mid0.y = Mathf.Max(fromPos0.y, toPos0.y) + 0.5f;
            flow.Initialize(new Vector3[] { fromPos0, mid0, toPos0 }, from, to);
            entry.flowAnimator = flow;

            cables.Add(entry);
            UpdateCablePositions(entry);
        }

        private void UpdateCablePositions(CableEntry cable)
        {
            if (cable.from == null || cable.to == null) return;

            Vector3 fromPos = cable.from.transform.position + Vector3.up * 0.5f;
            Vector3 toPos = cable.to.transform.position + Vector3.up * 0.5f;
            Vector3 mid = (fromPos + toPos) / 2f;
            mid.y = Mathf.Max(fromPos.y, toPos.y) + 0.5f; // slight arc

            cable.lineRenderer.SetPosition(0, fromPos);
            cable.lineRenderer.SetPosition(1, mid);
            cable.lineRenderer.SetPosition(2, toPos);

            // Обновить путь аниматора потока
            if (cable.flowAnimator != null)
                cable.flowAnimator.SetPath(new Vector3[] { fromPos, mid, toPos });
        }

        private void UpdateCableColors()
        {
            var toRemove = new List<CableEntry>();

            foreach (var cable in cables)
            {
                if (cable.from == null || cable.to == null)
                {
                    toRemove.Add(cable);
                    continue;
                }

                UpdateCablePositions(cable);

                float avgUtil = (cable.from.bandwidthUtilization + cable.to.bandwidthUtilization) / 2f;
                Color cableColor = GetLoadColor(avgUtil,
                    cable.from.state == NetworkDeviceState.Critical || cable.to.state == NetworkDeviceState.Critical);

                if (cable.lineRenderer.material != null)
                    cable.lineRenderer.material.color = cableColor;

                cable.gameObject.SetActive(showCables);
            }

            foreach (var c in toRemove)
            {
                if (c.gameObject != null) Destroy(c.gameObject);
                cables.Remove(c);
            }
        }

        private Color GetLoadColor(float utilization, bool hasCritical)
        {
            if (hasCritical) return Color.red;
            if (utilization > 80f) return new Color(1f, 0.2f, 0.2f);
            if (utilization > 60f) return new Color(1f, 0.6f, 0f);
            if (utilization > 40f) return new Color(1f, 1f, 0f);
            return new Color(0f, 0.8f, 0.3f);
        }

        public void SetCablesVisible(bool visible)
        {
            showCables = visible;
            foreach (var c in cables)
            {
                if (c.gameObject != null)
                    c.gameObject.SetActive(visible);
                if (c.flowAnimator != null)
                    c.flowAnimator.enabled = visible;
            }
        }

        public void SetFlowAnimationEnabled(bool enabled)
        {
            foreach (var c in cables)
                if (c.flowAnimator != null)
                    c.flowAnimator.enabled = enabled;
        }

        public int GetCableCount() => cables.Count;
    }
}
