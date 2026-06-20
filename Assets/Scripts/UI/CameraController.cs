using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TelecomDigitalTwin.Devices;

namespace FactoryDigitalTwin.UI
{
    /// <summary>
    /// Управление камерой для навигации по сцене — best-practice FPS/RTS контроллер.
    ///
    /// Клавиши:
    ///   WASD        — движение (forward/back/left/right)
    ///   Q/E         — вверх/вниз
    ///   Shift       — быстрое движение (fastMoveSpeed)
    ///   Ctrl        — точное движение (precisionMoveSpeed)
    ///   ПКМ drag    — вращение камеры (yaw + pitch)
    ///   Scroll      — изменение FOV (zoom)
    ///   ММБ drag    — горизонтальное/вертикальное панорамирование
    ///   ЛКМ         — клик по сетевым устройствам (Raycast)
    ///
    /// Внешние зависимости (сохранены для DemoScenarioManager и TelecomDashboard):
    ///   isControlEnabled — false блокирует весь ввод
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        // ── СКОРОСТИ ДВИЖЕНИЯ ──────────────────────────────────────────────
        [Header("Movement")]
        [Tooltip("Обычная скорость (м/с)")]
        public float moveSpeed       = 10f;
        [Tooltip("Быстрое движение с Shift (м/с)")]
        public float fastMoveSpeed   = 30f;
        [Tooltip("Точное движение с Ctrl (м/с)")]
        public float precisionMoveSpeed = 3f;
        [Tooltip("Зарезервировано для обратной совместимости")]
        public float rotationSpeed   = 100f;

        // ── СГЛАЖИВАНИЕ ДВИЖЕНИЯ ───────────────────────────────────────────
        [Header("Movement Smoothing")]
        [Tooltip("Время разгона до целевой скорости (сек)")]
        public float moveSmoothTime  = 0.10f;
        [Tooltip("Время торможения до нуля (сек) — должно быть меньше moveSmoothTime")]
        public float stopSmoothTime  = 0.06f;

        // ── МЫШЬ ──────────────────────────────────────────────────────────
        [Header("Mouse Control")]
        public bool  enableMouseRotation = true;
        [Tooltip("Чувствительность мыши (пикс → градусы). Норма: 0.1–0.3")]
        public float mouseSensitivity    = 0.15f;
        [Tooltip("Минимальный pitch (взгляд вниз), обычно -85")]
        public float pitchClampMin       = -85f;
        [Tooltip("Максимальный pitch (взгляд вверх), обычно 85")]
        public float pitchClampMax       =  85f;

        // ── ЗУМИРОВАНИЕ (FOV) ──────────────────────────────────────────────
        [Header("Zoom (FOV)")]
        public float zoomSpeed     = 5f;
        [Tooltip("Минимальный FOV (приблизить)")]
        public float minZoom       = 20f;
        [Tooltip("Максимальный FOV (отдалить)")]
        public float maxZoom       = 90f;
        public float zoomSmoothTime = 0.15f;

        // ── ПАНОРАМИРОВАНИЕ (MMБ) ──────────────────────────────────────────
        [Header("Middle Mouse Pan")]
        [Tooltip("Скорость панорамирования средней кнопкой мыши")]
        public float middleMousePanSpeed = 0.05f;

        // ── ОГРАНИЧЕНИЯ ПОЗИЦИИ ────────────────────────────────────────────
        [Header("Position Clamps")]
        [Tooltip("Минимальная высота камеры — чтобы не улетала под пол")]
        public float minY = 2f;
        [Tooltip("Максимальная высота камеры")]
        public float maxY = 250f;
        [Tooltip("Радиус допустимой зоны по горизонтали от центра сцены")]
        public float maxHorizontalRange = 400f;

        // ── ДОМАШНЯЯ ПОЗИЦИЯ (H) ───────────────────────────────────────────
        [Header("Home Position (клавиша H)")]
        public Vector3 homePosition = new Vector3(0f, 60f, -80f);
        public Vector3 homeEulerRotation = new Vector3(38f, 0f, 0f);

        // ── СОВМЕСТИМОСТЬ ──────────────────────────────────────────────────
        /// <summary>
        /// Установите false чтобы заблокировать ввод во время анимации сценариев.
        /// Используется DemoScenarioManager и TelecomDashboard.
        /// </summary>
        [HideInInspector] public bool isControlEnabled = true;

        // ── ПРИВАТНЫЕ ПОЛЯ ─────────────────────────────────────────────────

        // Углы камеры: хранятся явно, не через transform.Rotate (нет drift)
        private float _yaw;   // вращение вокруг Y (горизонталь)
        private float _pitch; // вращение вокруг X (вертикаль)

        // SmoothDamp для движения
        private Vector3 _currentVelocity;
        private Vector3 _smoothDampRef;

        // SmoothDamp для FOV
        private float _targetFOV;
        private float _fovVelocity;

        // Состояние кнопок мыши
        private bool _isRightDragging;
        private bool _isMiddlePanning;

        // Input System устройства
        private Keyboard keyboard;
        private Mouse    mouse;

#if UNITY_EDITOR
        private float _diagPrintTimer;
        private float _camGuardTimer;
#endif

        private static readonly List<RaycastResult> s_UiRaycastHits = new List<RaycastResult>(16);

        // ── LIFECYCLE ──────────────────────────────────────────────────────

        void Start()
        {
            keyboard = Keyboard.current;
            mouse    = Mouse.current;
            Application.runInBackground = true;  // Editor не теряет ввод при Alt+Tab
            isControlEnabled = true;             // явная инициализация (на случай если сцена начинает не с дефолта)
            SyncStateFromTransform();
        }

        /// <summary>
        /// Синхронизирует внутренние yaw/pitch/_targetFOV с текущим состоянием
        /// transform/Camera. Вызывать после внешнего изменения позиции/поворота
        /// (например, после Stop сценария или FocusOn), иначе камера «дёрнется»
        /// при следующем кадре движения мыши.
        /// </summary>
        public void SyncStateFromTransform()
        {
            Vector3 euler = transform.eulerAngles;
            _yaw   = euler.y;
            _pitch = euler.x > 180f ? euler.x - 360f : euler.x;
            _pitch = Mathf.Clamp(_pitch, pitchClampMin, pitchClampMax);

            var cam = GetComponent<Camera>();
            _targetFOV = cam != null ? cam.fieldOfView : 60f;
        }

        /// <summary>
        /// Сбрасывает накопленную скорость движения и состояние drag/pan.
        /// Вызывается после телепорта камеры (например, кнопка СТОП), чтобы
        /// она не «доехала» в случайном направлении.
        /// </summary>
        public void ResetMotion()
        {
            _currentVelocity = Vector3.zero;
            _smoothDampRef   = Vector3.zero;
            _isRightDragging = false;
            _isMiddlePanning = false;
            Cursor.visible   = true;
            SyncStateFromTransform();
        }

        void Update()
        {
            // Перезахват устройств при hot-plug (редко, но нужно)
            if (keyboard == null || mouse == null)
            {
                keyboard = Keyboard.current;
                mouse    = Mouse.current;
                return;
            }

#if UNITY_EDITOR
            // Watchdog: подавляем чужие камеры (MCP-пакеты создают __capCam и подобные),
            // которые перекрывают нашу Main Camera в рендере. Проверяем раз в 2 сек.
            _camGuardTimer += Time.unscaledDeltaTime;
            if (_camGuardTimer > 2f)
            {
                _camGuardTimer = 0f;
                SuppressOverlayCameras();
            }
#endif

            if (Time.timeScale == 0f) return;  // защита от Pause

#if UNITY_EDITOR
            _diagPrintTimer += Time.unscaledDeltaTime;
            if (_diagPrintTimer > 1f &&
                (keyboard.wKey.isPressed || keyboard.aKey.isPressed ||
                 keyboard.sKey.isPressed || keyboard.dKey.isPressed ||
                 keyboard.qKey.isPressed || keyboard.eKey.isPressed))
            {
                _diagPrintTimer = 0f;
                Debug.Log($"[Cam] W={keyboard.wKey.isPressed} A={keyboard.aKey.isPressed} " +
                          $"S={keyboard.sKey.isPressed} D={keyboard.dKey.isPressed} " +
                          $"pos={transform.position:F2}");
            }
#endif

            // Самореанимация: любая клавиша движения сбрасывает залипший isControlEnabled
            // (например если сценарий прервался exception'ом и забыл вернуть управление)
            if (!isControlEnabled)
            {
                if (keyboard.wKey.isPressed || keyboard.sKey.isPressed ||
                    keyboard.aKey.isPressed || keyboard.dKey.isPressed ||
                    keyboard.qKey.isPressed || keyboard.eKey.isPressed)
                {
                    isControlEnabled = true;
                    Debug.Log("[CameraController] Управление возвращено (нажата клавиша движения)");
                }
                else return;
            }

            // H — мгновенный возврат к домашней позиции (для случая «улетел и не понимаю где»)
            if (keyboard.hKey.wasPressedThisFrame)
                GoHome();

            HandleMovement();
            HandleRotation();
            HandleZoom();
            HandleMiddleMousePan();
            ClampPosition();
        }

        /// <summary>Телепортирует камеру к homePosition. Доступно по клавише H и публично.</summary>
        public void GoHome()
        {
            transform.position = homePosition;
            transform.rotation = Quaternion.Euler(homeEulerRotation);
            _currentVelocity = Vector3.zero;
            _smoothDampRef   = Vector3.zero;
            SyncStateFromTransform();
        }

        /// <summary>Ограничивает позицию камеры — не пускает под пол и за пределы карты.</summary>
        private void ClampPosition()
        {
            var p = transform.position;
            p.y = Mathf.Clamp(p.y, minY, maxY);
            p.x = Mathf.Clamp(p.x, -maxHorizontalRange, maxHorizontalRange);
            p.z = Mathf.Clamp(p.z, -maxHorizontalRange, maxHorizontalRange);
            transform.position = p;
        }

        void LateUpdate()
        {
            if (keyboard == null || mouse == null)
            {
                keyboard = Keyboard.current;
                mouse    = Mouse.current;
                return;
            }

            if (!isControlEnabled) return;

            // После обработки UI в том же кадре — иначе New Input System даёт ложный «не над UI».
            HandleDeviceClick();
        }

        // ── ДВИЖЕНИЕ ──────────────────────────────────────────────────────

        private void HandleMovement()
        {
            // Приоритет: Ctrl → precision, Shift → fast, иначе normal
            float speed;
            bool ctrlHeld = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            if (ctrlHeld)
                speed = precisionMoveSpeed;
            else if (keyboard.leftShiftKey.isPressed)
                speed = fastMoveSpeed;
            else
                speed = moveSpeed;

            // Гибридная схема (best of both):
            //   W/S — по ИСТИННОМУ forward камеры → при наклоне вниз W приближает
            //         к цели (например, к цехам), а не двигает только горизонтально.
            //         ClampPosition.minY не даст уйти под пол.
            //   A/D — по ГОРИЗОНТАЛЬНОМУ right (без Y-компоненты), чтобы strafe не
            //         «нырял» под пол при наклоне камеры.
            //   Q/E — вертикаль по миру (независимо от взгляда).
            Vector3 trueForward = transform.forward;
            if (trueForward.sqrMagnitude < 0.001f) trueForward = Vector3.forward;
            trueForward.Normalize();

            Vector3 flatRight = transform.right;
            flatRight.y = 0f;
            if (flatRight.sqrMagnitude < 0.001f) flatRight = Vector3.right;
            flatRight.Normalize();

            Vector3 inputDir = Vector3.zero;
            if (keyboard.wKey.isPressed) inputDir += trueForward;
            if (keyboard.sKey.isPressed) inputDir -= trueForward;
            if (keyboard.aKey.isPressed) inputDir -= flatRight;
            if (keyboard.dKey.isPressed) inputDir += flatRight;
            if (keyboard.eKey.isPressed) inputDir += Vector3.up;
            if (keyboard.qKey.isPressed) inputDir -= Vector3.up;

            // Нормализуем только при диагональном вводе (чтобы не ускорять по диагонали)
            if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

            Vector3 targetVelocity = inputDir * speed;

            // Используем разные smoothTime для разгона и торможения
            float smoothTime = inputDir.sqrMagnitude > 0.001f ? moveSmoothTime : stopSmoothTime;
            _currentVelocity = Vector3.SmoothDamp(
                _currentVelocity, targetVelocity, ref _smoothDampRef, smoothTime);

            transform.position += _currentVelocity * Time.deltaTime;
        }

        // ── ВРАЩЕНИЕ (YAW / PITCH) ─────────────────────────────────────────

        private void HandleRotation()
        {
            if (!enableMouseRotation) return;

            // ПКМ нажата — начинаем drag (без CursorLockMode.Locked — на macOS Editor это нестабильно)
            if (mouse.rightButton.wasPressedThisFrame)
            {
                _isRightDragging = true;
                Cursor.visible = false;
            }
            if (mouse.rightButton.wasReleasedThisFrame)
            {
                _isRightDragging = false;
                Cursor.visible = true;
            }

            if (!_isRightDragging) return;

            // mouse.delta — пиксельное смещение за кадр (не умножаем на Time.deltaTime)
            Vector2 delta = mouse.delta.ReadValue();

            _yaw   += delta.x * mouseSensitivity;
            _pitch -= delta.y * mouseSensitivity; // инверт Y: мышь вверх → взгляд вверх

            // Clamp: предотвращаем переворот через полюс
            _pitch = Mathf.Clamp(_pitch, pitchClampMin, pitchClampMax);

            // Применяем одним вызовом: нет накопления ошибок, нет gimbal lock
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        // ── ЗУМИРОВАНИЕ (FOV) ──────────────────────────────────────────────

        private void HandleZoom()
        {
            float scroll = mouse.scroll.ReadValue().y;

            // Если курсор над UI (например над ScrollRect в карточке сценариев) —
            // колесо обрабатывает только UI, камера не должна двигаться.
            // Иначе скролл сценариев одновременно меняет обзор завода.
            if (Mathf.Abs(scroll) > 0.001f && IsPointerOverUi(mouse.position.ReadValue()))
            {
                // Всё равно плавно подтягиваем FOV (если ранее был изменён) — без новых вводов.
                var cam0 = GetComponent<Camera>();
                if (cam0 != null)
                    cam0.fieldOfView = Mathf.SmoothDamp(cam0.fieldOfView, _targetFOV, ref _fovVelocity, zoomSmoothTime);
                return;
            }

            // Alt + колесо → FOV zoom (для тонкой подстройки угла обзора).
            // Просто колесо → DOLLY: приближение/удаление камеры по направлению взгляда.
            // Это даёт настоящий «зум к цели» — объекты реально становятся ближе.
            bool altHeld = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;

            if (Mathf.Abs(scroll) > 0.001f)
            {
                if (altHeld)
                {
                    float direction = scroll > 0f ? -1f : 1f;
                    _targetFOV += direction * zoomSpeed;
                    _targetFOV  = Mathf.Clamp(_targetFOV, minZoom, maxZoom);
                }
                else
                {
                    // Dolly: 1 «щелчок» колеса = существенный шаг приближения.
                    // Один щелчок мыши обычно даёт scroll = ±120 (Windows) или ±1 (нормализованный).
                    // Делим на 120 чтобы получить количество шагов, затем умножаем на dollyStep.
                    float steps = scroll / 120f;
                    if (Mathf.Abs(steps) < 0.01f) steps = Mathf.Sign(scroll); // нормализованный режим
                    float dollyStep = 4f; // метров за щелчок
                    transform.position += transform.forward * (steps * dollyStep);
                }
            }

            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.fieldOfView = Mathf.SmoothDamp(
                    cam.fieldOfView, _targetFOV, ref _fovVelocity, zoomSmoothTime);
            }
        }

        // ── ПАНОРАМИРОВАНИЕ СРЕДНЕЙ КНОПКОЙ ────────────────────────────────

        private void HandleMiddleMousePan()
        {
            if (mouse.middleButton.wasPressedThisFrame)  _isMiddlePanning = true;
            if (mouse.middleButton.wasReleasedThisFrame) _isMiddlePanning = false;

            if (!_isMiddlePanning) return;

            Vector2 delta = mouse.delta.ReadValue();

            // Пан по локальным осям камеры (не умножаем на Time.deltaTime — delta за кадр)
            Vector3 pan = (-transform.right * delta.x + -transform.up * delta.y)
                          * middleMousePanSpeed;
            transform.position += pan;
        }

        // ── КЛИК ПО УСТРОЙСТВАМ ────────────────────────────────────────────

        /// <summary>
        /// Обрабатывает клик ЛКМ по сетевым устройствам через Physics.Raycast.
        /// OnMouseDown() не работает при activeInputHandler = New Input System.
        /// </summary>
        private void HandleDeviceClick()
        {
            // Не регистрировать клик если зажата ПКМ (идёт вращение)
            if (!mouse.leftButton.wasPressedThisFrame || _isRightDragging) return;
            if (IsPointerOverUi(mouse.position.ReadValue())) return;

            var cam = Camera.main;
            if (cam == null) return;

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit, 500f))
            {
                var device = hit.collider.GetComponent<NetworkDevice>()
                          ?? hit.collider.GetComponentInParent<NetworkDevice>();
                if (device != null)
                    NetworkDevice.TriggerClick(device);
            }
        }

        /// <summary>
        /// Надёжная проверка «курсор над UI» для Overlay Canvas + New Input System.
        /// <see cref="EventSystem.IsPointerOverGameObject()"/> без id часто возвращает false.
        /// </summary>
        private static bool IsPointerOverUi(Vector2 screenPosition)
        {
            if (EventSystem.current == null) return false;

            s_UiRaycastHits.Clear();
            var data = new PointerEventData(EventSystem.current) { position = screenPosition };
            EventSystem.current.RaycastAll(data, s_UiRaycastHits);
            return s_UiRaycastHits.Count > 0;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Отключает камеры которые могут перекрывать нашу Main Camera в рендере
        /// (одинаковый targetDisplay, нет targetTexture, depth >= нашей).
        /// MCP-пакеты и Editor-расширения иногда добавляют такие камеры (__capCam).
        /// </summary>
        private void SuppressOverlayCameras()
        {
            var myCam = GetComponent<Camera>();
            if (myCam == null) return;
            var all = UnityEngine.Object.FindObjectsByType<Camera>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in all)
            {
                if (c == myCam || c == null) continue;
                if (c.targetDisplay == myCam.targetDisplay &&
                    c.targetTexture == null &&
                    c.depth >= myCam.depth)
                {
                    Debug.LogWarning($"[CameraController] Подавлена чужая камера '{c.name}' (depth={c.depth}) — перекрывала Main Camera");
                    c.enabled = false;
                }
            }
        }
#endif

        /// <summary>
        /// Программное движение камеры — для UI-кнопок навигации.
        /// Сбрасывает накопленную скорость, чтобы камера не «доехала» после.
        /// </summary>
        public void MoveBy(Vector3 worldDelta)
        {
            transform.position += worldDelta;
            _currentVelocity = Vector3.zero;
            _smoothDampRef   = Vector3.zero;
            ClampPosition();
        }
    }
}
