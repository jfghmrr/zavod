using UnityEngine;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Контроллер здания на территории завода
    /// </summary>
    public class BuildingController : MonoBehaviour
    {
        [Header("Building Info")]
        public string buildingId;
        public string buildingName = "Производственный корпус";

        [Header("Building Type")]
        public BuildingType type = BuildingType.Production;

        [Header("Floors")]
        public List<FloorController> floors = new List<FloorController>();

        [Header("Visual")]
        public Renderer buildingRenderer;
        public Color normalColor = new Color(0.7f, 0.7f, 0.7f);
        public Color selectedColor = new Color(0.2f, 0.8f, 1f);

        private bool isSelected = false;

        void Start()
        {
            if (string.IsNullOrEmpty(buildingId))
                buildingId = $"BLDG_{Random.Range(1000, 9999)}";

            // Находим все этажи
            DiscoverFloors();
        }

        /// <summary>
        /// Найти все этажи в здании
        /// </summary>
        private void DiscoverFloors()
        {
            floors.Clear();
            var floorControllers = GetComponentsInChildren<FloorController>();
            floors.AddRange(floorControllers);

            Debug.Log($"Building {buildingName}: найдено {floors.Count} этажей");
        }

        /// <summary>
        /// Выбрать здание
        /// </summary>
        public void Select()
        {
            isSelected = true;
            UpdateVisual();
        }

        /// <summary>
        /// Снять выбор
        /// </summary>
        public void Deselect()
        {
            isSelected = false;
            UpdateVisual();
        }

        /// <summary>
        /// Обновить визуал
        /// </summary>
        private void UpdateVisual()
        {
            if (buildingRenderer != null)
            {
                buildingRenderer.material.color = isSelected ? selectedColor : normalColor;
            }
        }

        /// <summary>
        /// Получить информацию о здании
        /// </summary>
        public string GetInfo()
        {
            return $"{buildingName}\n" +
                   $"ID: {buildingId}\n" +
                   $"Тип: {GetBuildingTypeName()}\n" +
                   $"Этажей: {floors.Count}";
        }

        private string GetBuildingTypeName()
        {
            return type switch
            {
                BuildingType.Production => "Производственный",
                BuildingType.Administrative => "Административный",
                BuildingType.ServerRoom => "ЦОД/Серверная",
                BuildingType.TelecomHub => "Телеком-узел",
                _ => "Неизвестно"
            };
        }

        void OnMouseDown()
        {
            // Переход на уровень Building
            FactoryHierarchyManager.Instance?.FocusOnBuilding(this);
        }
    }

    public enum BuildingType
    {
        Production,         // Производственный корпус
        Administrative,     // Административный корпус
        ServerRoom,         // ЦОД / Серверная
        TelecomHub,         // Телеком-узел / Электрощитовая
        Warehouse           // Склад
    }
}
