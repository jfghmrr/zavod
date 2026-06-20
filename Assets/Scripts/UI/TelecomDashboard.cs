using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using System.Collections;
using System.Collections.Generic;
using TelecomDigitalTwin.Devices;
using TelecomDigitalTwin;

namespace TelecomDigitalTwin.UI
{
    /// <summary>
    /// Главная панель мониторинга телекоммуникационной инфраструктуры.
    /// Компактный layout: один левый sidebar + плавающая панель DeviceInfo,
    /// тонкий header сверху и тонкий лог событий снизу. Центр чистый под 3D.
    /// </summary>
    public class TelecomDashboard : MonoBehaviour
    {
        public static TelecomDashboard Instance { get; private set; }

        // ── Палитра ────────────────────────────────────────────────────────
        private static readonly Color BgDeep      = new Color(0.025f, 0.050f, 0.100f, 1f);     // #06101A (header bottom)
        private static readonly Color BgHeaderTop = new Color(0.118f, 0.196f, 0.306f, 1f);     // #1F324E (header top)
        private static readonly Color BgCard      = new Color(0.063f, 0.102f, 0.173f, 0.97f);  // #101A2C
        private static readonly Color BgHeader    = new Color(0.094f, 0.149f, 0.235f, 1f);     // #182634
        private static readonly Color BgTrack     = new Color(0.090f, 0.133f, 0.196f, 1f);     // #172232 — bar track
        private static readonly Color AccentCyan  = new Color(0.247f, 0.722f, 1f, 1f);         // #3FB8FF
        private static readonly Color AccentSoft  = new Color(0.247f, 0.722f, 1f, 0.30f);
        private static readonly Color AccentStrong= new Color(0.247f, 0.722f, 1f, 0.70f);
        private static readonly Color SuccessCol  = new Color(0.247f, 0.820f, 0.482f, 1f);     // #3FD17B
        private static readonly Color WarnCol     = new Color(0.941f, 0.627f, 0.251f, 1f);     // #F0A040
        private static readonly Color CritCol     = new Color(0.949f, 0.314f, 0.314f, 1f);     // #F25050
        private static readonly Color InfoCol     = new Color(0.482f, 0.847f, 1f, 1f);         // #7BD8FF
        private static readonly Color TextMain    = new Color(0.910f, 0.941f, 0.973f, 1f);     // #E8F0F8
        private static readonly Color TextDim     = new Color(0.596f, 0.659f, 0.737f, 1f);     // #98A8BC
        private static readonly Color TextMuted   = new Color(0.353f, 0.420f, 0.502f, 1f);     // #5A6B80
        private static readonly Color BtnNormal   = new Color(0.118f, 0.184f, 0.275f, 1f);
        private static readonly Color BtnHover    = new Color(0.180f, 0.286f, 0.420f, 1f);
        private static readonly Color BtnPress    = new Color(0.247f, 0.451f, 0.671f, 1f);

        // ── Размеры (reference 2560×1440, QHD) ─────────────────────────────
        private const float HeaderH      = 56f;
        private const float SidebarW     = 440f;       // ширина левого sidebar (Status + Scenarios)
        private const float ControlsW    = 300f;       // уже — компактная плашка управления
        private const float DevPanelW    = 380f;       // ширина floating DeviceInfo
        private const float DevPanelH    = 480f;       // высота floating DeviceInfo (компактнее, без пустот)
        private const float EventLogW    = 820f;       // ширина журнала событий (bottom-right)
        private const float EventLogH    = 360f;       // высота журнала событий
        private const float Pad          = 14f;
        private const float Gap          = 12f;
        private const float SectionHeaderH = 44f;

        // ── Высоты секций левого sidebar ───────────────────────────────────
        // Гарантированно помещаются на reference 1440 с двойными зазорами:
        // HeaderH(56) + Gap(12) + Status(440) + Gap(12) + Scenarios(420) + Gap*2(24)
        // + Controls(160) + Gap(12) = 1136 (OK, остаётся 304px свободно).
        private const float SecStatusH    = 440f;   // место для 100% + бары + footline
        private const float SecScenarioH  = 520f;   // увеличено: 7+ сценариев в ScrollRect + status(22) + header(44) + pad
        private const float SecControlsH  = 160f;   // 4 строки хинта × ~18 + header(44) + pad(28)
        private const float MiniMapW      = 560f;  // мини-карта вынесена в top-right (увеличена для world-mirror layout)
        private const float MiniMapH      = 460f;

        // ── Ссылки ─────────────────────────────────────────────────────────
        private Text networkStatusText;
        private Text eventLogText;
        private Text deviceInfoText;
        private Text titleText;
        private Text scenarioStatusText;
        private Text headerClockText;
        private Text logCountersText;

        private RectTransform _deviceInfoRect;
        private CanvasGroup   _deviceInfoCg;
        private bool          _devicePanelVisible = false;
        private Coroutine     _devicePanelCoroutine;

        private NetworkTopologyMiniMap _miniMap;
        private MetricsHistoryChart    _metricsChart;
        private ScrollRect _logScrollRect;

        private NetworkDevice selectedDevice;
        private readonly Queue<string> eventLines = new Queue<string>();
        private const int MaxEventLines = 25;

        // Счётчики типов событий для журнала
        private int _critCount = 0;
        private int _warnCount = 0;
        private int _infoCount = 0;

        private float updateInterval = 1f;
        private float nextUpdate = 0f;
        private string _lastClockStr = "";

        // Sprite-cache
        private static Sprite _circleSprite;
        private static Sprite _gradientSprite;
        private static Sprite _whitePixelSprite;

        // Refs к динамическим элементам Network Status (для перерисовки без RichText hack)
        private Text  _nsHealthValue;     // огромная цифра «100»
        private Image _nsHealthDotImg;    // pulse dot рядом с цифрой
        private Image _nsHealthBar;       // толстый прогресс-бар устойчивости
        private Text  _nsTotalValue;      // «27»
        private Text  _nsBreakdown;       // «● 27 норма • 0 warn • 0 crit»
        private Image _nsBwBar;           // bar канала
        private Text  _nsBwValue;
        private Image _nsCpuBar;          // bar CPU
        private Text  _nsCpuValue;
        private Text  _nsFootline;        // темп / потери

        // ──────────────────────────────────────────────
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            EnsureSubscriptions();
            StartCoroutine(InitUpdate());
        }

        // Подписка с защитой от двойной — вызывается из Start и из Update (safety net)
        private bool _subscribedToClicks = false;
        private bool _subscribedToAlerts = false;
        private void EnsureSubscriptions()
        {
            if (!_subscribedToClicks)
            {
                NetworkDevice.OnAnyDeviceClicked -= OnDeviceClicked;  // на всякий случай
                NetworkDevice.OnAnyDeviceClicked += OnDeviceClicked;
                _subscribedToClicks = true;
            }
            if (!_subscribedToAlerts && TelecomAlertSystem.Instance != null)
            {
                TelecomAlertSystem.Instance.OnAlertAdded -= OnAlertAdded;
                TelecomAlertSystem.Instance.OnAlertAdded += OnAlertAdded;
                _subscribedToAlerts = true;
            }
        }

        private IEnumerator InitUpdate()
        {
            float deadline = Time.time + 3f;
            while (Time.time < deadline)
            {
                yield return null;
                TryUpdateAll();
            }
        }

        void OnDestroy()
        {
            NetworkDevice.OnAnyDeviceClicked -= OnDeviceClicked;
            if (TelecomAlertSystem.Instance != null)
                TelecomAlertSystem.Instance.OnAlertAdded -= OnAlertAdded;
        }

        void Update()
        {
            // Safety net: если AlertSystem появился после Start (race condition при перезапуске),
            // подпишемся сейчас. Также если UI потерян (eventLogText == null) — пересоберём.
            if (!_subscribedToAlerts && TelecomAlertSystem.Instance != null)
                EnsureSubscriptions();

            if (eventLogText == null && Time.time > 1f)
            {
                // UI не построен / потерян → пересобираем с нуля
                _subscribedToClicks = false;
                _subscribedToAlerts = false;
                var canvas = FindAnyObjectByType<Canvas>();
                if (canvas != null) Destroy(canvas.gameObject);
                var es = FindAnyObjectByType<EventSystem>();
                if (es != null) Destroy(es.gameObject);
                BuildUI();
                EnsureSubscriptions();
                return;
            }

            if (Time.time >= nextUpdate)
            {
                TryUpdateAll();
                nextUpdate = Time.time + updateInterval;
            }
            // Обновляем часы header'а с шагом 1 секунда
            if (headerClockText != null)
            {
                string s = System.DateTime.Now.ToString("HH:mm:ss");
                if (s != _lastClockStr)
                {
                    _lastClockStr = s;
                    headerClockText.text = s;
                }
            }
        }

        private void TryUpdateAll()
        {
            try { UpdateAll(); }
            catch (System.Exception e)
            {
                Debug.LogError($"[TelecomDashboard] Ошибка обновления: {e.Message}\n{e.StackTrace}");
            }
        }

        private void UpdateAll()
        {
            UpdateNetworkStatus();
            if (selectedDevice != null)
            {
                UpdateDeviceInfo(selectedDevice);
                _metricsChart?.AddSample(selectedDevice.cpuLoad, selectedDevice.bandwidthUtilization);
            }
        }

        // ──────────────────────────────────────────────
        // PUBLIC API
        // ──────────────────────────────────────────────
        public void ShowDeviceInfo(NetworkDevice device)
        {
            selectedDevice = device;
            UpdateDeviceInfo(device);
            if (!_devicePanelVisible) SlideDevicePanel(true);
            if (_metricsChart != null) _metricsChart.gameObject.SetActive(true);
            CameraFocusManager.Instance?.FocusOn(device.transform.position);
        }

        public void SetScenarioStatus(string status)
        {
            if (scenarioStatusText != null) scenarioStatusText.text = status;
        }

        // ── Summary card refs ──────────────────────────────────────────────
        private RectTransform _summaryRect;
        private CanvasGroup   _summaryCg;
        private Text          _summaryTitle;
        private Text          _summaryBody;
        private Coroutine     _summaryCoroutine;
        private Coroutine     _summaryAutoCloseCoroutine;
        private const float   SummaryW = 760f;
        private const float   SummaryH = 500f;
        private const float   SummaryAutoHideSec = 15f;

        /// <summary>
        /// Показывает большую модалку-карточку «СВОДКА СЦЕНАРИЯ» по центру экрана
        /// с заголовком, описанием и кнопкой [×]. Авто-закрытие через 15 секунд.
        /// Поддерживает richtext в title и body.
        /// </summary>
        public void ShowScenarioSummary(string title, string description)
        {
            if (_summaryRect == null) BuildScenarioSummaryCard();
            if (_summaryRect == null) return;

            if (_summaryTitle != null) _summaryTitle.text = "<color=#3FD17B>✓</color>  " + title;
            if (_summaryBody  != null) _summaryBody.text  = description;

            if (_summaryCoroutine != null) StopCoroutine(_summaryCoroutine);
            if (_summaryAutoCloseCoroutine != null) StopCoroutine(_summaryAutoCloseCoroutine);

            _summaryCoroutine = StartCoroutine(AnimateSummary(true));
            _summaryAutoCloseCoroutine = StartCoroutine(SummaryAutoClose(SummaryAutoHideSec));
        }

        public void HideScenarioSummary()
        {
            if (_summaryRect == null) return;
            if (_summaryAutoCloseCoroutine != null) { StopCoroutine(_summaryAutoCloseCoroutine); _summaryAutoCloseCoroutine = null; }
            if (_summaryCoroutine != null) StopCoroutine(_summaryCoroutine);
            _summaryCoroutine = StartCoroutine(AnimateSummary(false));
        }

        private IEnumerator SummaryAutoClose(float delaySec)
        {
            yield return new WaitForSecondsRealtime(delaySec);
            HideScenarioSummary();
        }

        private void BuildScenarioSummaryCard()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            // Центрированная карточка SummaryW × SummaryH (anchor center)
            var rt = MakeRect(canvas.transform, "ScenarioSummary",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-SummaryW * 0.5f, -SummaryH * 0.5f),
                new Vector2( SummaryW * 0.5f,  SummaryH * 0.5f),
                new Vector2(0.5f, 0.5f));
            var card = rt.gameObject;
            DecorateCard(card);
            AddSectionHeader(card, "СВОДКА СЦЕНАРИЯ");

            // [×] кнопка закрытия — красная круглая в правом верхнем углу header
            var closeRect = MakeRect(card.transform, "Close",
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-34, -34), new Vector2(-8, -6),
                new Vector2(1, 1));
            var closeImg = closeRect.gameObject.AddComponent<Image>();
            closeImg.color = new Color(0.85f, 0.32f, 0.30f, 1f);
            closeImg.sprite = MakeCircleSprite();
            closeImg.type = Image.Type.Simple;
            closeImg.raycastTarget = true;
            var closeBtn = closeRect.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            var cc = closeBtn.colors;
            cc.normalColor      = new Color(0.85f, 0.32f, 0.30f, 1f);
            cc.highlightedColor = new Color(0.96f, 0.42f, 0.40f, 1f);
            cc.pressedColor     = new Color(0.65f, 0.20f, 0.20f, 1f);
            cc.fadeDuration     = 0.08f;
            closeBtn.colors = cc;
            closeBtn.onClick.AddListener(HideScenarioSummary);
            AddText(closeRect.gameObject, "X", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                "×", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // Заголовок (жирный, крупный) — под header'ом
            _summaryTitle = AddText(card, "SumTitle",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(Pad + 4, -SectionHeaderH - 64), new Vector2(-Pad - 40, -SectionHeaderH - 8),
                "<color=#3FD17B>✓</color>  Сценарий завершён",
                26, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
            _summaryTitle.supportRichText = true;

            // Тонкая разделительная полоса под заголовком
            var sepRect = MakeRect(card.transform, "SumSep",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(Pad, -SectionHeaderH - 72), new Vector2(-Pad, -SectionHeaderH - 71),
                new Vector2(0.5f, 1));
            sepRect.gameObject.AddComponent<Image>().color = AccentSoft;

            // Body — описание крупным читабельным шрифтом
            _summaryBody = AddText(card, "SumBody",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(Pad + 4, Pad + 28), new Vector2(-Pad - 4, -SectionHeaderH - 80),
                "",
                17, FontStyle.Normal, TextMain, TextAnchor.UpperLeft);
            _summaryBody.supportRichText = true;
            _summaryBody.lineSpacing = 1.35f;
            _summaryBody.verticalOverflow = VerticalWrapMode.Overflow;
            _summaryBody.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Подсказка про авто-закрытие — внизу карточки
            AddText(card, "SumHint",
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(Pad, 6), new Vector2(-Pad, 24),
                "<i><color=#5A6B80>Авто-закрытие через 15 с  •  или нажмите ×</color></i>",
                12, FontStyle.Italic, TextMuted, TextAnchor.MiddleCenter).supportRichText = true;

            _summaryRect = rt;
            _summaryCg   = card.AddComponent<CanvasGroup>();
            _summaryCg.alpha = 0f;
            _summaryCg.interactable   = false;
            _summaryCg.blocksRaycasts = false;
            // Стартуем со scale 0.9 чтобы анимация не была пустой при первом показе
            rt.localScale = new Vector3(0.9f, 0.9f, 1f);
        }

        private IEnumerator AnimateSummary(bool show)
        {
            if (_summaryRect == null || _summaryCg == null) yield break;

            _summaryCg.interactable   = show;
            _summaryCg.blocksRaycasts = show;

            const float duration = 0.30f;
            float elapsed = 0f;
            float fromA = _summaryCg.alpha;
            float toA   = show ? 1f : 0f;
            float fromS = _summaryRect.localScale.x;
            float toS   = show ? 1f : 0.9f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                _summaryCg.alpha = Mathf.Lerp(fromA, toA, t);
                float s = Mathf.Lerp(fromS, toS, t);
                _summaryRect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            _summaryCg.alpha = toA;
            _summaryRect.localScale = new Vector3(toS, toS, 1f);
            _summaryCoroutine = null;
        }

        // ──────────────────────────────────────────────
        // BUILD UI
        // ──────────────────────────────────────────────
        public void BuildUI()
        {
            EnsureEventSystem();
            var canvas = EnsureCanvas();

            BuildHeader(canvas.transform);
            BuildLeftSidebar(canvas.transform);
            BuildTopRightMiniMap(canvas.transform);   // <-- НОВОЕ
            BuildBottomLog(canvas.transform);
            BuildDeviceInfoFloating(canvas.transform);

            // Mini-map: forced layout
            if (_miniMap != null && _miniMap.transform.parent != null)
            {
                Canvas.ForceUpdateCanvases();
                var hostRt = _miniMap.transform.parent as RectTransform;
                if (hostRt != null) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(hostRt);
                _miniMap.Build(_miniMap.transform.parent);
            }
            StartCoroutine(RebuildMiniMapNextFrame());
        }

        private void EnsureEventSystem()
        {
            var eventSystem = FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var esObj = new GameObject("EventSystem");
                eventSystem = esObj.AddComponent<EventSystem>();
                var uiModule = esObj.AddComponent<InputSystemUIInputModule>();
                uiModule.AssignDefaultActions();
            }
            else
            {
                if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                {
                    var standalone = eventSystem.GetComponent<StandaloneInputModule>();
                    if (standalone != null) Destroy(standalone);
                    eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                }
                var activeModule = eventSystem.GetComponent<InputSystemUIInputModule>();
                activeModule?.AssignDefaultActions();
            }

            if (eventSystem != null)
                eventSystem.sendNavigationEvents = false;  // отключаем WASD/стрелки в UI, чтобы не конфликтовать с камерой
        }

        private Canvas EnsureCanvas()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                var canvasObj = new GameObject("MainCanvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                var scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(2560, 1440);
                scaler.matchWidthOrHeight = 0.5f;
                canvasObj.AddComponent<GraphicRaycaster>();
            }
            else
            {
                canvas.sortingOrder = Mathf.Max(canvas.sortingOrder, 100);
                if (canvas.GetComponent<GraphicRaycaster>() == null)
                    canvas.gameObject.AddComponent<GraphicRaycaster>();
            }
            return canvas;
        }

        // ── HEADER ─────────────────────────────────────────────────────────
        private void BuildHeader(Transform canvas)
        {
            // Основной бэкграунд header — вертикальный градиент (top → bottom)
            var bar = MakeRect(canvas, "Header", new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -HeaderH), Vector2.zero, Vector2.up);
            var bgImg = bar.gameObject.AddComponent<Image>();
            bgImg.sprite = MakeGradientSprite(BgHeaderTop, BgDeep);
            bgImg.type = Image.Type.Simple;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;

            // Нижняя акцентная полоса (3px cyan)
            var strip = MakeRect(bar, "Strip",
                new Vector2(0, 0), new Vector2(1, 0),
                Vector2.zero, new Vector2(0, 3),
                new Vector2(0.5f, 0));
            AddBg(strip.gameObject, AccentCyan, blockRaycast: false);

            // ── Left: pulsing dot + ZAVOD logo ───────────────────────────
            AddPulsingDot(bar.gameObject,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(20, -7), new Vector2(34, 7),
                InfoCol, 1.4f);

            titleText = AddText(bar.gameObject, "Title",
                new Vector2(0, 0), new Vector2(0.45f, 1),
                new Vector2(44, 0), new Vector2(0, 0),
                "<b><color=#3FB8FF>ZAVOD</color></b>   <size=13><color=#98A8BC>Цифровой двойник • Телекоммуникационная инфраструктура</color></size>",
                22, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
            titleText.supportRichText = true;

            // ── Right: live clock + LIVE indicator ───────────────────────
            // LIVE индикатор: точка-пульс + label
            AddPulsingDot(bar.gameObject,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-90, -6), new Vector2(-78, 6),
                SuccessCol, 1.1f);

            var liveTxt = AddText(bar.gameObject, "Live",
                new Vector2(1, 0), new Vector2(1, 1),
                new Vector2(-76, 0), new Vector2(-20, 0),
                "<b><color=#3FD17B>LIVE</color></b>",
                13, FontStyle.Bold, SuccessCol, TextAnchor.MiddleLeft);
            liveTxt.supportRichText = true;

            // Часы — рядом, слева от LIVE
            headerClockText = AddText(bar.gameObject, "Clock",
                new Vector2(1, 0), new Vector2(1, 1),
                new Vector2(-220, 0), new Vector2(-100, 0),
                System.DateTime.Now.ToString("HH:mm:ss"),
                18, FontStyle.Bold, TextMain, TextAnchor.MiddleRight);
            headerClockText.supportRichText = false;
        }

        // ── LEFT SIDEBAR (одна колонка с секциями) ─────────────────────────
        private void BuildLeftSidebar(Transform canvas)
        {
            // ── 1. Network Status (top-left, фиксировано сверху) ──
            var status = MakeCard(canvas, "NetworkStatus", topAnchorY: HeaderH + Gap, height: SecStatusH);
            AddSectionHeader(status, "СОСТОЯНИЕ СЕТИ");
            BuildNetworkStatusBody(status);

            // ── 2. Controls (низ-слева, компактная узкая плашка) ──
            // Журнал теперь в правом нижнем углу, поэтому слева снизу свободно.
            float ctrlBottomY = Gap;
            var ctrl = MakeCardBottomAnchored(canvas, "Controls", bottomAnchorY: ctrlBottomY,
                height: SecControlsH, widthOverride: ControlsW);
            AddSectionHeader(ctrl, "УПРАВЛЕНИЕ");
            AddText(ctrl, "Hint",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(Pad, Pad - 2), new Vector2(-Pad, -SectionHeaderH - 2),
                "<color=#3FB8FF>[W A S D]</color> <color=#98A8BC>движение</color>   <color=#3FB8FF>[Q E]</color> <color=#98A8BC>ниже / выше</color>\n" +
                "<color=#3FB8FF>[ПКМ]</color> <color=#98A8BC>обзор</color>   <color=#3FB8FF>[Колесо]</color> <color=#98A8BC>зум</color>   <color=#3FB8FF>[Shift]</color> <color=#98A8BC>быстро</color>\n" +
                "<color=#3FB8FF>[H]</color> <color=#98A8BC>домой</color>   <color=#3FB8FF>[Esc]</color> <color=#98A8BC>общий вид</color>",
                12, FontStyle.Normal, TextDim, TextAnchor.UpperLeft).supportRichText = true;

            // ── 3. Scenarios (над Controls) ──
            // Двойной зазор между Scenarios и Controls — страховка от визуальных наездов
            float scenBottomY = ctrlBottomY + SecControlsH + Gap * 2;
            var scen = MakeCardBottomAnchored(canvas, "ScenarioPanel", bottomAnchorY: scenBottomY, height: SecScenarioH);
            // Mask чтобы любые случайные дочерние выползания клиппились в границах карточки
            var scenImg = scen.GetComponent<Image>();
            if (scenImg != null) { var msk = scen.AddComponent<Mask>(); msk.showMaskGraphic = true; }
            AddSectionHeader(scen, "ДЕМО-СЦЕНАРИИ");

            scenarioStatusText = AddText(scen, "ScenarioStatus",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(Pad, -SectionHeaderH - 24), new Vector2(-Pad, -SectionHeaderH - 4),
                "<i>Выберите сценарий ниже</i>", 12, FontStyle.Italic, TextDim, TextAnchor.MiddleLeft);
            scenarioStatusText.supportRichText = true;

            // ScrollRect-обёртка: позволяет добавлять много сценариев — пользователь скроллит
            var scrollGo = new GameObject("ScenarioScroll", typeof(RectTransform));
            scrollGo.transform.SetParent(scen.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0, 0);
            scrollRt.anchorMax = new Vector2(1, 1);
            scrollRt.offsetMin = new Vector2(Pad, Pad);
            scrollRt.offsetMax = new Vector2(-Pad, -SectionHeaderH - 30);
            var scenScroll = scrollGo.AddComponent<ScrollRect>();
            scenScroll.horizontal = false;
            scenScroll.vertical = true;
            scenScroll.movementType = ScrollRect.MovementType.Clamped;
            scenScroll.scrollSensitivity = 24f;

            // Viewport с маской — без неё дети будут торчать за пределы карточки
            var vpGo = new GameObject("Viewport", typeof(RectTransform));
            vpGo.transform.SetParent(scrollGo.transform, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero; vpRt.offsetMax = Vector2.zero;
            var vpImg = vpGo.AddComponent<Image>();
            vpImg.sprite = MakeWhitePixelSprite();
            vpImg.color = new Color(0f, 0f, 0f, 0.01f);
            vpImg.raycastTarget = true;
            var vpMask = vpGo.AddComponent<Mask>();
            vpMask.showMaskGraphic = false;

            // Content + VerticalLayoutGroup + ContentSizeFitter
            var btnHostGo = new GameObject("Buttons", typeof(RectTransform));
            btnHostGo.transform.SetParent(vpGo.transform, false);
            var btnHostRt = btnHostGo.GetComponent<RectTransform>();
            btnHostRt.anchorMin = new Vector2(0, 1);
            btnHostRt.anchorMax = new Vector2(1, 1);
            btnHostRt.pivot = new Vector2(0.5f, 1);
            btnHostRt.anchoredPosition = Vector2.zero;
            btnHostRt.sizeDelta = new Vector2(0f, 100f);
            var vlg = btnHostGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            var fit = btnHostGo.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            scenScroll.viewport = vpRt;
            scenScroll.content = btnHostRt;

            // Сценарии: индекс в PlayScenario / название / иконка / цвет акцента
            // «Обзор территории» (index 0) скрыт — мало полезный, занимает место.
            string[] names = {
                "Экскурсия по серверной",
                "Перегрузка узла",
                "Авария канала",
                "Восстановление",
                "Нагрузка за сутки",
                "DDoS-атака",
                "Сбой канала + failover",
                "Плановое обслуживание",
                "Пиковая нагрузка"
            };
            string[] icons = { "▣", "▲", "✖", "✓", "⏱", "⚡", "↻", "⚙", "▰" };
            Color colWarn = new Color(0.96f, 0.66f, 0.20f);
            Color colCrit = new Color(0.95f, 0.30f, 0.30f);
            Color colOk   = new Color(0.32f, 0.85f, 0.55f);
            Color colInfo = new Color(0.30f, 0.72f, 1.00f);
            Color[] iconCol = {
                colInfo,                  // серверная
                colWarn,                  // перегрузка
                colCrit,                  // авария
                colOk,                    // восстановление
                colInfo,                  // нагрузка за сутки
                colCrit,                  // DDoS
                colWarn,                  // failover
                new Color(0.55f,0.75f,0.95f), // обслуживание
                colWarn                   // пик
            };
            int[] idx = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            for (int i = 0; i < names.Length; i++)
                CreateScenarioButton(btnHostGo.transform, names[i], icons[i], iconCol[i], idx[i]);

            CreateStopButton(btnHostGo.transform);
        }

        // ── TOP-RIGHT MINI-MAP ─────────────────────────────────────────────
        private void BuildTopRightMiniMap(Transform canvas)
        {
            var rt = MakeRect(canvas, "MiniMapCard",
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-(MiniMapW + Gap), -(HeaderH + Gap + MiniMapH)),
                new Vector2(-Gap, -(HeaderH + Gap)),
                new Vector2(1, 1));
            DecorateCard(rt.gameObject);
            AddSectionHeader(rt.gameObject, "ТОПОЛОГИЯ СЕТИ");

            // Подзаголовок: 27 устройств / 3 здания
            AddText(rt.gameObject, "SubLabel",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(Pad, -SectionHeaderH - 18), new Vector2(-Pad, -SectionHeaderH - 2),
                "<color=#98A8BC>устройств: <b><color=#E8F0F8>27</color></b>   /   зданий: <b><color=#E8F0F8>3</color></b></color>",
                11, FontStyle.Normal, TextDim, TextAnchor.MiddleLeft).supportRichText = true;

            var mapHost = MakeRect(rt, "MapHost",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(Pad, Pad), new Vector2(-Pad, -SectionHeaderH - 22),
                Vector2.zero);

            var mmGo = new GameObject("TopologyMiniMap", typeof(RectTransform));
            mmGo.transform.SetParent(mapHost.transform, false);
            var mmRt = mmGo.GetComponent<RectTransform>();
            mmRt.anchorMin = Vector2.zero; mmRt.anchorMax = Vector2.one;
            mmRt.offsetMin = Vector2.zero; mmRt.offsetMax = Vector2.zero;
            _miniMap = mmGo.AddComponent<NetworkTopologyMiniMap>();
        }

        // ── BOTTOM-RIGHT EVENT LOG (горизонтальная карточка) ──────────────
        private void BuildBottomLog(Transform canvas)
        {
            // Якорим к правому нижнему углу канваса; нормальная карточка 820×360
            var cardRt = MakeRect(canvas, "EventLog",
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-(EventLogW + Gap), Gap),
                new Vector2(-Gap, EventLogH + Gap),
                new Vector2(1, 0));
            var card = cardRt.gameObject;
            DecorateCard(card);
            AddSectionHeader(card, "ЖУРНАЛ СОБЫТИЙ");

            // Счётчики по типам событий — справа в header'е, увеличенный шрифт
            logCountersText = AddText(card, "Counters",
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-380, -SectionHeaderH), new Vector2(-Pad, 0),
                BuildCountersString(),
                13, FontStyle.Bold, TextDim, TextAnchor.MiddleRight);
            logCountersText.supportRichText = true;

            // ScrollRect-родитель (только держит компонент ScrollRect).
            // Внутри будет отдельный Viewport (с Mask и Image) и Content.
            var scrollGo = new GameObject("LogScroll", typeof(RectTransform));
            scrollGo.transform.SetParent(card.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0, 0);
            scrollRt.anchorMax = new Vector2(1, 1);
            scrollRt.offsetMin = new Vector2(Pad, Pad);
            scrollRt.offsetMax = new Vector2(-Pad, -SectionHeaderH - 4);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            _logScrollRect = scroll;

            // Viewport — отдельный GO между ScrollRect и Content (так требует ScrollRect).
            // Image нужен как graphic для Mask; Mask клиппит overflow content.
            var viewportGo = new GameObject("Viewport", typeof(RectTransform));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewportGo.GetComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;
            viewportRt.pivot = new Vector2(0.5f, 0.5f);
            var maskImg = viewportGo.AddComponent<Image>();
            // ВАЖНО (две причины почему пустой Image не работает как Mask graphic):
            // 1) Image БЕЗ sprite не генерирует mesh → стенсил не пишется → children отрезаются.
            // 2) Шейдер UI/Default-Mask делает clip(col.a - 0.001). При color.a=0.001 пиксель
            //    отбрасывается → стенсил всё равно не пишется. Нужен реальный sprite + alpha>0.001.
            //    showMaskGraphic=false ниже всё равно скроет картинку от экрана.
            maskImg.sprite = MakeWhitePixelSprite();
            maskImg.type = Image.Type.Simple;
            maskImg.color = new Color(0f, 0f, 0f, 0.01f); // визуально невидимо, но stencil-cutoff проходит
            maskImg.raycastTarget = true;          // ловит wheel внутри лога
            var mask = viewportGo.AddComponent<Mask>();
            mask.showMaskGraphic = false;          // скрывает саму картинку, но stencil-маска работает

            // Content — растёт сверху вниз; ContentSizeFitter подгоняет под preferredHeight Text.
            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot     = new Vector2(0.5f, 1);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 100f); // стартовая высота; ContentSizeFitter перепишет
            var fit = contentGo.AddComponent<ContentSizeFitter>();
            fit.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            eventLogText = contentGo.AddComponent<Text>();
            eventLogText.text = "<color=#5A6B80><i>Ожидание событий...</i></color>";
            eventLogText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            eventLogText.fontSize = 13;
            eventLogText.color = TextMain;
            eventLogText.alignment = TextAnchor.UpperLeft;          // верх-лево, не LowerLeft
            eventLogText.horizontalOverflow = HorizontalWrapMode.Wrap;
            eventLogText.verticalOverflow = VerticalWrapMode.Overflow; // расти вниз без обрезки
            eventLogText.supportRichText = true;
            eventLogText.raycastTarget = false;
            eventLogText.lineSpacing = 1.15f;

            scroll.viewport = viewportRt;   // ВАЖНО: viewport должен быть Viewport, не сам ScrollRect-GO
            scroll.content  = contentRt;
        }

        private string BuildCountersString()
        {
            return $"<color=#F25050>●</color> <b>{_critCount}</b> CRIT   " +
                   $"<color=#F0A040>●</color> <b>{_warnCount}</b> WARN   " +
                   $"<color=#7BD8FF>●</color> <b>{_infoCount}</b> INFO";
        }

        // ── DEVICE INFO (floating overlay, slides from right) ──────────────
        private void BuildDeviceInfoFloating(Transform canvas)
        {
            // Пиним к ПРАВОМУ НИЖНЕМУ углу канваса (anchor (1,0)). Нижний край совпадает
            // с верхним краем EventLog'а + Gap, высота фиксирована — никакого пустого пространства.
            float bottomY = EventLogH + Gap * 2;
            var devCardRt = MakeRect(canvas, "DeviceInfo",
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-(DevPanelW + Gap), bottomY),
                new Vector2(-Gap, bottomY + DevPanelH),
                new Vector2(1, 0));
            var devCard = devCardRt.gameObject;
            DecorateCard(devCard);
            AddSectionHeader(devCard, "ИНФОРМАЦИЯ ОБ УСТРОЙСТВЕ");

            // [×] кнопка закрытия — круглая, в правом верхнем углу секции header
            var closeRect = MakeRect(devCard.transform, "Close",
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-34, -34), new Vector2(-8, -6),
                new Vector2(1, 1));
            var closeImg = closeRect.gameObject.AddComponent<Image>();
            closeImg.color = new Color(0.85f, 0.32f, 0.30f, 1f);
            closeImg.sprite = MakeCircleSprite();
            closeImg.type = Image.Type.Simple;
            closeImg.raycastTarget = true;
            var closeBtn = closeRect.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            var cc = closeBtn.colors;
            cc.normalColor      = new Color(0.85f, 0.32f, 0.30f, 1f);
            cc.highlightedColor = new Color(0.96f, 0.42f, 0.40f, 1f);
            cc.pressedColor     = new Color(0.65f, 0.20f, 0.20f, 1f);
            cc.fadeDuration     = 0.08f;
            closeBtn.colors = cc;
            closeBtn.onClick.AddListener(() => SlideDevicePanel(false));
            AddText(closeRect.gameObject, "X", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                "×", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            // Текст: 50% сверху
            deviceInfoText = AddText(devCard, "Body",
                new Vector2(0, 0.5f), new Vector2(1, 1),
                new Vector2(Pad, Pad), new Vector2(-Pad, -SectionHeaderH - 4),
                "<size=14><i><color=#98A8BC>Кликните по устройству на сцене или мини-карте</color></i></size>",
                13, FontStyle.Normal, TextMain, TextAnchor.UpperLeft);
            deviceInfoText.supportRichText = true;

            // Разделитель
            var sepRect = MakeRect(devCard.transform, "Sep",
                new Vector2(0, 0.5f), new Vector2(1, 0.5f),
                new Vector2(Pad, -1f), new Vector2(-Pad, 0f),
                new Vector2(0.5f, 0.5f));
            sepRect.gameObject.AddComponent<Image>().color = AccentSoft;

            // Подпись графика — крупнее
            AddText(devCard, "ChartLbl",
                new Vector2(0, 0.43f), new Vector2(1, 0.5f),
                new Vector2(Pad, 0), new Vector2(-Pad, 0),
                "<b>CPU</b> <color=#F0A040>━━</color>   <b>Канал</b> <color=#3FB8FF>━━</color>",
                12, FontStyle.Normal, TextDim, TextAnchor.MiddleLeft).supportRichText = true;

            // График
            var chartHost = MakeRect(devCard.transform, "Chart",
                new Vector2(0, 0), new Vector2(1, 0.43f),
                new Vector2(Pad, Pad), new Vector2(-Pad, -2),
                Vector2.zero);
            _metricsChart = chartHost.gameObject.AddComponent<MetricsHistoryChart>();

            _deviceInfoRect = devCardRt;
            _deviceInfoCg   = devCard.AddComponent<CanvasGroup>();
            HideDevicePanelImmediate();
        }

        private const float DeviceShowOffsetX = -Gap;
        private float DeviceHideOffsetX => DevPanelW + 32f;

        private void HideDevicePanelImmediate()
        {
            if (_deviceInfoRect == null || _deviceInfoCg == null) return;
            _deviceInfoRect.anchoredPosition = new Vector2(DeviceHideOffsetX, _deviceInfoRect.anchoredPosition.y);
            _deviceInfoCg.alpha = 0f;
            _deviceInfoCg.interactable = false;
            _deviceInfoCg.blocksRaycasts = false;
            _devicePanelVisible = false;
        }

        // ── SCENARIO BUTTON ────────────────────────────────────────────────
        private void CreateScenarioButton(Transform parent, string label, string icon, Color iconCol, int scenarioIndex)
        {
            var btnObj = new GameObject($"Btn_{scenarioIndex}", typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);

            var le = btnObj.AddComponent<LayoutElement>();
            le.preferredHeight = 52f;
            le.minHeight       = 52f;
            le.flexibleWidth   = 1f;
            le.flexibleHeight  = 0f;

            var img = btnObj.AddComponent<Image>();
            img.color = BtnNormal;
            img.raycastTarget = true;            // КРИТИЧНО: цель клика

            var btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor      = BtnNormal;
            colors.highlightedColor = BtnHover;
            colors.pressedColor     = BtnPress;
            colors.selectedColor    = BtnNormal;
            colors.disabledColor    = new Color(0.20f, 0.24f, 0.30f, 0.6f);
            colors.colorMultiplier  = 1f;
            colors.fadeDuration     = 0.12f;
            btn.colors = colors;
            btn.transition = Selectable.Transition.ColorTint;
            btn.interactable = true;

            int captured = scenarioIndex;
            string capturedLabel = label;
            btn.onClick.AddListener(() => {
                Debug.Log($"[Dashboard] Scenario click: {captured} — {capturedLabel}");
                var sm = DemoScenarioManager.Instance;
                if (sm != null) sm.PlayScenario(captured);
                if (scenarioStatusText != null)
                    scenarioStatusText.text = $"<color=#3FB8FF>► Запущен:</color> <b>{capturedLabel}</b>";
            });

            // Левая полоса акцента (становится ярче при hover через layer behind)
            var accent = MakeRect(btnObj.transform, "Acc",
                new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(0, 0), new Vector2(4, 0),
                new Vector2(0, 0.5f));
            var accImg = accent.gameObject.AddComponent<Image>();
            accImg.color = iconCol;
            accImg.raycastTarget = false;

            // Круглый бэйдж с иконкой
            var badge = MakeRect(btnObj.transform, "Badge",
                new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(12, -16), new Vector2(44, 16),
                new Vector2(0, 0.5f));
            var badgeImg = badge.gameObject.AddComponent<Image>();
            badgeImg.color = iconCol;
            badgeImg.sprite = MakeCircleSprite();
            badgeImg.type = Image.Type.Simple;
            badgeImg.raycastTarget = false;

            // Иконка внутри бэйджа — белая
            var icoText = AddText(badge.gameObject, "Ico",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                icon, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            icoText.raycastTarget = false;

            // Лейбл — крупнее, Bold
            var lblText = AddText(btnObj, "Lbl",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(56, 0), new Vector2(-12, 0),
                label, 14, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
            lblText.raycastTarget = false;
        }

        private void CreateStopButton(Transform parent)
        {
            var btnObj = new GameObject("Btn_Stop", typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            var le = btnObj.AddComponent<LayoutElement>();
            le.preferredHeight = 42f;
            le.minHeight       = 42f;
            le.flexibleWidth   = 1f;
            le.flexibleHeight  = 0f;

            var img = btnObj.AddComponent<Image>();
            img.color = new Color(0.30f, 0.10f, 0.12f, 1f);
            img.raycastTarget = true;

            var btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            var c = btn.colors;
            c.normalColor      = new Color(0.30f, 0.10f, 0.12f, 1f);
            c.highlightedColor = new Color(0.55f, 0.18f, 0.20f, 1f);
            c.pressedColor     = new Color(0.75f, 0.24f, 0.26f, 1f);
            c.fadeDuration     = 0.10f;
            btn.colors = c;
            btn.onClick.AddListener(() => {
                Debug.Log("[Dashboard] Stop scenario clicked");
                var sm = DemoScenarioManager.Instance;
                if (sm != null) sm.StopCurrentScenario();
            });

            var lbl = AddText(btnObj, "Lbl",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                "■  СТОП  /  ОБЩИЙ ВИД  (Esc)", 13, FontStyle.Bold,
                new Color(1f, 0.85f, 0.85f), TextAnchor.MiddleCenter);
            lbl.raycastTarget = false;
        }

        // ──────────────────────────────────────────────
        // DATA UPDATES
        // ──────────────────────────────────────────────
        private void UpdateNetworkStatus()
        {
            // V2: пишем в дискретные виджеты, а не в один RichText
            if (_nsHealthValue == null) return;
            var devices = NetworkDevice.AllDevices;
            int total = devices.Count;
            int normal = 0, warning = 0, critical = 0, maintenance = 0;
            float totalBw = 0f, totalCpu = 0f, totalTemp = 0f, totalPacketLoss = 0f;

            foreach (var d in devices)
            {
                switch (d.state)
                {
                    case NetworkDeviceState.Normal: normal++; break;
                    case NetworkDeviceState.Warning: warning++; break;
                    case NetworkDeviceState.Critical: critical++; break;
                    case NetworkDeviceState.Maintenance: maintenance++; break;
                }
                totalBw += d.bandwidthUtilization;
                totalCpu += d.cpuLoad;
                totalTemp += d.temperature;
                totalPacketLoss += d.packetLossPercent;
            }

            float health = total > 0
                ? ((float)(normal * 100 + warning * 60 + maintenance * 40) / total)
                : 100f;
            Color healthCol = health > 75 ? SuccessCol : health > 50 ? WarnCol : CritCol;
            float avgBw  = total > 0 ? totalBw  / total : 0;
            float avgCpu = total > 0 ? totalCpu / total : 0;
            float avgTemp = total > 0 ? totalTemp / total : 0;
            float avgPL  = total > 0 ? totalPacketLoss / total : 0;

            // Огромная цифра «100» + знак «%»
            _nsHealthValue.text  = $"{health:F0}<size=32><color=#{ColorUtility.ToHtmlStringRGB(healthCol)}>%</color></size>";
            _nsHealthValue.color = healthCol;
            if (_nsHealthDotImg != null)
            {
                var c = _nsHealthDotImg.color;
                _nsHealthDotImg.color = new Color(healthCol.r, healthCol.g, healthCol.b, c.a);
            }
            // Прогресс-бар устойчивости
            if (_nsHealthBar != null)
            {
                _nsHealthBar.color = healthCol;
                _nsHealthBar.fillAmount = Mathf.Clamp01(health / 100f);
            }
            // Всего устройств
            _nsTotalValue.text = total.ToString();
            _nsBreakdown.text  =
                $"<color=#3FD17B>●</color> <b>{normal}</b> норма   " +
                $"<color=#F0A040>●</color> <b>{warning}</b> warn   " +
                $"<color=#F25050>●</color> <b>{critical}</b> crit";

            // Бары средней нагрузки
            UpdateLoadBar(_nsBwBar,  _nsBwValue,  avgBw);
            UpdateLoadBar(_nsCpuBar, _nsCpuValue, avgCpu);

            _nsFootline.text = $"<color=#5A6B80>темп. <b>{avgTemp:F1}°C</b>   •   потери <b>{avgPL:F2}%</b></color>";
        }

        private static void UpdateLoadBar(Image bar, Text valueLabel, float pct)
        {
            Color col = pct > 80 ? CritCol : pct > 60 ? WarnCol : SuccessCol;
            if (bar != null)
            {
                bar.color = col;
                bar.fillAmount = Mathf.Clamp01(pct / 100f);
            }
            if (valueLabel != null)
            {
                valueLabel.text  = $"{pct:F0}%";
                valueLabel.color = col;
            }
        }

        private void UpdateDeviceInfo(NetworkDevice device)
        {
            if (deviceInfoText == null || device == null) return;
            deviceInfoText.text = device.GetDetailedInfo();
        }

        private void OnAlertAdded(AlertEntry entry)
        {
            string color = entry.severity switch
            {
                NetworkDeviceState.Critical => "#F25050",
                NetworkDeviceState.Warning  => "#F0A040",
                NetworkDeviceState.Normal   => "#3FD17B",
                NetworkDeviceState.Maintenance => "#7BD8FF",
                _ => "#98A8BC"
            };

            // Инкремент счётчиков по типу
            switch (entry.severity)
            {
                case NetworkDeviceState.Critical: _critCount++; break;
                case NetworkDeviceState.Warning:  _warnCount++; break;
                default: _infoCount++; break;
            }
            if (logCountersText != null) logCountersText.text = BuildCountersString();

            // Timestamp + dot + текст
            string ts = System.DateTime.Now.ToString("HH:mm:ss");
            string line = $"<color=#5A6B80>{ts}</color>  <color={color}>●</color>  <color={color}>{entry.message}</color>";
            eventLines.Enqueue(line);
            while (eventLines.Count > MaxEventLines) eventLines.Dequeue();
            if (eventLogText != null)
            {
                eventLogText.text = string.Join("\n", eventLines);
                // Принудительно пересчитываем layout и крутим вниз, чтобы свежие
                // строки были видны (ContentSizeFitter может обновить высоту с задержкой).
                Canvas.ForceUpdateCanvases();
                var contentRt = eventLogText.rectTransform;
                if (contentRt != null)
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
                if (_logScrollRect != null)
                {
                    Canvas.ForceUpdateCanvases();
                    _logScrollRect.verticalNormalizedPosition = 0f; // 0 = bottom
                }
            }
        }

        private void OnDeviceClicked(NetworkDevice device) => ShowDeviceInfo(device);

        // ──────────────────────────────────────────────
        // HELPERS — visual bars
        // ──────────────────────────────────────────────
        private static string MakeBar(float pct, int len, bool good)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(pct / 100f * len), 0, len);
            string col;
            if (good) col = pct > 75 ? "#3FD17B" : pct > 50 ? "#F0A040" : "#F25050";
            else      col = pct > 80 ? "#F25050" : pct > 60 ? "#F0A040" : "#3FD17B";
            return $"<color={col}>[{new string('█', n)}<color=#2A3848>{new string('█', len - n)}</color>]</color>";
        }

        // ──────────────────────────────────────────────
        // HELPERS — UI factory
        // ──────────────────────────────────────────────
        private RectTransform MakeRect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        /// <summary>
        /// Карточка-секция левого sidebar: фиксированная позиция от верхнего-левого угла канваса.
        /// topAnchorY — расстояние от верха канваса (положительное число).
        /// </summary>
        private GameObject MakeCard(Transform parent, string name, float topAnchorY, float height)
        {
            var rt = MakeRect(parent, name,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(Gap, -(topAnchorY + height)),
                new Vector2(Gap + SidebarW, -topAnchorY),
                new Vector2(0, 1));
            DecorateCard(rt.gameObject);
            return rt.gameObject;
        }

        /// <summary>
        /// Карточка-секция, привязанная к нижнему-левому углу канваса.
        /// bottomAnchorY — расстояние от низа (положительное число).
        /// widthOverride — если > 0, переопределяет ширину (иначе SidebarW).
        /// </summary>
        private GameObject MakeCardBottomAnchored(Transform parent, string name, float bottomAnchorY, float height, float widthOverride = 0f)
        {
            float w = widthOverride > 0f ? widthOverride : SidebarW;
            var rt = MakeRect(parent, name,
                new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(Gap, bottomAnchorY),
                new Vector2(Gap + w, bottomAnchorY + height),
                new Vector2(0, 0));
            DecorateCard(rt.gameObject);
            return rt.gameObject;
        }

        /// <summary>Стандартное оформление карточки: bg, accent-strip слева, outline, shadow.</summary>
        private void DecorateCard(GameObject card)
        {
            AddBg(card, BgCard, blockRaycast: false);
            AddOutline(card, AccentStrong);
            var shadow = card.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(2f, -3f);

            // 4px вертикальная акцент-полоса слева
            var strip = MakeRect(card.transform, "AccentStrip",
                new Vector2(0, 0), new Vector2(0, 1),
                Vector2.zero, new Vector2(4, 0),
                new Vector2(0, 0.5f));
            var sImg = strip.gameObject.AddComponent<Image>();
            sImg.color = AccentStrong;
            sImg.raycastTarget = false;
        }

        private void AddBg(GameObject on, Color col, bool blockRaycast)
        {
            var img = on.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = blockRaycast;
        }

        private void AddOutline(GameObject on, Color col)
        {
            var ol = on.AddComponent<Outline>();
            ol.effectColor = col;
            ol.effectDistance = new Vector2(1f, -1f);
            ol.useGraphicAlpha = false;
        }

        private Text AddSectionHeader(GameObject card, string text)
        {
            var hdr = MakeRect(card.transform, "Header",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -SectionHeaderH), Vector2.zero,
                new Vector2(0.5f, 1));
            var img = hdr.gameObject.AddComponent<Image>();
            img.color = BgHeader;
            img.raycastTarget = false;

            // 4px вертикальная акцент-полоса слева (толще)
            var acc = MakeRect(hdr, "Acc",
                new Vector2(0, 0), new Vector2(0, 1),
                Vector2.zero, new Vector2(4, 0),
                new Vector2(0, 0.5f));
            var accImg = acc.gameObject.AddComponent<Image>();
            accImg.color = AccentCyan;
            accImg.raycastTarget = false;

            // 1px полупрозрачная линия снизу заголовка
            var sep = MakeRect(hdr, "Sep",
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(0.5f, 0));
            var sepImg = sep.gameObject.AddComponent<Image>();
            sepImg.color = AccentSoft;
            sepImg.raycastTarget = false;

            var t = AddText(hdr.gameObject, "Title",
                Vector2.zero, Vector2.one,
                new Vector2(16, 0), new Vector2(-12, 0),
                text, 15, FontStyle.Bold, AccentCyan, TextAnchor.MiddleLeft);
            t.raycastTarget = false;
            // letter-spacing efeito через richtext недоступен у Legacy Text — ограничимся size/Bold
            return t;
        }

        private Text AddText(GameObject parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            string content, int size, FontStyle style, Color color, TextAnchor anchor)
        {
            var rt = MakeRect(parent.transform, name, anchorMin, anchorMax, offsetMin, offsetMax, new Vector2(0.5f, 0.5f));
            var t = rt.gameObject.AddComponent<Text>();
            t.text = content;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.resizeTextForBestFit = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        // ──────────────────────────────────────────────
        // HELPERS — pulsing dot / circle sprite / pulse coroutine
        // ──────────────────────────────────────────────
        private Image AddPulsingDot(GameObject parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color col, float period = 1.4f)
        {
            var rt = MakeRect(parent.transform, "PulseDot",
                anchorMin, anchorMax, offsetMin, offsetMax, new Vector2(0.5f, 0.5f));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = col;
            img.sprite = MakeCircleSprite();
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            StartCoroutine(PulseAnimation(img, 0.35f, 1.0f, period));
            return img;
        }

        private static Sprite MakeCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float a = Mathf.Clamp01(r - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply(false, true);
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return _circleSprite;
        }

        /// <summary>1×1 белый Sprite. Нужен для Image-graphic на Viewport: без валидного спрайта UI Mask
        /// не пишет в стенсиль, и дети попадают под clip-out → ничего не рендерится.</summary>
        private static Sprite MakeWhitePixelSprite()
        {
            if (_whitePixelSprite != null) return _whitePixelSprite;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.SetPixel(0, 0, Color.white);
            tex.Apply(false, true);
            _whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return _whitePixelSprite;
        }

        /// <summary>Sprite вертикального градиента 1×64: top → bottom. Bilinear filter создаёт плавный переход.</summary>
        private static Sprite MakeGradientSprite(Color top, Color bottom)
        {
            if (_gradientSprite != null) return _gradientSprite;
            const int h = 64;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                // y=0 — низ (bottom), y=h-1 — верх (top)
                tex.SetPixel(0, y, Color.Lerp(bottom, top, t));
            }
            tex.Apply(false, true);
            _gradientSprite = Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 1f);
            return _gradientSprite;
        }

        // ──────────────────────────────────────────────
        // NETWORK STATUS BODY  (v2 — Image-bars, large numbers)
        // ──────────────────────────────────────────────
        private void BuildNetworkStatusBody(GameObject card)
        {
            // Контейнер ниже section header'а с внутренним падингом
            var body = MakeRect(card.transform, "NSBody",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(Pad, Pad), new Vector2(-Pad, -SectionHeaderH - 2),
                new Vector2(0.5f, 0.5f));

            // Y-координаты идут СВЕРХУ ВНИЗ внутри body (anchorMin/Max=(0,1)/(1,1), pivot top).
            // Используем абсолютные offsets от верхней кромки body.
            float y = 8f;

            // ── Block 1: УСТОЙЧИВОСТЬ СЕТИ ─────────────────────────────
            AddNSCaption(body.gameObject, "УСТОЙЧИВОСТЬ СЕТИ", y, 14);
            y += 22;

            // Огромная цифра 100% + pulse-dot. Высота строки 88px — щедрый запас для шрифта 64.
            const float bigRowH = 88f;
            var bigRow = MakeRect(body.transform, "HealthRow",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -(y + bigRowH)), new Vector2(0, -y),
                new Vector2(0, 1));
            _nsHealthValue = AddText(bigRow.gameObject, "BigVal",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(0, 0), new Vector2(-48, 0),
                "100<size=32><color=#3FD17B>%</color></size>",
                64, FontStyle.Bold, SuccessCol, TextAnchor.MiddleLeft);
            _nsHealthValue.supportRichText = true;
            _nsHealthValue.lineSpacing = 0.9f;
            _nsHealthValue.horizontalOverflow = HorizontalWrapMode.Overflow;
            _nsHealthValue.verticalOverflow   = VerticalWrapMode.Overflow;

            // Pulse-dot справа от цифры (цвет перекрашиваем из UpdateNetworkStatus)
            _nsHealthDotImg = AddPulsingDot(bigRow.gameObject,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-34, -10), new Vector2(-14, 10),
                SuccessCol, 1.2f);

            y += bigRowH + 6;

            // Толстый прогресс-бар устойчивости (28px высоты)
            _nsHealthBar = MakeThickBar(body.transform, "HealthBar", y, 28);
            y += 28 + 16;

            // ── Separator ──
            AddSeparator(body.gameObject, y);
            y += 14;

            // ── Block 2: ВСЕГО УСТРОЙСТВ ───────────────────────────────
            AddNSCaption(body.gameObject, "ВСЕГО УСТРОЙСТВ", y, 14);
            y += 20;

            const float totalRowH = 40f;
            var totalRow = MakeRect(body.transform, "TotalRow",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -(y + totalRowH)), new Vector2(0, -y),
                new Vector2(0, 1));
            _nsTotalValue = AddText(totalRow.gameObject, "TotalVal",
                new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(0, 0), new Vector2(70, 0),
                "27", 34, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
            _nsTotalValue.horizontalOverflow = HorizontalWrapMode.Overflow;
            _nsTotalValue.verticalOverflow   = VerticalWrapMode.Overflow;
            _nsBreakdown = AddText(totalRow.gameObject, "Breakdown",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(74, 0), new Vector2(0, 0),
                "<color=#3FD17B>●</color> <b>27</b> норма   <color=#F0A040>●</color> <b>0</b> warn   <color=#F25050>●</color> <b>0</b> crit",
                12, FontStyle.Normal, TextDim, TextAnchor.MiddleLeft);
            _nsBreakdown.supportRichText = true;
            y += totalRowH + 8;

            // ── Separator ──
            AddSeparator(body.gameObject, y);
            y += 14;

            // ── Block 3: СРЕДНЯЯ НАГРУЗКА ──────────────────────────────
            AddNSCaption(body.gameObject, "СРЕДНЯЯ НАГРУЗКА", y, 14);
            y += 22;

            // Канал
            AddNSBarLabel(body.gameObject, "Канал", y);
            _nsBwBar = MakeThickBar(body.transform, "BwBar", y + 14, 16, leftOffset: 70, rightOffset: 60);
            _nsBwValue = AddText(body.gameObject, "BwVal",
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-56, -(y + 30)), new Vector2(0, -y),
                "0%", 15, FontStyle.Bold, SuccessCol, TextAnchor.MiddleRight);
            _nsBwValue.horizontalOverflow = HorizontalWrapMode.Overflow;
            y += 36;

            // CPU
            AddNSBarLabel(body.gameObject, "CPU", y);
            _nsCpuBar = MakeThickBar(body.transform, "CpuBar", y + 14, 16, leftOffset: 70, rightOffset: 60);
            _nsCpuValue = AddText(body.gameObject, "CpuVal",
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-56, -(y + 30)), new Vector2(0, -y),
                "0%", 15, FontStyle.Bold, SuccessCol, TextAnchor.MiddleRight);
            _nsCpuValue.horizontalOverflow = HorizontalWrapMode.Overflow;
            y += 34;

            // ── Footline ──
            _nsFootline = AddText(body.gameObject, "Foot",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -(y + 20)), new Vector2(0, -y - 2),
                "<color=#5A6B80>темп. <b>41.0°C</b>   •   потери <b>0.00%</b></color>",
                11, FontStyle.Normal, TextMuted, TextAnchor.MiddleLeft);
            _nsFootline.supportRichText = true;
        }

        // Caption-стиль: 12px uppercase muted, верхним краем на y от верха
        private void AddNSCaption(GameObject parent, string caption, float yTop, float h)
        {
            var t = AddText(parent, "Cap_" + caption,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -(yTop + h)), new Vector2(0, -yTop),
                caption, 12, FontStyle.Bold, TextDim, TextAnchor.MiddleLeft);
            t.raycastTarget = false;
        }

        private void AddNSBarLabel(GameObject parent, string lbl, float yTop)
        {
            var t = AddText(parent, "Lbl_" + lbl,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(0, -(yTop + 16)), new Vector2(64, -yTop),
                lbl, 13, FontStyle.Normal, TextDim, TextAnchor.MiddleLeft);
            t.raycastTarget = false;
        }

        private void AddSeparator(GameObject parent, float yTop)
        {
            var sep = MakeRect(parent.transform, "Sep",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -(yTop + 1)), new Vector2(0, -yTop),
                new Vector2(0, 1));
            var img = sep.gameObject.AddComponent<Image>();
            img.color = AccentSoft;
            img.raycastTarget = false;
        }

        /// <summary>
        /// Толстый горизонтальный прогресс-бар: track + цветной fill (Image.Filled, Horizontal Left).
        /// yTop — расстояние от верха parent; height — толщина; offsets для inset.
        /// Возвращает fill-Image (color/fillAmount настраиваются снаружи).
        /// </summary>
        private Image MakeThickBar(Transform parent, string name, float yTop, float height,
            float leftOffset = 0f, float rightOffset = 0f)
        {
            var row = MakeRect(parent, name,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(leftOffset, -(yTop + height)),
                new Vector2(-rightOffset, -yTop),
                new Vector2(0, 1));

            // Track
            var trackImg = row.gameObject.AddComponent<Image>();
            trackImg.color = BgTrack;
            trackImg.raycastTarget = false;

            // Fill
            var fillRect = MakeRect(row, "Fill",
                new Vector2(0, 0), new Vector2(1, 1),
                Vector2.zero, Vector2.zero,
                new Vector2(0, 0.5f));
            var fillImg = fillRect.gameObject.AddComponent<Image>();
            fillImg.color = SuccessCol;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            fillImg.raycastTarget = false;
            return fillImg;
        }

        private IEnumerator PulseAnimation(Graphic g, float minA, float maxA, float period)
        {
            float t = 0f;
            while (g != null)
            {
                t += Time.unscaledDeltaTime;
                float phase = (Mathf.Sin(t / period * Mathf.PI * 2f) + 1f) * 0.5f;
                var c = g.color;
                c.a = Mathf.Lerp(minA, maxA, phase);
                g.color = c;
                yield return null;
            }
        }

        // ──────────────────────────────────────────────
        // SLIDE ANIMATION
        // ──────────────────────────────────────────────
        private void SlideDevicePanel(bool show)
        {
            if (_deviceInfoRect == null || _deviceInfoCg == null) return;
            if (_devicePanelCoroutine != null) StopCoroutine(_devicePanelCoroutine);
            _devicePanelCoroutine = StartCoroutine(AnimateDevicePanel(show));
            if (!show && _metricsChart != null) _metricsChart.gameObject.SetActive(false);
        }

        private IEnumerator AnimateDevicePanel(bool show)
        {
            _devicePanelVisible          = show;
            _deviceInfoCg.interactable   = show;
            _deviceInfoCg.blocksRaycasts = show;

            float duration = 0.20f;
            float elapsed  = 0f;
            float fromX = show ? DeviceHideOffsetX : DeviceShowOffsetX;
            float toX   = show ? DeviceShowOffsetX : DeviceHideOffsetX;
            float fromA = show ? 0f : 1f;
            float toA   = show ? 1f : 0f;
            float y = _deviceInfoRect.anchoredPosition.y;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                _deviceInfoRect.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, t), y);
                _deviceInfoCg.alpha = Mathf.Lerp(fromA, toA, t);
                yield return null;
            }

            _deviceInfoRect.anchoredPosition = new Vector2(toX, y);
            _deviceInfoCg.alpha = toA;
            _devicePanelCoroutine = null;
        }

        private IEnumerator RebuildMiniMapNextFrame()
        {
            yield return null;
            yield return null;
            if (_miniMap == null || _miniMap.transform.parent == null) yield break;
            if (_miniMap.transform.childCount < 2)
            {
                Canvas.ForceUpdateCanvases();
                _miniMap.Build(_miniMap.transform.parent);
            }
        }
    }
}
