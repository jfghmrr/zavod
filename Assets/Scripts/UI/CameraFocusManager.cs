using UnityEngine;
using System.Collections;
using System.Reflection;
using TelecomDigitalTwin.Devices;
using UnityEngine.InputSystem;

namespace TelecomDigitalTwin.UI
{
    /// <summary>
    /// Управляет фокусировкой камеры на объектах и переключением LOD.
    /// Дополняет базовый CameraController (FactoryDigitalTwin.UI).
    /// </summary>
    public class CameraFocusManager : MonoBehaviour
    {
        public static CameraFocusManager Instance { get; private set; }

        [Header("Focus Settings")]
        public float focusDistance = 8f;
        public float focusDuration = 1.5f;

        [Header("LOD Distances")]
        public float lodFar = 100f;
        public float lodMid = 50f;
        public float lodClose = 15f;

        private Camera mainCamera;
        private Coroutine focusCoroutine;

        // LOD state
        private int currentLOD = 0; // 0=overview, 1=building, 2=room, 3=device
        private Keyboard keyboard;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            mainCamera = Camera.main;
            keyboard = Keyboard.current;
        }

        void Update()
        {
            keyboard = keyboard ?? Keyboard.current;
            if (keyboard == null) return;

            // Любое нажатие WASD/QE прерывает текущую анимацию SmoothMove,
            // возвращая управление CameraController мгновенно.
            if (focusCoroutine != null &&
                (keyboard.wKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame ||
                 keyboard.sKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame ||
                 keyboard.qKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame))
            {
                StopCoroutine(focusCoroutine);
                focusCoroutine = null;
                var cam = mainCamera != null ? mainCamera : Camera.main;
                var cc = cam?.GetComponent<FactoryDigitalTwin.UI.CameraController>();
                cc?.SyncStateFromTransform();
            }

            // F key — focus on selected device
            if (keyboard.fKey.wasPressedThisFrame)
                FocusOnNearestCritical();

            // Tab — cycle LOD levels
            if (keyboard.tabKey.wasPressedThisFrame)
                CycleLOD();

            // Escape — return to overview
            if (keyboard.escapeKey.wasPressedThisFrame)
                FocusOverview();
        }

        public void FocusOn(Vector3 targetPosition, float distance = -1f)
        {
            if (mainCamera == null) return;
            float dist = distance > 0 ? distance : focusDistance;
            Vector3 direction = (mainCamera.transform.position - targetPosition).normalized;
            if (direction.magnitude < 0.1f) direction = new Vector3(0, 0.5f, -1f).normalized;
            Vector3 targetCamPos = targetPosition + direction * dist + Vector3.up * dist * 0.3f;
            Quaternion targetRot = Quaternion.LookRotation(targetPosition - targetCamPos);

            if (focusCoroutine != null) StopCoroutine(focusCoroutine);
            focusCoroutine = StartCoroutine(SmoothMove(targetCamPos, targetRot, focusDuration));
        }

        public void FocusOverview()
        {
            // Self-enable in case scenario disabled this component
            if (!enabled) enabled = true;
            if (focusCoroutine != null) StopCoroutine(focusCoroutine);
            focusCoroutine = StartCoroutine(SmoothMove(
                new Vector3(0, 60, -80),
                Quaternion.Euler(38, 0, 0),
                1.2f));
            currentLOD = 0;
        }

        private void FocusOnNearestCritical()
        {
            // Раньше летел к ЛЮБОМУ Warning/Critical — нежелательно: при warn>0 случайный F утаскивает камеру.
            // Теперь: если есть выделенное устройство — фокус на нём; иначе ничего не делаем.
            var dashboard = TelecomDashboard.Instance;
            NetworkDevice target = dashboard != null ? GetSelectedDevice(dashboard) : null;
            if (target != null)
                FocusOn(target.transform.position, focusDistance);
            else
                Debug.Log("[CameraFocusManager] F: устройство не выбрано — клик ЛКМ по устройству, потом F");
        }

        private static NetworkDevice GetSelectedDevice(TelecomDashboard dashboard)
        {
            // Используем reflection чтобы не менять TelecomDashboard API
            var field = typeof(TelecomDashboard).GetField("selectedDevice", BindingFlags.NonPublic | BindingFlags.Instance);
            return field?.GetValue(dashboard) as NetworkDevice;
        }

        private void CycleLOD()
        {
            currentLOD = (currentLOD + 1) % 4;
            switch (currentLOD)
            {
                case 0: // Overview
                    FocusOverview();
                    TelecomDashboard.Instance?.SetScenarioStatus("LOD: Обзор территории (высота 60м)");
                    break;
                case 1: // Building level
                    if (focusCoroutine != null) StopCoroutine(focusCoroutine);
                    focusCoroutine = StartCoroutine(SmoothMove(
                        new Vector3(0, 25, -30), Quaternion.Euler(25, 0, 0), 1.5f));
                    TelecomDashboard.Instance?.SetScenarioStatus("LOD: Уровень зданий");
                    break;
                case 2: // Room level
                    if (focusCoroutine != null) StopCoroutine(focusCoroutine);
                    focusCoroutine = StartCoroutine(SmoothMove(
                        new Vector3(3, 10, 32), Quaternion.Euler(15, 180, 0), 1.5f));
                    TelecomDashboard.Instance?.SetScenarioStatus("LOD: Уровень комнат");
                    break;
                case 3: // Device level
                    FocusOnNearestCritical();
                    TelecomDashboard.Instance?.SetScenarioStatus("LOD: Уровень устройств");
                    break;
            }
        }

        private IEnumerator SmoothMove(Vector3 targetPos, Quaternion targetRot, float duration)
        {
            Vector3 startPos = mainCamera.transform.position;
            Quaternion startRot = mainCamera.transform.rotation;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0, 1, elapsed / duration);
                mainCamera.transform.position = Vector3.Lerp(startPos, targetPos, t);
                mainCamera.transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            mainCamera.transform.position = targetPos;
            mainCamera.transform.rotation = targetRot;
        }
    }
}
