using UnityEngine;
using System.Collections;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Контроллер навигации камеры с 4 режимами:
    /// - Free Fly (свободный полет)
    /// - Orbit (вращение вокруг объекта)
    /// - Focus Mode (автофокус на аварийное оборудование)
    /// - Smooth Transition (плавные переходы между уровнями)
    /// </summary>
    public class CameraNavigationController : MonoBehaviour
    {
        [Header("Camera Modes")]
        public CameraMode currentMode = CameraMode.FreeFly;

        [Header("Free Fly Settings")]
        public float flySpeed = 10f;
        public float fastFlyMultiplier = 3f;
        public float mouseSensitivity = 2f;

        [Header("Orbit Settings")]
        public float orbitDistance = 10f;
        public float orbitSpeed = 100f;
        public Transform orbitTarget;

        [Header("Focus Settings")]
        public float focusTransitionSpeed = 2f;
        public AnimationCurve focusCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("Distance Presets")]
        public float siteViewDistance = 100f;
        public float buildingViewDistance = 30f;
        public float roomViewDistance = 10f;
        public float rackViewDistance = 3f;

        [Header("Input")]
        public bool enableMouseLook = true;
        public KeyCode orbitKey = KeyCode.Mouse1;  // Правая кнопка мыши

        private Camera cam;
        private Vector3 targetPosition;
        private Quaternion targetRotation;
        private bool isTransitioning = false;
        private float orbitAngleX = 0f;
        private float orbitAngleY = 30f;

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam == null)
                cam = Camera.main;
        }

        void Update()
        {
            if (isTransitioning)
                return;

            switch (currentMode)
            {
                case CameraMode.FreeFly:
                    UpdateFreeFly();
                    break;

                case CameraMode.Orbit:
                    UpdateOrbit();
                    break;

                case CameraMode.Focus:
                    // Focus mode управляется через transition
                    break;
            }
        }

        /// <summary>
        /// Режим свободного полета
        /// </summary>
        private void UpdateFreeFly()
        {
            // Движение WASD
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");
            float upDown = 0f;

            if (Input.GetKey(KeyCode.Q)) upDown = -1f;
            if (Input.GetKey(KeyCode.E)) upDown = 1f;

            bool isFast = Input.GetKey(KeyCode.LeftShift);
            float speed = flySpeed * (isFast ? fastFlyMultiplier : 1f);

            Vector3 movement = transform.right * horizontal +
                              transform.forward * vertical +
                              Vector3.up * upDown;

            transform.position += movement * speed * Time.deltaTime;

            // Вращение мышью
            if (enableMouseLook && Input.GetKey(orbitKey))
            {
                float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
                float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

                transform.Rotate(Vector3.up, mouseX, Space.World);
                transform.Rotate(Vector3.left, mouseY, Space.Self);
            }

            // Зум колесом мыши
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0)
            {
                transform.position += transform.forward * scroll * flySpeed * 5f;
            }
        }

        /// <summary>
        /// Режим орбиты вокруг объекта
        /// </summary>
        private void UpdateOrbit()
        {
            if (orbitTarget == null)
            {
                currentMode = CameraMode.FreeFly;
                return;
            }

            // Вращение мышью
            if (Input.GetKey(orbitKey))
            {
                orbitAngleX += Input.GetAxis("Mouse X") * orbitSpeed * Time.deltaTime;
                orbitAngleY -= Input.GetAxis("Mouse Y") * orbitSpeed * Time.deltaTime;
                orbitAngleY = Mathf.Clamp(orbitAngleY, -80f, 80f);
            }

            // Зум
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            orbitDistance = Mathf.Clamp(orbitDistance - scroll * 5f, 1f, 100f);

            // Вычисляем позицию камеры
            Quaternion rotation = Quaternion.Euler(orbitAngleY, orbitAngleX, 0);
            Vector3 offset = rotation * (Vector3.back * orbitDistance);
            Vector3 targetPos = orbitTarget.position + offset;

            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 5f);
            transform.LookAt(orbitTarget.position);
        }

        /// <summary>
        /// Фокус на территории (Site View)
        /// </summary>
        public void FocusOnSite()
        {
            Vector3 sitePosition = Vector3.up * siteViewDistance;
            Quaternion siteRotation = Quaternion.Euler(60f, 0f, 0f);

            StartCoroutine(SmoothTransition(sitePosition, siteRotation, 1.5f));
            currentMode = CameraMode.FreeFly;
        }

        /// <summary>
        /// Фокус на здании
        /// </summary>
        public void FocusOnBuilding(Transform building)
        {
            if (building == null) return;

            Vector3 buildingPosition = building.position + new Vector3(0, buildingViewDistance * 0.5f, -buildingViewDistance);
            Quaternion buildingRotation = Quaternion.LookRotation(building.position - buildingPosition);

            StartCoroutine(SmoothTransition(buildingPosition, buildingRotation, 1.2f));
            currentMode = CameraMode.FreeFly;
        }

        /// <summary>
        /// Фокус на помещении
        /// </summary>
        public void FocusOnRoom(Transform room)
        {
            if (room == null) return;

            Vector3 roomPosition = room.position + new Vector3(0, roomViewDistance * 0.3f, -roomViewDistance);
            Quaternion roomRotation = Quaternion.LookRotation(room.position - roomPosition);

            StartCoroutine(SmoothTransition(roomPosition, roomRotation, 1.0f));
            currentMode = CameraMode.FreeFly;
        }

        /// <summary>
        /// Фокус на стойке
        /// </summary>
        public void FocusOnRack(Transform rack)
        {
            if (rack == null) return;

            orbitTarget = rack;
            orbitDistance = rackViewDistance;
            orbitAngleX = 0f;
            orbitAngleY = 15f;

            Vector3 rackPosition = rack.position + new Vector3(0, 1f, -rackViewDistance);
            Quaternion rackRotation = Quaternion.LookRotation(rack.position - rackPosition);

            StartCoroutine(SmoothTransition(rackPosition, rackRotation, 0.8f, () =>
            {
                currentMode = CameraMode.Orbit;
            }));
        }

        /// <summary>
        /// Фокус на конкретном оборудовании (для аварий)
        /// </summary>
        public void FocusOnEquipment(Transform equipment)
        {
            if (equipment == null) return;

            orbitTarget = equipment;
            orbitDistance = 2f;
            orbitAngleX = 45f;
            orbitAngleY = 20f;

            Vector3 equipmentPosition = equipment.position + new Vector3(1f, 1f, -2f);
            Quaternion equipmentRotation = Quaternion.LookRotation(equipment.position - equipmentPosition);

            StartCoroutine(SmoothTransition(equipmentPosition, equipmentRotation, 0.6f, () =>
            {
                currentMode = CameraMode.Orbit;
            }));
        }

        /// <summary>
        /// Плавный переход камеры
        /// </summary>
        private IEnumerator SmoothTransition(Vector3 targetPos, Quaternion targetRot, float duration, System.Action onComplete = null)
        {
            isTransitioning = true;

            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = focusCurve.Evaluate(elapsed / duration);

                transform.position = Vector3.Lerp(startPos, targetPos, t);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, t);

                yield return null;
            }

            transform.position = targetPos;
            transform.rotation = targetRot;

            isTransitioning = false;
            onComplete?.Invoke();
        }

        /// <summary>
        /// Установить режим камеры
        /// </summary>
        public void SetCameraMode(CameraMode mode)
        {
            currentMode = mode;
        }
    }

    public enum CameraMode
    {
        FreeFly,    // Свободный полет
        Orbit,      // Орбита вокруг объекта
        Focus       // Фокус на объекте
    }
}
