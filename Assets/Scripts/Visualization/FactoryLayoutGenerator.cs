using UnityEngine;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Генератор многоуровневой структуры завода
    /// Создает иерархию: Site → Buildings → Floors → Rooms → Racks
    /// </summary>
    public class FactoryLayoutGenerator : MonoBehaviour
    {
        [Header("Site Configuration")]
        public string factorySiteName = "Завод №1";
        public Vector2 siteSize = new Vector2(200f, 200f);

        [Header("Buildings")]
        public int buildingCount = 3;
        public Vector2 buildingSize = new Vector2(40f, 60f);
        public float buildingHeight = 15f;
        public float buildingSpacing = 20f;

        [Header("Floors")]
        public int floorsPerBuilding = 2;
        public float floorHeight = 5f;

        [Header("Rooms")]
        public int roomsPerFloor = 4;
        public Vector2 roomSize = new Vector2(10f, 10f);

        [Header("Prefabs")]
        public GameObject buildingPrefab;
        public GameObject floorPrefab;
        public GameObject roomPrefab;
        public GameObject rackPrefab;

        [Header("Output")]
        public Transform siteRoot;

        /// <summary>
        /// Генерировать структуру завода
        /// </summary>
        [ContextMenu("Generate Factory Layout")]
        public void GenerateFactoryLayout()
        {
            Debug.Log("Генерация структуры завода...");

            // Создаем корень территории если нет
            if (siteRoot == null)
            {
                siteRoot = new GameObject($"Site_{factorySiteName}").transform;
                siteRoot.SetParent(transform);
            }

            // Очищаем предыдущие
            ClearSite();

            // Создаем здания
            for (int b = 0; b < buildingCount; b++)
            {
                CreateBuilding(b);
            }

            // Создаем менеджер иерархии если нет
            var hierarchyManager = FindAnyObjectByType<FactoryHierarchyManager>();
            if (hierarchyManager == null)
            {
                var managerObj = new GameObject("FactoryHierarchyManager");
                hierarchyManager = managerObj.AddComponent<FactoryHierarchyManager>();
                hierarchyManager.siteRoot = siteRoot;
            }

            Debug.Log($"✓ Создано зданий: {buildingCount}");
        }

        /// <summary>
        /// Создать здание
        /// </summary>
        private void CreateBuilding(int buildingIndex)
        {
            // Позиция здания
            Vector3 buildingPosition = CalculateBuildingPosition(buildingIndex);

            GameObject buildingObj;
            if (buildingPrefab != null)
            {
                buildingObj = Instantiate(buildingPrefab, siteRoot);
            }
            else
            {
                buildingObj = CreateBuildingGeometry(buildingPosition);
            }

            buildingObj.name = $"Building_{buildingIndex + 1:00}";
            buildingObj.transform.position = buildingPosition;

            // Добавляем контроллер
            var buildingController = buildingObj.GetComponent<BuildingController>();
            if (buildingController == null)
                buildingController = buildingObj.AddComponent<BuildingController>();

            buildingController.buildingId = $"BLDG_{buildingIndex + 1:00}";
            buildingController.buildingName = GetBuildingName(buildingIndex);
            buildingController.type = GetBuildingType(buildingIndex);

            // Создаем этажи
            for (int f = 0; f < floorsPerBuilding; f++)
            {
                CreateFloor(buildingObj.transform, f);
            }
        }

        /// <summary>
        /// Создать этаж
        /// </summary>
        private void CreateFloor(Transform buildingTransform, int floorIndex)
        {
            Vector3 floorPosition = new Vector3(0, floorHeight * floorIndex, 0);

            GameObject floorObj;
            if (floorPrefab != null)
            {
                floorObj = Instantiate(floorPrefab, buildingTransform);
            }
            else
            {
                floorObj = new GameObject($"Floor_{floorIndex + 1}");
                floorObj.transform.SetParent(buildingTransform);
            }

            floorObj.transform.localPosition = floorPosition;

            // Добавляем контроллер
            var floorController = floorObj.GetComponent<FloorController>();
            if (floorController == null)
                floorController = floorObj.AddComponent<FloorController>();

            floorController.floorNumber = floorIndex + 1;
            floorController.floorName = $"Этаж {floorIndex + 1}";

            // Создаем помещения
            for (int r = 0; r < roomsPerFloor; r++)
            {
                CreateRoom(floorObj.transform, r);
            }
        }

        /// <summary>
        /// Создать помещение
        /// </summary>
        private void CreateRoom(Transform floorTransform, int roomIndex)
        {
            Vector3 roomPosition = CalculateRoomPosition(roomIndex);

            GameObject roomObj;
            if (roomPrefab != null)
            {
                roomObj = Instantiate(roomPrefab, floorTransform);
            }
            else
            {
                roomObj = CreateRoomGeometry();
                roomObj.transform.SetParent(floorTransform);
            }

            roomObj.name = $"Room_{roomIndex + 1:00}";
            roomObj.transform.localPosition = roomPosition;

            // Добавляем контроллер
            var roomController = roomObj.GetComponent<RoomController>();
            if (roomController == null)
                roomController = roomObj.AddComponent<RoomController>();

            roomController.roomId = $"ROOM_{Random.Range(100, 999)}";
            roomController.roomName = GetRoomName(roomIndex);
            roomController.roomType = GetRoomType(roomIndex);
        }

        /// <summary>
        /// Создать геометрию здания
        /// </summary>
        private GameObject CreateBuildingGeometry(Vector3 position)
        {
            GameObject building = GameObject.CreatePrimitive(PrimitiveType.Cube);
            building.transform.localScale = new Vector3(buildingSize.x, buildingHeight, buildingSize.y);

            // Материал
            var renderer = building.GetComponent<Renderer>();
            renderer.material.color = new Color(0.7f, 0.7f, 0.7f);

            return building;
        }

        /// <summary>
        /// Создать геометрию помещения
        /// </summary>
        private GameObject CreateRoomGeometry()
        {
            GameObject room = new GameObject("RoomGeometry");

            // Пол
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(room.transform);
            floor.transform.localScale = new Vector3(roomSize.x, 0.1f, roomSize.y);
            floor.transform.localPosition = Vector3.zero;
            floor.GetComponent<Renderer>().material.color = new Color(0.2f, 0.2f, 0.2f);

            // Стены (полупрозрачные)
            CreateWalls(room.transform);

            return room;
        }

        /// <summary>
        /// Создать стены
        /// </summary>
        private void CreateWalls(Transform roomTransform)
        {
            float wallThickness = 0.2f;
            float wallHeight = floorHeight * 0.8f;

            // Передняя стена
            CreateWall(roomTransform, new Vector3(0, wallHeight / 2, roomSize.y / 2),
                      new Vector3(roomSize.x, wallHeight, wallThickness));

            // Задняя стена
            CreateWall(roomTransform, new Vector3(0, wallHeight / 2, -roomSize.y / 2),
                      new Vector3(roomSize.x, wallHeight, wallThickness));

            // Левая стена
            CreateWall(roomTransform, new Vector3(-roomSize.x / 2, wallHeight / 2, 0),
                      new Vector3(wallThickness, wallHeight, roomSize.y));

            // Правая стена
            CreateWall(roomTransform, new Vector3(roomSize.x / 2, wallHeight / 2, 0),
                      new Vector3(wallThickness, wallHeight, roomSize.y));
        }

        /// <summary>
        /// Создать стену
        /// </summary>
        private void CreateWall(Transform parent, Vector3 position, Vector3 scale)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(parent);
            wall.transform.localPosition = position;
            wall.transform.localScale = scale;
            wall.tag = "Wall";

            var renderer = wall.GetComponent<Renderer>();
            var material = renderer.material;
            material.color = new Color(0.8f, 0.8f, 0.8f, 0.3f);

            // Включаем прозрачность
            material.SetFloat("_Mode", 3); // Transparent
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
        }

        /// <summary>
        /// Рассчитать позицию здания
        /// </summary>
        private Vector3 CalculateBuildingPosition(int index)
        {
            int row = index / 2;
            int col = index % 2;

            float x = col * (buildingSize.x + buildingSpacing) - buildingSize.x / 2;
            float z = row * (buildingSize.y + buildingSpacing);

            return new Vector3(x, 0, z);
        }

        /// <summary>
        /// Рассчитать позицию помещения
        /// </summary>
        private Vector3 CalculateRoomPosition(int index)
        {
            int row = index / 2;
            int col = index % 2;

            float x = col * roomSize.x - roomSize.x / 2;
            float z = row * roomSize.y - roomSize.y / 2;

            return new Vector3(x, 0, z);
        }

        /// <summary>
        /// Получить название здания
        /// </summary>
        private string GetBuildingName(int index)
        {
            return index switch
            {
                0 => "Производственный корпус А",
                1 => "Серверная / ЦОД",
                2 => "Административный корпус",
                _ => $"Здание {index + 1}"
            };
        }

        /// <summary>
        /// Получить тип здания
        /// </summary>
        private BuildingType GetBuildingType(int index)
        {
            return index switch
            {
                0 => BuildingType.Production,
                1 => BuildingType.ServerRoom,
                2 => BuildingType.Administrative,
                _ => BuildingType.Production
            };
        }

        /// <summary>
        /// Получить название помещения
        /// </summary>
        private string GetRoomName(int index)
        {
            return index switch
            {
                0 => "Цех 1",
                1 => "Серверная",
                2 => "Коммутационная",
                3 => "Щитовая",
                _ => $"Помещение {index + 1}"
            };
        }

        /// <summary>
        /// Получить тип помещения
        /// </summary>
        private RoomType GetRoomType(int index)
        {
            return index switch
            {
                0 => RoomType.Workshop,
                1 => RoomType.ServerRoom,
                2 => RoomType.SwitchRoom,
                3 => RoomType.ElectricalRoom,
                _ => RoomType.Office
            };
        }

        /// <summary>
        /// Очистить территорию
        /// </summary>
        private void ClearSite()
        {
            if (siteRoot == null) return;

            for (int i = siteRoot.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(siteRoot.GetChild(i).gameObject);
            }
        }
    }
}
