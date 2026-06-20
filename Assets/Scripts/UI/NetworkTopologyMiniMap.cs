using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;
using TelecomDigitalTwin.Devices;

namespace TelecomDigitalTwin.UI
{
    /// <summary>
    /// Мини-карта сетевой топологии (узлы + рёбра).
    /// Работает как ребёнок указанного контейнера (host). Если host передан —
    /// сама становится контейнером (растягивается на весь host'а).
    /// Цвет узлов отражает текущее состояние устройства.
    /// Layout: world-position mirror — узлы располагаются в UI-rect в той же
    /// геометрии, что и в 3D-сцене (mapping XZ → UI), с лёгким min-distance
    /// spread, чтобы не слипались очень близкие узлы (стойки в серверной).
    /// Альтернативный force-directed layout сохранён в ApplyClusteredForceDirected,
    /// но не используется в BuildLayout.
    /// </summary>
    public class NetworkTopologyMiniMap : MonoBehaviour
    {
        public static NetworkTopologyMiniMap Instance { get; private set; }

        // Границы сцены в мировых координатах (X, Z)
        private const float WorldXMin = -90f, WorldXMax = 90f;
        private const float WorldZMin = -25f, WorldZMax = 70f;

        // ─── Layout параметры ───────────────────────────────────────────
        private const int   LayoutIterations    = 28;    // внутри-кластерных итераций
        private const float MinNodeDistance     = 32f;   // мин. расстояние между центрами узлов
        private const float IdealEdgeLength     = 50f;   // идеальная длина связи внутри кластера
        private const float RepulsionForce      = 900f;  // сила отталкивания (внутри кластера)
        private const float AttractionForce     = 0.05f; // сила притяжения по рёбрам
        private const float ClusterPullForce    = 0.045f;// притяжение к центру кластера
        private const float MaxStepPerIter      = 6f;    // ограничение шага за итерацию
        private const float EdgePad             = 10f;   // отступ от краёв карты
        private const float ClusterRadiusFactor = 0.15f; // радиус кластера в долях min(w,h)
        private const float ClusterLabelY       = 0.93f; // позиция Y подписи кластера (norm.)

        // ─── Размеры ────────────────────────────────────────────────────
        // Увеличенные узлы + расширенная hit-area для удобства клика.
        private const float HitAreaSize = 36f;

        private RectTransform mapPanel;
        private readonly Dictionary<NetworkDevice, NodeView> nodeViews = new Dictionary<NetworkDevice, NodeView>();
        private readonly List<EdgeView> edges = new List<EdgeView>();
        private Vector2 _lastMapSize = Vector2.zero;
        private bool _built = false;

        private float nextUpdate = 0f;
        private const float UpdateInterval = 0.5f;

        // Кэшированный спрайт-кружок для узлов
        private static Sprite _circleSprite;

        // Tooltip
        private RectTransform _tooltipRoot;
        private Text _tooltipText;

        // Сохранённые layout-позиции (после force-directed) — для пересчёта при ресайзе
        private readonly Dictionary<NetworkDevice, Vector2> _normalizedPos = new Dictionary<NetworkDevice, Vector2>();

        private class NodeView
        {
            public NetworkDevice device;
            public RectTransform root;
            public Image nodeImage;
            public RectTransform hitArea;
            public Coroutine hoverRoutine;
        }

        private class EdgeView
        {
            public NetworkDevice a;
            public NetworkDevice b;
            public RectTransform rt;
            public Image img;
            public Color baseColor;
            public bool highlighted;
            public bool interCluster;
        }

        // ─── Кластеры по зданиям ────────────────────────────────────────
        private enum Cluster { Production = 0, ServerRoom = 1, Administration = 2 }

        // Нормализованные центры кластеров (в долях rect карты)
        private static readonly Vector2[] ClusterCenters =
        {
            new Vector2(0.18f, 0.50f),  // Корпус А — Производственный
            new Vector2(0.50f, 0.55f),  // Корпус B — Серверная / ЦОД
            new Vector2(0.82f, 0.50f),  // Корпус В — Административный
        };

        private static readonly string[] ClusterLabels =
        {
            "КОРПУС А",
            "СЕРВЕРНАЯ / ЦОД",
            "КОРПУС В",
        };

        private readonly Dictionary<NetworkDevice, Cluster> _deviceCluster = new Dictionary<NetworkDevice, Cluster>();

        private static Cluster GetCluster(NetworkDevice dev)
        {
            // Приоритет — по deviceId (надёжнее, чем location).
            string id = dev != null && dev.deviceId != null ? dev.deviceId : string.Empty;
            if (id.Length > 0)
            {
                if (id.StartsWith("ASW-PROD") || id.StartsWith("AP-PROD") || id.StartsWith("DSW-PROD"))
                    return Cluster.Production;
                if (id.StartsWith("DSW-ADMIN") || id.StartsWith("ASW-ADMIN") || id.StartsWith("AP-ADMIN"))
                    return Cluster.Administration;
                if (id.StartsWith("CORE-") || id.StartsWith("FW-") || id.StartsWith("LB-")
                    || id.StartsWith("DSW-CORE") || id.StartsWith("SRV-"))
                    return Cluster.ServerRoom;
            }

            // Fallback — по location.
            string loc = dev != null && dev.location != null ? dev.location : string.Empty;
            if (!string.IsNullOrEmpty(loc))
            {
                if (loc.StartsWith("Корпус А") || loc.StartsWith("Цех")) return Cluster.Production;
                if (loc.StartsWith("Серверная") || loc.StartsWith("ЦОД")) return Cluster.ServerRoom;
                if (loc.StartsWith("Корпус В") || loc.StartsWith("Корпус Б")
                    || loc.StartsWith("Офис") || loc.StartsWith("Админ")) return Cluster.Administration;
            }

            return Cluster.ServerRoom; // дефолт — центр
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        /// <summary>
        /// Строит мини-карту внутри переданного контейнера (host).
        /// Если host == null, использует собственный родитель.
        /// </summary>
        public void Build(Transform host)
        {
            if (host == null) host = transform.parent;
            CreateMapPanel(host);
            ClearChildren();
            BuildLayout();
            _built = true;
        }

        private void ClearChildren()
        {
            nodeViews.Clear();
            edges.Clear();
            _normalizedPos.Clear();
            _deviceCluster.Clear();
            for (int i = mapPanel.childCount - 1; i >= 0; i--)
            {
                var child = mapPanel.GetChild(i);
                // Не трогаем сам tooltip, если он уже создан внутри панели — пересоздадим
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
            _tooltipRoot = null;
            _tooltipText = null;
        }

        private void CreateMapPanel(Transform parent)
        {
            mapPanel = GetComponent<RectTransform>();
            if (mapPanel == null) mapPanel = gameObject.AddComponent<RectTransform>();

            transform.SetParent(parent, false);
            mapPanel.anchorMin = Vector2.zero;
            mapPanel.anchorMax = Vector2.one;
            mapPanel.offsetMin = Vector2.zero;
            mapPanel.offsetMax = Vector2.zero;
            mapPanel.pivot = new Vector2(0.5f, 0.5f);

            var bg = GetComponent<Image>();
            if (bg == null) bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.12f, 0.18f, 0.55f);
            bg.raycastTarget = false;
        }

        private void BuildLayout()
        {
            if (NetworkDevice.AllDevices.Count == 0 || mapPanel == null) return;

            // КРИТИЧНО: снапшот коллекции AllDevices. Иначе если устройство добавляется
            // во время Build() (например при первом запуске сцены), foreach падает
            // с InvalidOperationException ("Collection was modified") → карта пустая.
            var allDevs = new List<NetworkDevice>(NetworkDevice.AllDevices);

            Vector2 mapSize = GetMapSize();
            if (mapSize.x < 10f || mapSize.y < 10f) return;

            // ── 1. Кластеризация (используется только для подсветки inter-cluster рёбер) ──
            _deviceCluster.Clear();
            foreach (var dev in allDevs)
            {
                if (dev == null) continue;
                _deviceCluster[dev] = GetCluster(dev);
            }

            // ── 2. Bounding box по world XZ всех устройств ────────────
            // World-position mirror: узлы располагаются в UI-rect в той же геометрии,
            // что и в 3D-сцене — корпус А слева, серверная по центру, корпус В справа,
            // внутри зданий узлы повторяют реальное расположение.
            float minX = float.MaxValue, maxX = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var d in allDevs)
            {
                if (d == null) continue;
                Vector3 p = d.transform.position;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }
            float dx = Mathf.Max(1f, maxX - minX);
            float dz = Mathf.Max(1f, maxZ - minZ);

            // Padding: 8% по X, 12% по Y (больше снизу/сверху под подписи кластеров).
            // ВАЖНО: topReserve — место КАК РАЗ под подписи кластеров, чтобы они
            // не залезали на верхние узлы. Подпись = 18px высоты + ~14px зазор + радиус узла ~13px.
            float padX = mapSize.x * 0.08f;
            float padY = mapSize.y * 0.12f;
            float topReserve = 85f;     // резерв сверху под подписи кластеров (~4× высоты текста)
            float usableW = mapSize.x - 2f * padX;
            float usableH = mapSize.y - 2f * padY - topReserve;
            if (usableW < 10f) usableW = mapSize.x - 4f;
            if (usableH < 10f) usableH = mapSize.y - 4f;

            // ── 3. Mirror world XZ → UI rect ──────────────────────────
            var positions = new Dictionary<NetworkDevice, Vector2>();
            foreach (var d in allDevs)
            {
                if (d == null) continue;
                Vector3 p = d.transform.position;
                float nx = (p.x - minX) / dx;
                float nz = (p.z - minZ) / dz;
                positions[d] = new Vector2(padX + nx * usableW, padY + nz * usableH);
            }

            // ── 4. Список уникальных рёбер ────────────────────────────
            var edgePairs = new List<(NetworkDevice a, NetworkDevice b)>();
            var drawn = new HashSet<string>();
            foreach (var dev in allDevs)
            {
                if (dev == null) continue;
                // Снапшот connectedDevices — он тоже может меняться при инициализации.
                var connections = new List<NetworkDevice>(dev.connectedDevices);
                foreach (var other in connections)
                {
                    if (other == null) continue;
                    string key = dev.deviceId.CompareTo(other.deviceId) < 0
                        ? $"{dev.deviceId}_{other.deviceId}"
                        : $"{other.deviceId}_{dev.deviceId}";
                    if (drawn.Contains(key)) continue;
                    drawn.Add(key);
                    edgePairs.Add((dev, other));
                }
            }

            // ── 5. Мягкое отталкивание при overlap (6 итераций, minDist=44px) ──
            // Узлы могут лежать очень близко в world space (стойки в серверной).
            // Раздвигаем их, чтобы метки и hit-area не слипались.
            ApplyMinDistanceSpread(positions, mapSize, minDist: 44f, iterations: 6);

            // Сохраняем нормализованные [0..1] позиции — для ресайза карты
            foreach (var kv in positions)
            {
                _normalizedPos[kv.Key] = new Vector2(
                    Mathf.InverseLerp(0f, mapSize.x, kv.Value.x),
                    Mathf.InverseLerp(0f, mapSize.y, kv.Value.y));
            }

            // ── 6. Подписи кластеров — над bounding box узлов каждого кластера ──
            CreateClusterLabelsByPositions(positions, mapSize);

            // ── 7. Рисуем рёбра (под узлами) ──────────────────────────
            foreach (var (a, b) in edgePairs)
            {
                Vector2 posA = positions[a];
                Vector2 posB = positions[b];
                bool inter = _deviceCluster.TryGetValue(a, out var ca)
                          && _deviceCluster.TryGetValue(b, out var cb) && ca != cb;
                var ev = CreateEdge(mapPanel, posA, posB, inter);
                ev.a = a; ev.b = b;
                ev.interCluster = inter;
                edges.Add(ev);
            }

            // ── 8. Рисуем узлы (поверх) ───────────────────────────────
            foreach (var dev in allDevs)
            {
                if (dev == null || !positions.ContainsKey(dev)) continue;
                Vector2 pos = positions[dev];
                var nv = CreateNode(mapPanel, dev, pos);
                nodeViews[dev] = nv;
            }

            // ── 9. Tooltip (создаётся поверх всех узлов) ──────────────
            CreateTooltip();

            _lastMapSize = mapSize;
        }

        /// <summary>
        /// Мягкое отталкивание для узлов, лежащих слишком близко.
        /// Не меняет общую геометрию (mirror world XZ остаётся),
        /// только раздвигает пары с distance &lt; minDist на половину разности.
        /// </summary>
        private void ApplyMinDistanceSpread(
            Dictionary<NetworkDevice, Vector2> pos,
            Vector2 mapSize,
            float minDist,
            int iterations)
        {
            // Снапшот ключей — мутируем pos[k] внутри foreach.
            var keys = new List<NetworkDevice>(pos.Keys);
            float border = 14f;

            for (int iter = 0; iter < iterations; iter++)
            {
                for (int i = 0; i < keys.Count; i++)
                {
                    var a = keys[i];
                    Vector2 pa = pos[a];
                    for (int j = i + 1; j < keys.Count; j++)
                    {
                        var b = keys[j];
                        Vector2 pb = pos[b];
                        Vector2 delta = pa - pb;
                        float dist = delta.magnitude;
                        if (dist < minDist && dist > 0.001f)
                        {
                            Vector2 push = delta.normalized * (minDist - dist) * 0.55f;
                            pa += push;
                            pb -= push;
                            pos[a] = pa;
                            pos[b] = pb;
                        }
                        else if (dist <= 0.001f)
                        {
                            // Перекрытие 1:1 — детерминированный мини-сдвиг по индексу.
                            float ang = (i * 137.5f + j * 13.7f) * Mathf.Deg2Rad;
                            Vector2 push = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * minDist * 0.5f;
                            pa += push;
                            pb -= push;
                            pos[a] = pa;
                            pos[b] = pb;
                        }
                    }
                }

                // Clamp в границы карты после каждой итерации.
                for (int k = 0; k < keys.Count; k++)
                {
                    var key = keys[k];
                    Vector2 p = pos[key];
                    pos[key] = new Vector2(
                        Mathf.Clamp(p.x, border, mapSize.x - border),
                        Mathf.Clamp(p.y, border, mapSize.y - border));
                }
            }
        }

        private void CreateClusterLabels(Vector2 mapSize)
        {
            for (int i = 0; i < ClusterCenters.Length; i++)
            {
                var go = new GameObject($"ClusterLabel_{i}", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(mapPanel, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot     = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(120f, 14f);
                rt.anchoredPosition = new Vector2(
                    ClusterCenters[i].x * mapSize.x,
                    ClusterLabelY      * mapSize.y);

                var txt = go.GetComponent<Text>();
                txt.font          = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                txt.fontSize      = 10;
                txt.alignment     = TextAnchor.MiddleCenter;
                txt.color         = new Color(0.70f, 0.85f, 1f, 0.65f);
                txt.raycastTarget = false;
                txt.text          = ClusterLabels[i];

                // Подписи под рёбрами и узлами по z-order (рисуются первыми).
                rt.SetAsFirstSibling();
            }
        }

        /// <summary>
        /// Размещает подписи кластеров над bounding box узлов каждого кластера.
        /// Если в кластере нет узлов — подпись не создаётся.
        /// </summary>
        private void CreateClusterLabelsByPositions(Dictionary<NetworkDevice, Vector2> positions, Vector2 mapSize)
        {
            for (int i = 0; i < ClusterCenters.Length; i++)
            {
                Cluster cl = (Cluster)i;

                // Bounding box узлов этого кластера.
                float minX = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                int count = 0;
                foreach (var kv in positions)
                {
                    if (!_deviceCluster.TryGetValue(kv.Key, out var c) || c != cl) continue;
                    if (kv.Value.x < minX) minX = kv.Value.x;
                    if (kv.Value.x > maxX) maxX = kv.Value.x;
                    if (kv.Value.y > maxY) maxY = kv.Value.y;
                    count++;
                }
                if (count == 0) continue;

                float centerX = (minX + maxX) * 0.5f;
                // Зазор от верхнего узла: радиус узла ~13px + полувысота подписи ~10px + воздух 14px = ~38px
                float labelY = Mathf.Min(mapSize.y - 14f, maxY + 60f);
                // И не ниже нуля (на случай очень маленьких карт).
                labelY = Mathf.Max(14f, labelY);
                // X-клэмп тоже — чтобы подпись не уезжала за край.
                centerX = Mathf.Clamp(centerX, 90f, mapSize.x - 90f);

                var go = new GameObject($"ClusterLabel_{i}", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(mapPanel, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot     = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(180f, 18f);
                rt.anchoredPosition = new Vector2(centerX, labelY);

                var txt = go.GetComponent<Text>();
                txt.font          = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                txt.fontSize      = 11;
                txt.alignment     = TextAnchor.MiddleCenter;
                txt.fontStyle     = FontStyle.Bold;
                txt.color         = new Color(0.95f, 0.98f, 1f, 0.75f);
                txt.raycastTarget = false;
                txt.text          = ClusterLabels[i];

                // Подписи под рёбрами и узлами по z-order (рисуются первыми).
                rt.SetAsFirstSibling();
            }
        }

        private void ApplyClusteredForceDirected(
            Dictionary<NetworkDevice, Vector2> pos,
            List<(NetworkDevice a, NetworkDevice b)> edgePairs,
            Vector2 mapSize,
            float clusterRadius)
        {
            // Группируем устройства по кластерам.
            var groups = new Dictionary<Cluster, List<NetworkDevice>>();
            foreach (var kv in _deviceCluster)
            {
                if (!groups.TryGetValue(kv.Value, out var list))
                    groups[kv.Value] = list = new List<NetworkDevice>();
                list.Add(kv.Key);
            }

            // Внутри-кластерные рёбра — только они тянут узлы.
            var intraEdges = new List<(NetworkDevice a, NetworkDevice b)>(edgePairs.Count);
            foreach (var (a, b) in edgePairs)
            {
                if (_deviceCluster.TryGetValue(a, out var ca)
                 && _deviceCluster.TryGetValue(b, out var cb)
                 && ca == cb)
                    intraEdges.Add((a, b));
            }

            var disp = new Dictionary<NetworkDevice, Vector2>(pos.Count);

            // КРИТИЧНО: снапшот ключей. В Mono enumerator Dictionary.KeyCollection
            // бросает InvalidOperationException даже при set existing key через
            // pos[d] = newPos внутри foreach. Без снапшота force-directed падает
            // на первой же итерации → BuildLayout не доходит до создания узлов
            // и мини-карта пустая.
            var keys = new List<NetworkDevice>(pos.Keys);

            for (int iter = 0; iter < LayoutIterations; iter++)
            {
                foreach (var d in keys) disp[d] = Vector2.zero;

                // ── Отталкивание ВНУТРИ кластера ──
                foreach (var kv in groups)
                {
                    var list = kv.Value;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var dA = list[i];
                        Vector2 pA = pos[dA];
                        for (int j = i + 1; j < list.Count; j++)
                        {
                            var dB = list[j];
                            Vector2 delta = pA - pos[dB];
                            float dist = delta.magnitude;
                            if (dist < 0.01f)
                            {
                                delta = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
                                dist = delta.magnitude;
                            }
                            float force = RepulsionForce / (dist * dist);
                            if (dist < MinNodeDistance) force *= 2.5f;
                            Vector2 push = delta.normalized * force;
                            disp[dA] = disp[dA] + push;
                            disp[dB] = disp[dB] - push;
                        }
                    }
                }

                // ── Притяжение по внутри-кластерным рёбрам ──
                foreach (var (a, b) in intraEdges)
                {
                    if (!pos.ContainsKey(a) || !pos.ContainsKey(b)) continue;
                    Vector2 delta = pos[b] - pos[a];
                    float dist = delta.magnitude;
                    if (dist < 0.01f) continue;
                    float diff = dist - IdealEdgeLength;
                    Vector2 pull = delta.normalized * (diff * AttractionForce * dist);
                    disp[a] = disp[a] + pull;
                    disp[b] = disp[b] - pull;
                }

                // ── Притяжение к центру своего кластера ──
                foreach (var kv in _deviceCluster)
                {
                    var dev = kv.Key;
                    Vector2 center = new Vector2(
                        ClusterCenters[(int)kv.Value].x * mapSize.x,
                        ClusterCenters[(int)kv.Value].y * mapSize.y);
                    Vector2 delta = center - pos[dev];
                    float dist = delta.magnitude;
                    // Резко усиливаем pull когда узел сильно вне радиуса кластера.
                    float over = Mathf.Max(0f, dist - clusterRadius);
                    float pullScale = ClusterPullForce + over / Mathf.Max(1f, clusterRadius) * 0.25f;
                    disp[dev] = disp[dev] + delta * pullScale;
                }

                // ── Применяем смещение ──
                float padX = EdgePad, padY = EdgePad;
                foreach (var d in keys)
                {
                    Vector2 step = disp[d];
                    float mag = step.magnitude;
                    if (mag > MaxStepPerIter) step = step / mag * MaxStepPerIter;

                    Vector2 newPos = pos[d] + step;
                    // Жёсткое ограничение в радиусе кластера (запрещаем выход за границы зоны).
                    if (_deviceCluster.TryGetValue(d, out var cl))
                    {
                        Vector2 c = new Vector2(
                            ClusterCenters[(int)cl].x * mapSize.x,
                            ClusterCenters[(int)cl].y * mapSize.y);
                        Vector2 off = newPos - c;
                        float r = off.magnitude;
                        // Берём чуть больший радиус для гибкости (1.15x).
                        float maxR = clusterRadius * 1.15f;
                        if (r > maxR && r > 0.01f) newPos = c + off / r * maxR;
                    }
                    // Запас от подписи сверху — оставляем место.
                    float topPad = mapSize.y * (1f - ClusterLabelY) + 6f;
                    newPos.x = Mathf.Clamp(newPos.x, padX, mapSize.x - padX);
                    newPos.y = Mathf.Clamp(newPos.y, padY, mapSize.y - topPad);
                    pos[d] = newPos;
                }
            }
        }

        private Vector2 GetMapSize()
        {
            if (mapPanel == null) return new Vector2(200f, 130f);
            return new Vector2(
                mapPanel.rect.width  > 10f ? mapPanel.rect.width  : 200f,
                mapPanel.rect.height > 10f ? mapPanel.rect.height : 130f);
        }

        // ─── Update ───────────────────────────────────────────────────────

        private void Update()
        {
            // Safety net: если Build не сработал (mapPanel=null или 0 узлов в build'е)
            // и устройства уже зарегистрированы — пробуем построить заново раз в 0.5с.
            if ((!_built || mapPanel == null || nodeViews.Count == 0) &&
                NetworkDevice.AllDevices.Count > 0 &&
                Time.time >= nextUpdate)
            {
                nextUpdate = Time.time + 0.5f;
                Build(transform.parent);
                return;
            }

            if (!_built || mapPanel == null) return;
            if (Time.time < nextUpdate) return;
            nextUpdate = Time.time + UpdateInterval;

            // Safety net 2: если количество реальных connections выросло (например
            // inter-building связи добавились через ConnectInterBuildingDelayed
            // ПОСЛЕ первого Build) — пересоберём карту чтобы отрисовать новые рёбра.
            int actualEdges = CountUniqueRealEdges();
            if (actualEdges > edges.Count)
            {
                Build(transform.parent);
                return;
            }

            RelayoutIfNeeded();
            UpdateNodeColors();
            UpdateEdgeColors();
        }

        // Подсчитать сколько уникальных пар соединений сейчас есть в реальных данных.
        private int CountUniqueRealEdges()
        {
            var seen = new HashSet<string>();
            foreach (var d in NetworkDevice.AllDevices)
            {
                if (d == null) continue;
                foreach (var o in d.connectedDevices)
                {
                    if (o == null || string.IsNullOrEmpty(d.deviceId) || string.IsNullOrEmpty(o.deviceId)) continue;
                    string key = string.Compare(d.deviceId, o.deviceId) < 0
                        ? d.deviceId + "|" + o.deviceId
                        : o.deviceId + "|" + d.deviceId;
                    seen.Add(key);
                }
            }
            return seen.Count;
        }

        private void RelayoutIfNeeded()
        {
            if (mapPanel == null) return;
            Vector2 currentSize = GetMapSize();
            if ((currentSize - _lastMapSize).sqrMagnitude < 1f) return;
            _lastMapSize = currentSize;

            // Используем нормализованные позиции, рассчитанные после force-directed
            foreach (var kv in nodeViews)
            {
                if (kv.Key == null || kv.Value == null || kv.Value.root == null) continue;
                if (!_normalizedPos.TryGetValue(kv.Key, out Vector2 npos)) continue;
                kv.Value.root.anchoredPosition = new Vector2(npos.x * currentSize.x, npos.y * currentSize.y);
            }

            // Подписи кластеров — пересчитываем bounding box по нормализованным
            // позициям узлов и ставим над верхним узлом каждого кластера.
            for (int i = 0; i < ClusterCenters.Length; i++)
            {
                var labelTr = mapPanel.Find($"ClusterLabel_{i}") as RectTransform;
                if (labelTr == null) continue;

                Cluster cl = (Cluster)i;
                float minX = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                int count = 0;
                foreach (var kv in _normalizedPos)
                {
                    if (!_deviceCluster.TryGetValue(kv.Key, out var c) || c != cl) continue;
                    float px = kv.Value.x * currentSize.x;
                    float py = kv.Value.y * currentSize.y;
                    if (px < minX) minX = px;
                    if (px > maxX) maxX = px;
                    if (py > maxY) maxY = py;
                    count++;
                }
                if (count == 0) { labelTr.gameObject.SetActive(false); continue; }

                float centerX = Mathf.Clamp((minX + maxX) * 0.5f, 90f, currentSize.x - 90f);
                float labelY  = Mathf.Clamp(maxY + 60f, 14f, currentSize.y - 14f);
                labelTr.anchoredPosition = new Vector2(centerX, labelY);
            }
        }

        private void UpdateNodeColors()
        {
            foreach (var kv in nodeViews)
            {
                if (kv.Key == null || kv.Value == null || kv.Value.nodeImage == null) continue;
                kv.Value.nodeImage.color = kv.Key.GetStateColor();
            }
        }

        private void UpdateEdgeColors()
        {
            if (mapPanel == null) return;
            Vector2 mapSize = GetMapSize();

            foreach (var ev in edges)
            {
                if (ev.a == null || ev.b == null || ev.rt == null) continue;

                Vector2 posA = GetAnchoredPos(ev.a, mapSize);
                Vector2 posB = GetAnchoredPos(ev.b, mapSize);
                UpdateEdgeTransform(ev.rt, posA, posB, ev.interCluster);

                float avg = (ev.a.bandwidthUtilization + ev.b.bandwidthUtilization) / 2f;
                Color ec;
                if (ev.a.state == NetworkDeviceState.Critical || ev.b.state == NetworkDeviceState.Critical)
                    ec = new Color(1f, 0.40f, 0.40f, 0.85f);
                else if (avg > 70f) ec = new Color(0.95f, 0.65f, 0.25f, 0.80f);
                else if (ev.interCluster) ec = new Color(0.40f, 0.85f, 1.00f, 0.70f);
                else                ec = new Color(0.50f, 0.70f, 0.90f, 0.40f);

                ev.baseColor = ec;
                if (ev.img != null && !ev.highlighted) ev.img.color = ec;
            }
        }

        private Vector2 GetAnchoredPos(NetworkDevice dev, Vector2 mapSize)
        {
            if (_normalizedPos.TryGetValue(dev, out Vector2 n))
                return new Vector2(n.x * mapSize.x, n.y * mapSize.y);
            return WorldToMap(dev.transform.position, mapSize);
        }

        // ─── Builders ────────────────────────────────────────────────────

        private NodeView CreateNode(Transform parent, NetworkDevice dev, Vector2 anchoredPos)
        {
            float size = GetNodeSize(dev.deviceType);

            // Корневой контейнер (родитель для самого узла + расширенной hit-area)
            var rootGo = new GameObject($"Node_{dev.deviceId}", typeof(RectTransform));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(HitAreaSize, HitAreaSize);
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0f, 0f);
            rootRt.pivot     = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = anchoredPos;

            // Hit-area (большой невидимый прямоугольник для клика и hover)
            var hitGo = new GameObject("HitArea", typeof(RectTransform), typeof(Image), typeof(Button));
            hitGo.transform.SetParent(rootGo.transform, false);
            var hitRt = hitGo.GetComponent<RectTransform>();
            hitRt.anchorMin = Vector2.zero;
            hitRt.anchorMax = Vector2.one;
            hitRt.offsetMin = Vector2.zero;
            hitRt.offsetMax = Vector2.zero;
            var hitImg = hitGo.GetComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f); // прозрачный
            hitImg.raycastTarget = true;

            // Видимый узел (кружок)
            var nodeGo = new GameObject("Visual", typeof(RectTransform), typeof(Image));
            nodeGo.transform.SetParent(rootGo.transform, false);
            var nodeRt = nodeGo.GetComponent<RectTransform>();
            nodeRt.sizeDelta = new Vector2(size, size);
            nodeRt.anchorMin = nodeRt.anchorMax = new Vector2(0.5f, 0.5f);
            nodeRt.pivot     = new Vector2(0.5f, 0.5f);
            nodeRt.anchoredPosition = Vector2.zero;

            var img = nodeGo.GetComponent<Image>();
            img.sprite = GetCircleSprite();
            img.color = dev.GetStateColor();
            img.raycastTarget = false;

            var nv = new NodeView
            {
                device = dev,
                root = rootRt,
                nodeImage = img,
                hitArea = hitRt
            };

            var btn = hitGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            var capturedDev = dev;
            btn.onClick.AddListener(() => OnNodeClicked(capturedDev));

            // Hover (PointerEnter/Exit) — через EventTrigger
            var trigger = hitGo.AddComponent<EventTrigger>();

            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener((data) => OnNodeHoverEnter(nv));
            trigger.triggers.Add(enter);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener((data) => OnNodeHoverExit(nv));
            trigger.triggers.Add(exit);

            return nv;
        }

        private EdgeView CreateEdge(Transform parent, Vector2 from, Vector2 to, bool interCluster)
        {
            var go = new GameObject(interCluster ? "Edge_Inter" : "Edge", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            var img = go.GetComponent<Image>();
            Color baseColor = interCluster
                ? new Color(0.40f, 0.85f, 1.00f, 0.70f)   // AccentCyan — соединение между зданиями
                : new Color(0.50f, 0.70f, 0.90f, 0.40f);  // обычное внутри-кластерное
            img.color = baseColor;
            img.raycastTarget = false;

            UpdateEdgeTransform(rt, from, to, interCluster);
            return new EdgeView { rt = rt, img = img, baseColor = baseColor };
        }

        private static void UpdateEdgeTransform(RectTransform edge, Vector2 from, Vector2 to, bool interCluster)
        {
            Vector2 dir = to - from;
            float len  = dir.magnitude;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            float thickness = interCluster ? 3.0f : 2.4f;
            edge.sizeDelta      = new Vector2(Mathf.Max(len, 1f), thickness);
            edge.anchoredPosition = (from + to) * 0.5f;
            edge.localRotation  = Quaternion.Euler(0f, 0f, angle);
        }

        // ─── Tooltip ─────────────────────────────────────────────────────

        private void CreateTooltip()
        {
            var ttGo = new GameObject("Tooltip", typeof(RectTransform), typeof(Image));
            ttGo.transform.SetParent(mapPanel, false);
            _tooltipRoot = ttGo.GetComponent<RectTransform>();
            _tooltipRoot.anchorMin = _tooltipRoot.anchorMax = new Vector2(0f, 0f);
            _tooltipRoot.pivot = new Vector2(0.5f, 0f);
            _tooltipRoot.sizeDelta = new Vector2(140f, 20f);

            var bg = ttGo.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.07f, 0.12f, 0.92f);
            bg.raycastTarget = false;

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(ttGo.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(6f, 2f);
            txtRt.offsetMax = new Vector2(-6f, -2f);

            _tooltipText = txtGo.GetComponent<Text>();
            _tooltipText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _tooltipText.fontSize = 11;
            _tooltipText.alignment = TextAnchor.MiddleCenter;
            _tooltipText.color = new Color(1f, 1f, 1f, 0.95f);
            _tooltipText.raycastTarget = false;
            _tooltipText.text = "";

            _tooltipRoot.gameObject.SetActive(false);
        }

        private void ShowTooltip(NodeView nv)
        {
            if (_tooltipRoot == null || _tooltipText == null || nv == null || nv.device == null) return;
            string label = !string.IsNullOrEmpty(nv.device.deviceName) ? nv.device.deviceName : nv.device.deviceId;
            _tooltipText.text = label;

            // Подгоняем ширину по тексту
            var generator = new TextGenerator();
            var settings = _tooltipText.GetGenerationSettings(new Vector2(500f, 20f));
            float preferred = generator.GetPreferredWidth(label, settings) + 16f;
            _tooltipRoot.sizeDelta = new Vector2(Mathf.Clamp(preferred, 60f, 240f), 20f);

            // Позиционируем над узлом (со смещением +HitAreaSize/2 + 6)
            Vector2 nodePos = nv.root.anchoredPosition;
            float yOffset = HitAreaSize * 0.5f + 4f;
            float x = Mathf.Clamp(nodePos.x, _tooltipRoot.sizeDelta.x * 0.5f + 2f, GetMapSize().x - _tooltipRoot.sizeDelta.x * 0.5f - 2f);
            _tooltipRoot.anchoredPosition = new Vector2(x, nodePos.y + yOffset);

            _tooltipRoot.SetAsLastSibling();
            _tooltipRoot.gameObject.SetActive(true);
        }

        private void HideTooltip()
        {
            if (_tooltipRoot != null) _tooltipRoot.gameObject.SetActive(false);
        }

        // ─── Hover ───────────────────────────────────────────────────────

        private void OnNodeHoverEnter(NodeView nv)
        {
            if (nv == null || nv.nodeImage == null) return;
            if (nv.hoverRoutine != null) StopCoroutine(nv.hoverRoutine);
            nv.hoverRoutine = StartCoroutine(ScaleTo(nv.nodeImage.rectTransform, 1.35f, 0.10f));
            nv.root.SetAsLastSibling();
            HighlightConnectedEdges(nv.device, true);
            ShowTooltip(nv);
        }

        private void OnNodeHoverExit(NodeView nv)
        {
            if (nv == null || nv.nodeImage == null) return;
            if (nv.hoverRoutine != null) StopCoroutine(nv.hoverRoutine);
            nv.hoverRoutine = StartCoroutine(ScaleTo(nv.nodeImage.rectTransform, 1.0f, 0.10f));
            HighlightConnectedEdges(nv.device, false);
            HideTooltip();
        }

        private IEnumerator ScaleTo(RectTransform rt, float target, float duration)
        {
            if (rt == null) yield break;
            Vector3 start = rt.localScale;
            Vector3 end   = new Vector3(target, target, 1f);
            float t = 0f;
            while (t < duration)
            {
                if (rt == null) yield break;
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                rt.localScale = Vector3.Lerp(start, end, u);
                yield return null;
            }
            if (rt != null) rt.localScale = end;
        }

        private void HighlightConnectedEdges(NetworkDevice dev, bool on)
        {
            if (dev == null) return;
            Color accent = new Color(0.45f, 0.90f, 1f, 0.95f);
            foreach (var ev in edges)
            {
                if (ev == null || ev.img == null) continue;
                bool connected = (ev.a == dev || ev.b == dev);
                if (!connected) continue;
                ev.highlighted = on;
                ev.img.color = on ? accent : ev.baseColor;
                if (on) ev.rt.SetAsLastSibling();
            }
        }

        // ─── Вспомогательные ─────────────────────────────────────────────

        private static Vector2 WorldToMap(Vector3 worldPos, Vector2 mapSize)
        {
            float pad = EdgePad;

            float nx = Mathf.InverseLerp(WorldXMin, WorldXMax, worldPos.x);
            float nz = Mathf.InverseLerp(WorldZMin, WorldZMax, worldPos.z);

            float x = pad + nx * (mapSize.x - pad * 2f);
            float y = pad + nz * (mapSize.y - pad * 2f);

            return new Vector2(x, y);
        }

        private static float GetNodeSize(NetworkDeviceType t)
        {
            // Увеличенные размеры для удобства восприятия (но клик всё равно
            // через HitAreaSize=36 — большие зоны для попадания).
            return t switch
            {
                NetworkDeviceType.CoreRouter         => 26f,
                NetworkDeviceType.DistributionSwitch => 24f,
                NetworkDeviceType.Firewall           => 24f,
                NetworkDeviceType.LoadBalancer       => 22f,
                NetworkDeviceType.Server             => 20f,
                NetworkDeviceType.AccessSwitch       => 20f,
                NetworkDeviceType.AccessPoint        => 18f,
                _                                    => 22f
            };
        }

        private static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;

            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float r  = s * 0.5f - 1f;
            float r2 = r * r;
            Color[] px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - s * 0.5f + 0.5f;
                    float dy = y - s * 0.5f + 0.5f;
                    float d2 = dx * dx + dy * dy;
                    // мягкий край (антиалиасинг)
                    float a = Mathf.Clamp01(1f - (Mathf.Sqrt(d2) - (r - 1.2f)) / 1.2f);
                    px[y * s + x] = new Color(1f, 1f, 1f, d2 <= r2 ? a : 0f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            _circleSprite.name = "MiniMapCircle";
            return _circleSprite;
        }

        private void OnNodeClicked(NetworkDevice device)
        {
            if (device == null) return;

            // Базовое: оригинальный event
            NetworkDevice.TriggerClick(device);

            // Доп. поведение: фокус 3D-камеры + показ информации в дашборде.
            // Делаем через reflection, чтобы не зависеть от наличия типов
            // во время компиляции.
            TryFocusCamera(device);
            TryShowInDashboard(device);
        }

        private static void TryFocusCamera(NetworkDevice device)
        {
            try
            {
                var t = System.Type.GetType("TelecomDigitalTwin.UI.CameraFocusManager")
                     ?? System.Type.GetType("CameraFocusManager");
                if (t == null) return;
                var instProp = t.GetProperty("Instance",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                object inst = instProp != null ? instProp.GetValue(null) : null;
                if (inst == null) return;
                var m = t.GetMethod("FocusOn", new[] { typeof(Vector3) })
                     ?? t.GetMethod("FocusOn", new[] { typeof(Transform) });
                if (m == null) return;
                if (m.GetParameters()[0].ParameterType == typeof(Vector3))
                    m.Invoke(inst, new object[] { device.transform.position });
                else
                    m.Invoke(inst, new object[] { device.transform });
            }
            catch { /* безопасно: фича опциональна */ }
        }

        private static void TryShowInDashboard(NetworkDevice device)
        {
            try
            {
                var t = System.Type.GetType("TelecomDigitalTwin.UI.TelecomDashboard")
                     ?? System.Type.GetType("TelecomDashboard");
                if (t == null) return;
                var instProp = t.GetProperty("Instance",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                object inst = instProp != null ? instProp.GetValue(null) : null;
                if (inst == null) return;
                var m = t.GetMethod("ShowDeviceInfo", new[] { typeof(NetworkDevice) });
                if (m == null) return;
                m.Invoke(inst, new object[] { device });
            }
            catch { /* безопасно: фича опциональна */ }
        }
    }
}
