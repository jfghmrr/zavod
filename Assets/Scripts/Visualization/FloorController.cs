using UnityEngine;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Контроллер этажа в здании
    /// </summary>
    public class FloorController : MonoBehaviour
    {
        [Header("Floor Info")]
        public int floorNumber = 1;
        public string floorName = "Этаж 1";

        [Header("Rooms")]
        public List<RoomController> rooms = new List<RoomController>();

        [Header("Visual Settings")]
        [Tooltip("Прозрачность стен")]
        [Range(0f, 1f)]
        public float wallTransparency = 0.3f;

        private BuildingController parentBuilding;

        void Start()
        {
            parentBuilding = GetComponentInParent<BuildingController>();
            DiscoverRooms();
        }

        /// <summary>
        /// Найти все комнаты на этаже
        /// </summary>
        private void DiscoverRooms()
        {
            rooms.Clear();
            var roomControllers = GetComponentsInChildren<RoomController>();
            rooms.AddRange(roomControllers);

            Debug.Log($"Floor {floorName}: найдено {rooms.Count} помещений");
        }

        /// <summary>
        /// Установить прозрачность стен
        /// </summary>
        public void SetWallTransparency(float transparency)
        {
            wallTransparency = Mathf.Clamp01(transparency);

            // Применяем к рендерерам стен
            var renderers = GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                if (renderer.gameObject.CompareTag("Wall"))
                {
                    var material = renderer.material;
                    var color = material.color;
                    color.a = wallTransparency;
                    material.color = color;
                }
            }
        }

        /// <summary>
        /// Показать этаж
        /// </summary>
        public void Show()
        {
            gameObject.SetActive(true);
        }

        /// <summary>
        /// Скрыть этаж
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
