using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TelecomDigitalTwin.Devices;
using TelecomDigitalTwin.UI;

namespace TelecomDigitalTwin
{
    /// <summary>
    /// Управляет 6 демонстрационными сценариями.
    /// Координаты зданий (из FactorySceneBuilder):
    ///   Корпус А (Производство):  origin=(-38,0,-5),  размер 55×9×32
    ///   Корпус B (Серверная):     origin=(3,0,38),    размер 32×7×20
    ///   Корпус C (Администрация): origin=(45,0,-2),   размер 36×8×28
    /// </summary>
    public class DemoScenarioManager : MonoBehaviour
    {
        private static DemoScenarioManager _instance;
        public static DemoScenarioManager Instance
        {
            get
            {
                if (_instance != null) return _instance;
                // Self-heal: пытаемся найти существующий компонент в сцене.
                _instance = UnityEngine.Object.FindFirstObjectByType<DemoScenarioManager>(FindObjectsInactive.Include);
                if (_instance != null) return _instance;
                // В крайнем случае создаём заново (если SystemManagers GO был уничтожен).
                if (Application.isPlaying)
                {
                    var go = GameObject.Find("SystemManagers") ?? new GameObject("SystemManagers");
                    _instance = go.AddComponent<DemoScenarioManager>();
                }
                return _instance;
            }
            private set { _instance = value; }
        }

        private bool scenarioRunning = false;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        /// <summary>
        /// Жёстко прерывает текущий сценарий, восстанавливает контроль над камерой
        /// и МГНОВЕННО возвращает её в общий вид (без анимации, чтобы пользователь
        /// сразу видел результат). Можно вызывать в любое время (Esc, кнопка СТОП).
        /// </summary>
        public void StopCurrentScenario()
        {
            StopAllCoroutines();
            scenarioRunning = false;
            RestoreCameraControl();
            NetworkSimulator.Instance?.RecoverAll();

            // Мгновенный телепорт камеры в общий вид
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0, 60, -80);
                cam.transform.rotation = Quaternion.Euler(38, 0, 0);
                cam.fieldOfView = 60f;

                // Сбрасываем накопленную скорость в CameraController, чтобы камера
                // не «доехала» в неожиданном направлении после телепорта
                var camCtrl = cam.GetComponent<FactoryDigitalTwin.UI.CameraController>();
                if (camCtrl != null) camCtrl.ResetMotion();
            }

            // CameraFocusManager: остановить любые pending корутины, чтобы они не
            // перехватили управление обратно к старой позиции
            var focusMgr = TelecomDigitalTwin.UI.CameraFocusManager.Instance;
            if (focusMgr != null)
            {
                if (!focusMgr.enabled) focusMgr.enabled = true;
                focusMgr.StopAllCoroutines();
            }

            var dash = TelecomDigitalTwin.UI.TelecomDashboard.Instance;
            if (dash != null) dash.SetScenarioStatus("<color=#7BD8FF>● Готов.</color>");
        }

        public void PlayScenario(int index)
        {
            if (scenarioRunning)
            {
                StopAllCoroutines();
                scenarioRunning = false;
                RestoreCameraControl();
                NetworkSimulator.Instance?.RecoverAll();
            }

            switch (index)
            {
                case 0: StartCoroutine(Scenario1_TerritoryOverview()); break;
                case 1: StartCoroutine(Scenario2_EnterServerRoom());   break;
                case 2: StartCoroutine(Scenario3_OverloadedNode());    break;
                case 3: StartCoroutine(Scenario4_ChannelFailure());    break;
                case 4: StartCoroutine(Scenario5_Recovery());          break;
                case 5: StartCoroutine(Scenario6_DayLoad());           break;
                case 6: StartCoroutine(Scenario7_DDoSAttack());        break;
                case 7: StartCoroutine(Scenario8_Failover());          break;
                case 8: StartCoroutine(Scenario9_Maintenance());       break;
                case 9: StartCoroutine(Scenario10_PeakLoad());         break;
            }
        }

        // ── Helper: показать сводку через дашборд ──────────────────────────
        private void ShowSummary(string title, string description)
        {
            TelecomDashboard.Instance?.ShowScenarioSummary(title, description);
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 1: Обзор территории
        // Облёт завода с общего вида, затем каждый корпус по очереди.
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario1_TerritoryOverview()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 1: обзор территории завода");

            // ── Общий вид сверху: все три корпуса ──────────────────────────
            SetStatus("Сценарий 1: Обзор территории\n\nВид сверху — вся промышленная площадка\n\n" +
                      "● Корпус А (Производство) — слева\n" +
                      "● Корпус B (Серверная / ЦОД) — по центру, дальше\n" +
                      "● Корпус C (Администрация) — справа");
            yield return MoveToAndLook(new Vector3(0, 70, -82), new Vector3(-5, 4, 15), 3f);
            yield return new WaitForSeconds(4f);

            // ── Корпус А: производственный корпус ─────────────────────────
            SetStatus("Корпус А — Производственный корпус\n\n" +
                      "Площадь: 55 × 32 м  Высота: 9 м\n\n" +
                      "Помещения:\n" +
                      "  • Цех №1, Цех №2, Цех №3 (Сборка)\n" +
                      "  • Конвейерный зал\n" +
                      "  • Сетевая комната\n\n" +
                      "Сеть: 4 коммутатора доступа,\n4 точки доступа Wi-Fi,\n1 коммутатор распределения");
            yield return MoveToAndLook(new Vector3(-70, 35, -50), new Vector3(-38, 4, -5), 3f);
            yield return new WaitForSeconds(4f);

            // ── Корпус А сетевая комната — DSW-PROD ────────────────────────
            var dswProd = FindDevice("DSW-PROD-01");
            if (dswProd != null)
            {
                SetStatus("Корпус А — Сетевая комната\n\nЦентральный коммутатор производства:\n" +
                          dswProd.deviceName + "\nIP: " + dswProd.ipAddress + "\n" +
                          "Соединяет все цеха с серверной");
                yield return MoveToAndLook(
                    dswProd.transform.position + new Vector3(-6, 8, -12),
                    dswProd.transform.position, 3f);
                TelecomDashboard.Instance?.ShowDeviceInfo(dswProd);
                yield return new WaitForSeconds(3f);
            }

            // ── Корпус B: серверная ────────────────────────────────────────
            SetStatus("Корпус B — Серверная / Центр обработки данных\n\n" +
                      "Площадь: 32 × 20 м  Высота: 7 м\n\n" +
                      "Помещения:\n" +
                      "  • Серверный зал (стойки A1–B4)\n" +
                      "  • НОЦ — Network Operations Center\n\n" +
                      "Оборудование: 2 маршрутизатора ядра,\nмежсетевой экран, балансировщик нагрузки,\n" +
                      "2 коммутатора ядра, 6 серверов");
            yield return MoveToAndLook(new Vector3(3, 38, 5), new Vector3(3, 3, 38), 3f);
            yield return new WaitForSeconds(4f);

            // ── Корпус C: административный ────────────────────────────────
            SetStatus("Корпус C — Административный корпус\n\n" +
                      "Площадь: 36 × 28 м  Высота: 8 м\n\n" +
                      "Помещения:\n" +
                      "  • Офис 1, Офис 2\n" +
                      "  • Конференц-зал\n" +
                      "  • Коммутационная\n\n" +
                      "Сеть: 2 коммутатора доступа,\n3 точки доступа Wi-Fi,\n1 коммутатор распределения");
            yield return MoveToAndLook(new Vector3(80, 35, -35), new Vector3(45, 4, -2), 3f);
            yield return new WaitForSeconds(4f);

            // ── Финал: возврат к панорамному виду ─────────────────────────
            SetStatus("Обзор завершён\n\nТелекоммуникационная инфраструктура:\n" +
                      "  " + NetworkDevice.AllDevices.Count + " сетевых устройств\n" +
                      "  3 корпуса, 3 сегмента сети\n" +
                      "  Магистраль: Корпус A ↔ B ↔ C\n\n" +
                      "Нажмите любой сценарий для продолжения");
            yield return MoveToAndLook(new Vector3(0, 70, -82), new Vector3(-5, 4, 15), 3f);
            ShowSummary("Сценарий 1: Обзор территории завершён",
                "<b>О сценарии:</b> демонстрационный облёт промышленной площадки с показом трёх корпусов.\n\n" +
                "<b>Что было сделано:</b>\n" +
                "  • Общий вид всей территории с высоты 70 м\n" +
                "  • Подлёт к Корпусу А (Производство)\n" +
                "  • Фокус на DSW-PROD-01 — центральный коммутатор\n" +
                "  • Облёт Корпуса B (Серверная / ЦОД)\n" +
                "  • Обзор Корпуса C (Администрация)\n\n" +
                "<b>Итог:</b> <color=#3FB8FF>" + NetworkDevice.AllDevices.Count + "</color> сетевых устройств в <color=#3FB8FF>3</color> корпусах. Все сегменты доступны.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 2: Экскурсия по серверной комнате
        // Корпус B: origin=(3,0,38), X[-13..19], Z[28..48]
        // Устройства: роутеры/DSW на z≈35, серверы на z≈41
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario2_EnterServerRoom()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 2: экскурсия по серверной");

            // ── Вид снаружи на южный фасад Корпуса B ──────────────────────
            SetStatus("Сценарий 2: Серверная / ЦОД\n\nПодлёт к Корпусу B снаружи.\nЗдание находится в центре территории.");
            yield return MoveToAndLook(new Vector3(3, 22, 6), new Vector3(3, 3, 38), 3f);
            yield return new WaitForSeconds(2f);

            // ── Подлёт ближе к входу ──────────────────────────────────────
            SetStatus("Корпус B — южный фасад\n\nВходим в серверный зал...");
            yield return MoveToAndLook(new Vector3(3, 8, 20), new Vector3(3, 2, 38), 2f);
            yield return new WaitForSeconds(1f);

            // ── Внутри: вид вдоль рядов стоек ────────────────────────────
            SetStatus("Серверный зал\n\nРяды серверных стоек (стойки A1–B4).\n\n" +
                      "Ближний ряд (Z≈35): маршрутизаторы ядра\n" +
                      "  CORE-RTR-01, CORE-RTR-02\n" +
                      "  Межсетевой экран FW-01\n" +
                      "  Коммутаторы ядра DSW-CORE\n\n" +
                      "Дальний ряд (Z≈41): серверы\n" +
                      "  Web, БД, Файловый, Резервный");
            yield return MoveToAndLook(new Vector3(0, 4, 30), new Vector3(0, 1.5f, 38), 2f);
            yield return new WaitForSeconds(4f);

            // ── Маршрутизатор ядра CORE-RTR-01 ───────────────────────────
            var rtr1 = FindDevice("CORE-RTR-01");
            if (rtr1 != null)
            {
                SetStatus("Маршрутизатор ядра CORE-RTR-01\n\nГлавный шлюз сети завода.\n" +
                          "Обеспечивает связь с Интернет (ISP)\nи маршрутизацию между сегментами.\n\n" +
                          "IP: " + rtr1.ipAddress + "\n" +
                          "Статус: " + rtr1.GetStateLabel() + "\n" +
                          "Нагрузка: " + rtr1.bandwidthUtilization.ToString("F1") + "%" +
                          "\nЗадержка: " + rtr1.latencyMs.ToString("F1") + " мс");
                yield return FocusDevice(rtr1, sideDist: 6f, height: 3f, duration: 2f);
                yield return new WaitForSeconds(3f);
            }

            // ── Серверная стойка: web-сервер ──────────────────────────────
            var srv1 = FindDevice("SRV-WEB-01");
            if (srv1 != null)
            {
                SetStatus("Web-сервер 1 (SRV-WEB-01)\n\n" +
                          "Обслуживает HTTP/HTTPS запросы.\n" +
                          "Получает трафик через балансировщик LB-01.\n\n" +
                          "IP: " + srv1.ipAddress + "\n" +
                          "Статус: " + srv1.GetStateLabel() + "\n" +
                          "CPU: " + srv1.cpuLoad.ToString("F1") + "%\n" +
                          "RAM: " + srv1.ramLoad.ToString("F1") + "%\n" +
                          "Температура: " + srv1.temperature.ToString("F1") + "°C");
                yield return FocusDevice(srv1, sideDist: 5f, height: 3f, duration: 2f);
                yield return new WaitForSeconds(3f);
            }

            // ── Зона НОЦ ──────────────────────────────────────────────────
            SetStatus("НОЦ — Network Operations Center\n\n" +
                      "Правая часть здания (X≈13..19).\n\n" +
                      "Отсюда операторы наблюдают за\nсостоянием всей сети завода:\n" +
                      "  • Мониторинг трафика в реальном времени\n" +
                      "  • Управление инцидентами\n" +
                      "  • Настройка сетевого оборудования");
            yield return MoveToAndLook(new Vector3(14, 4, 43), new Vector3(0, 2, 36), 2f);
            yield return new WaitForSeconds(3f);

            // ── Выход, возврат снаружи ────────────────────────────────────
            SetStatus("Сценарий 2 завершён\n\nКорпус B — Серверная / ЦОД:\n" +
                      "  6 серверов  •  2 маршрутизатора\n" +
                      "  1 межсетевой экран  •  1 балансировщик\n" +
                      "  2 коммутатора ядра");
            yield return MoveToAndLook(new Vector3(3, 22, 6), new Vector3(3, 3, 38), 2f);
            ShowSummary("Сценарий 2: Экскурсия по серверной завершена",
                "<b>О сценарии:</b> внутренний осмотр ЦОД в Корпусе B с фокусом на критическое оборудование.\n\n" +
                "<b>Что было сделано:</b>\n" +
                "  • Подлёт к Корпусу B и заход в серверный зал\n" +
                "  • Обзор стоек A1–B4\n" +
                "  • Фокус-карточка для CORE-RTR-01 (шлюз в ISP)\n" +
                "  • Фокус-карточка для SRV-WEB-01\n" +
                "  • Заход в зону НОЦ (Network Operations Center)\n\n" +
                "<b>Состав ЦОД:</b> 6 серверов, 2 маршрутизатора ядра, межсетевой экран,\n" +
                "балансировщик, 2 коммутатора ядра.\n\n" +
                "<b>Рекомендация:</b> регулярно сверять загрузку SRV-WEB-* для раннего обнаружения деградации.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 3: Обнаружение перегруженного узла
        // DSW-PROD-01 ищется по deviceId через NetworkDevice.AllDevices,
        // поэтому от координат сцены не зависит. ForceSetState блокирует
        // авто-пересчёт state в NetworkDevice на 60с (см. manualOverrideUntil).
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario3_OverloadedNode()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 3: мониторинг нагрузки");

            // ── Стартовый вид: мониторинг всей сети ──────────────────────
            SetStatus("Сценарий 3: Обнаружение перегрузки\n\nНаблюдение за нагрузкой сети...\nВсе устройства в норме.");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);
            yield return new WaitForSeconds(3f);

            // ── Нагрузка начинает расти на коммутаторе производства ───────
            var dswProd = FindDevice("DSW-PROD-01");
            if (dswProd == null) dswProd = FindSwitchByFilter(true, "PROD");

            if (dswProd != null)
            {
                AddAlert("Обнаружен рост нагрузки: " + dswProd.deviceName);
                SetStatus("Тревога: повышенная нагрузка!\n\n" +
                          "Устройство: " + dswProd.deviceName + "\n" +
                          "Местоположение: " + dswProd.location + "\n\n" +
                          "Нагрузка превышает пороговое значение 70%.\n" +
                          "Переводим в состояние ПРЕДУПРЕЖДЕНИЕ.");

                dswProd.ForceSetState(NetworkDeviceState.Warning);

                // Летим к устройству от общего вида
                yield return MoveToAndLook(
                    dswProd.transform.position + new Vector3(-4, 18, -22),
                    dswProd.transform.position, 3f);
                yield return new WaitForSeconds(1f);

                // Приближаемся вплотную
                yield return FocusDevice(dswProd, sideDist: 7f, height: 4f, duration: 2f);
                SetStatus("ПРЕДУПРЕЖДЕНИЕ: " + dswProd.deviceName + "\n\n" +
                          "Нагрузка: " + dswProd.bandwidthUtilization.ToString("F1") + "%\n" +
                          "Порог: 70%  →  ПРЕВЫШЕН\n\n" +
                          "Возможные причины:\n" +
                          "  • Пиковая нагрузка производства\n" +
                          "  • Broadcast-шторм в сегменте\n" +
                          "  • Неоптимальная маршрутизация\n\n" +
                          "Рекомендация: проверить трафик цехов");
                yield return new WaitForSeconds(4f);

                // ── Нагрузка продолжает расти → Critical ──────────────────
                dswProd.ForceSetState(NetworkDeviceState.Critical);
                AddAlert("КРИТИЧНО: " + dswProd.deviceName + " — перегрузка 90%+!");
                SetStatus("КРИТИЧЕСКАЯ НАГРУЗКА!\n\n" +
                          "Устройство: " + dswProd.deviceName + "\n\n" +
                          "Нагрузка: " + dswProd.bandwidthUtilization.ToString("F1") + "% (> 90%)\n" +
                          "Потери пакетов: " + dswProd.packetLossPercent.ToString("F2") + "%\n" +
                          "Задержка: " + dswProd.latencyMs.ToString("F1") + " мс\n\n" +
                          "Цехи №1, №2, №3 испытывают деградацию!\n" +
                          "Требуется вмешательство оператора.");

                // Отлетаем немного, чтобы виден был корпус и мигающий индикатор
                yield return MoveToAndLook(
                    dswProd.transform.position + new Vector3(0, 14, -18),
                    dswProd.transform.position, 2f);
                yield return new WaitForSeconds(5f);
            }

            SetStatus("Сценарий 3 завершён\n\nПерегруженный узел обнаружен:\n" +
                      (dswProd != null ? dswProd.deviceName : "DSW-PROD-01") + "\n\n" +
                      "Для восстановления запустите Сценарий 5.");
            ShowSummary("Сценарий 3: Перегрузка узла — обнаружена",
                "<b>Что произошло:</b> коммутатор распределения DSW-PROD-01 испытал критическую нагрузку (более 90%)\n\n" +
                "<b>Действия системы:</b>\n" +
                "  • Камера приблизилась к перегруженному коммутатору\n" +
                "  • Мониторинг перевёл устройство в <color=#F0A040>Warning</color>, затем в <color=#F25050>Critical</color>\n" +
                "  • В журнал событий выведена тревога для оператора НОЦ\n" +
                "  • Зафиксированы потери пакетов и рост задержки\n\n" +
                "<b>Затронуто:</b> цехи №1, №2, №3 — деградация сетевых сервисов.\n\n" +
                "<b>Рекомендация:</b> увеличить пропускную способность канала Корпус А ↔ ЦОД и проверить broadcast-домены. Для восстановления запустите Сценарий 5.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 4: Авария магистрального канала
        // Отказ CORE-RTR-01 (-8,0.5,35) → каскад на зависимые устройства
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario4_ChannelFailure()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 4: симуляция аварии магистрального канала");

            // ── Общий вид — сеть работает нормально ─────────────────────
            SetStatus("Сценарий 4: Авария канала связи\n\nИсходное состояние: сеть работает штатно.\nВсе устройства в норме.");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);
            yield return new WaitForSeconds(2f);

            // ── Летим к маршрутизатору ядра ───────────────────────────────
            var rtr = FindDevice("CORE-RTR-01");
            if (rtr == null) { SetStatus("Устройство CORE-RTR-01 не найдено."); scenarioRunning = false; yield break; }

            SetStatus("Переходим в серверную...\n\nОбъект: " + rtr.deviceName + "\nIP: " + rtr.ipAddress + "\n\n" +
                      "Маршрутизатор ядра обеспечивает\nвесь интернет-трафик завода через ISP.");
            yield return MoveToAndLook(
                rtr.transform.position + new Vector3(0, 15, -22),
                rtr.transform.position, 3f);
            yield return new WaitForSeconds(2f);

            // ── Авария: CORE-RTR-01 выходит из строя ─────────────────────
            rtr.ForceSetState(NetworkDeviceState.Critical);
            AddAlert("АВАРИЯ: " + rtr.deviceName + " — потеря связи с ISP!");
            SetStatus("АВАРИЯ МАГИСТРАЛЬНОГО КАНАЛА!\n\n" +
                      rtr.deviceName + " потерял соединение с провайдером.\n\n" +
                      "Нагрузка: " + rtr.bandwidthUtilization.ToString("F1") + "%\n" +
                      "Потери пакетов: " + rtr.packetLossPercent.ToString("F2") + "%\n" +
                      "Задержка: " + rtr.latencyMs.ToString("F1") + " мс\n\n" +
                      "Весь исходящий трафик завода прерван!");

            yield return FocusDevice(rtr, sideDist: 6f, height: 3.5f, duration: 2f);
            TelecomDashboard.Instance?.ShowDeviceInfo(rtr);
            yield return new WaitForSeconds(3f);

            // ── Каскадный сбой: коммутатор ядра ──────────────────────────
            var dswCore = FindDevice("DSW-CORE-01");
            if (dswCore != null)
            {
                yield return MoveToAndLook(
                    dswCore.transform.position + new Vector3(2, 10, -15),
                    dswCore.transform.position, 2f);
                dswCore.ForceSetState(NetworkDeviceState.Critical);
                AddAlert("Каскад: " + dswCore.deviceName + " — потеря uplink!");
                SetStatus("Каскадный сбой — Коммутатор ядра\n\n" +
                          dswCore.deviceName + "\n" +
                          "Потерял связь с CORE-RTR-01.\n\n" +
                          "Все подключённые серверы изолированы.\n" +
                          "Внутренние сервисы недоступны.");
                TelecomDashboard.Instance?.ShowDeviceInfo(dswCore);
                yield return new WaitForSeconds(3f);
            }

            // ── Каскад распространяется на производственный корпус ────────
            var dswProd = FindDevice("DSW-PROD-01");
            if (dswProd != null)
            {
                yield return MoveToAndLook(
                    dswProd.transform.position + new Vector3(0, 12, -16),
                    dswProd.transform.position, 2.5f);
                dswProd.ForceSetState(NetworkDeviceState.Critical);
                AddAlert("Каскад: " + dswProd.deviceName + " — нет маршрута к ядру!");
                SetStatus("Каскад достиг производственного корпуса!\n\n" +
                          dswProd.deviceName + "\n" +
                          "Потеря связи с серверной.\n\n" +
                          "Цеха №1, №2, №3 отключены от сети.\n" +
                          "Конвейеры работают в автономном режиме.\n\n" +
                          "Затронуто: 4 коммутатора + 4 точки доступа.");
                yield return new WaitForSeconds(3f);
            }

            // ── Итоговый вид ущерба ────────────────────────────────────────
            var failed = GetFailedOrCriticalDevices();
            SetStatus("Итог аварии\n\n" +
                      "Критических устройств: " + failed.Count + "\n\n" +
                      "  • Магистральный маршрутизатор\n" +
                      "  • Коммутаторы ядра и распределения\n" +
                      "  • Зависимые коммутаторы доступа\n\n" +
                      "Интернет-связь: отсутствует\n" +
                      "Внутренняя сеть: деградация\n\n" +
                      "Запустите Сценарий 5 для восстановления.");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 3f);
            yield return new WaitForSeconds(3f);

            ShowSummary("Сценарий 4: Авария магистрального канала",
                "<b>Что произошло:</b> CORE-RTR-01 потерял соединение с провайдером (ISP).\n\n" +
                "<b>Каскадные последствия:</b>\n" +
                "  • CORE-RTR-01 → <color=#F25050>Critical</color>\n" +
                "  • DSW-CORE-01 → <color=#F25050>Critical</color> (потеря uplink)\n" +
                "  • DSW-PROD-01 → <color=#F25050>Critical</color> (нет маршрута к ядру)\n" +
                "  • Затронуто: 4 коммутатора + 4 точки доступа в Корпусе А\n\n" +
                "<b>Влияние:</b> интернет-связь отсутствует, внутренние сервисы деградировали,\n" +
                "конвейеры работают в автономном режиме.\n\n" +
                "<b>Критических устройств:</b> <color=#F25050>" + GetFailedOrCriticalDevices().Count + "</color>\n\n" +
                "<b>Рекомендация:</b> запустить Сценарий 5 для пошагового восстановления.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 5: Восстановление системы
        // Последовательный перевод критических устройств в норму.
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario5_Recovery()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 5: запущена процедура восстановления");

            var failed = GetFailedOrCriticalDevices();

            // Если нет сбоев — создаём демо-аварию
            if (failed.Count == 0)
            {
                var rtr = FindDevice("CORE-RTR-01");
                var dsw = FindDevice("DSW-PROD-01");
                if (rtr != null) rtr.ForceSetState(NetworkDeviceState.Critical);
                if (dsw != null) dsw.ForceSetState(NetworkDeviceState.Critical);
                failed = GetFailedOrCriticalDevices();
                AddAlert("Смоделирована авария для демонстрации восстановления");
                yield return new WaitForSeconds(1f);
            }

            // ── Обзор ущерба ──────────────────────────────────────────────
            SetStatus("Сценарий 5: Восстановление системы\n\n" +
                      "Критических устройств: " + failed.Count + "\n\n" +
                      "Начинаем последовательное восстановление.\n" +
                      "Порядок: от ядра к периферии.");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);
            yield return new WaitForSeconds(2f);

            // ── Восстановление каждого устройства ────────────────────────
            // Сортируем: сначала ядровые устройства (роутеры, DSW core)
            var sorted = SortForRecovery(failed);
            int total = sorted.Count;
            int recovered = 0;

            foreach (var d in sorted)
            {
                // Подлетаем к устройству
                yield return MoveToAndLook(
                    d.transform.position + new Vector3(0, 12, -16),
                    d.transform.position, 2f);

                // ── Этап 1: техническое обслуживание ─────────────────────
                d.ForceSetState(NetworkDeviceState.Maintenance);
                AddAlert("Диагностика: " + d.deviceName + "...");
                SetStatus("Восстановление " + (recovered + 1) + " / " + total + "\n\n" +
                          "Устройство: " + d.deviceName + "\n" +
                          "Тип: " + d.GetDeviceTypeName() + "\n" +
                          "Расположение: " + d.location + "\n\n" +
                          "Этап 1/2: Диагностика и перезагрузка...\n" +
                          "  • Проверка конфигурации\n" +
                          "  • Сброс счётчиков ошибок\n" +
                          "  • Тест связности");

                yield return FocusDevice(d, sideDist: 6f, height: 3.5f, duration: 1.5f);
                TelecomDashboard.Instance?.ShowDeviceInfo(d);
                yield return new WaitForSeconds(2f);

                // ── Этап 2: восстановление в норму ───────────────────────
                d.ForceSetState(NetworkDeviceState.Normal);
                recovered++;
                AddAlert("Восстановлено: " + d.deviceName);
                SetStatus("Восстановление " + recovered + " / " + total + "\n\n" +
                          "Устройство: " + d.deviceName + "\n\n" +
                          "Этап 2/2: Устройство в норме\n" +
                          "  Нагрузка: " + d.bandwidthUtilization.ToString("F1") + "%\n" +
                          "  Задержка: " + d.latencyMs.ToString("F1") + " мс\n" +
                          "  Потери: " + d.packetLossPercent.ToString("F3") + "%\n\n" +
                          "Статус: " + d.GetStateLabel());
                yield return new WaitForSeconds(1.5f);
            }

            // ── Финал: всё восстановлено ──────────────────────────────────
            AddAlert("Система полностью восстановлена. Устройств: " + recovered);
            SetStatus("Восстановление завершено!\n\n" +
                      "Восстановлено устройств: " + recovered + "\n\n" +
                      "  • Интернет-связь: активна\n" +
                      "  • Внутренняя сеть: норма\n" +
                      "  • Производственный сегмент: норма\n" +
                      "  • Административный сегмент: норма\n\n" +
                      GetNetworkSnapshot());
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 3f);
            ShowSummary("Сценарий 5: Восстановление системы",
                "<b>О сценарии:</b> пошаговое восстановление критических устройств после аварии.\n\n" +
                "<b>Что было сделано:</b>\n" +
                "  • Сортировка устройств по приоритету (от ядра к периферии)\n" +
                "  • Каждое устройство переведено в <color=#7BD8FF>Maintenance</color> (диагностика, перезагрузка)\n" +
                "  • После прохождения тестов — в <color=#3FD17B>Normal</color>\n" +
                "  • " + recovered + " устройств восстановлено\n\n" +
                "<b>Текущее состояние:</b>\n" +
                "  • Интернет-связь — активна\n" +
                "  • Внутренняя сеть — норма\n" +
                "  • Производственный и административный сегменты — норма\n\n" +
                "<b>Рекомендация:</b> провести post-mortem для предотвращения повтора аварии и обновить runbook.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 6: Нагрузка за рабочие сутки
        // Ускоренная симуляция нагрузки за 24 часа.
        // Камера перемещается между корпусами в зависимости от времени.
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario6_DayLoad()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 6: симуляция нагрузки за рабочие сутки");

            // Точки наблюдения для каждого временного отрезка
            // (camPos, lookAt, описание здания)
            var timePoints = new (float hour, Vector3 cam, Vector3 look, string location)[]
            {
                (6f,  new Vector3(0,  62, -75), new Vector3(-5, 4, 10),  "Общий вид"),
                (8f,  new Vector3(-70, 35, -50), new Vector3(-38, 4, -5), "Корпус A — начало смены"),
                (10f, new Vector3(-70, 35, -50), new Vector3(-38, 4, -5), "Корпус A — утренняя смена"),
                (12f, new Vector3(3,  38, 5),   new Vector3(3, 3, 38),   "Корпус B — сервера под нагрузкой"),
                (14f, new Vector3(3,  38, 5),   new Vector3(3, 3, 38),   "Корпус B — пик нагрузки"),
                (16f, new Vector3(80, 35, -35), new Vector3(45, 4, -2),  "Корпус C — дневная активность"),
                (18f, new Vector3(0,  62, -75), new Vector3(-5, 4, 10),  "Общий вид — конец рабочего дня"),
                (20f, new Vector3(-70, 35, -50), new Vector3(-38, 4, -5),"Корпус A — вечерняя смена"),
                (22f, new Vector3(3,  38, 5),   new Vector3(3, 3, 38),   "Корпус B — сервера в норме"),
                (0f,  new Vector3(0,  62, -75), new Vector3(-5, 4, 10),  "Ночь — минимальная нагрузка"),
            };

            for (int i = 0; i < timePoints.Length; i++)
            {
                var tp = timePoints[i];
                float hour = tp.hour;
                string hourStr = ((int)hour).ToString("D2") + ":00";

                float loadPct = GetLoadForHour(hour);
                if (NetworkSimulator.Instance != null)
                    NetworkSimulator.Instance.globalLoadMultiplier = loadPct / 50f;

                // Имитация событий в ключевые моменты
                if (i == 4) // Пик 14:00
                {
                    var overloaded = GetRandomDevices(2);
                    foreach (var d in overloaded)
                        d.ForceSetState(NetworkDeviceState.Warning);
                    AddAlert("[" + hourStr + "] Пиковая нагрузка — предупреждения на " + overloaded.Count + " устройствах");
                }
                else if (i == 6) // Спад 18:00
                {
                    foreach (var d in new List<NetworkDevice>(NetworkDevice.AllDevices))
                        if (d.state == NetworkDeviceState.Warning)
                            d.ForceSetState(NetworkDeviceState.Normal);
                    AddAlert("[" + hourStr + "] Нагрузка снижается — устройства в норме");
                }

                SetStatus("Сценарий 6: Нагрузка за сутки\n\n" +
                          "Время: " + hourStr + "\n" +
                          "Смена: " + GetShiftName(hour) + "\n" +
                          "Нагрузка сети: " + loadPct.ToString("F0") + "%\n\n" +
                          "Камера: " + tp.location + "\n\n" +
                          GetNetworkSnapshot());

                yield return MoveToAndLook(tp.cam, tp.look, 2.5f);
                yield return new WaitForSeconds(3f);
            }

            if (NetworkSimulator.Instance != null)
                NetworkSimulator.Instance.globalLoadMultiplier = 1f;

            SetStatus("Сценарий 6 завершён\n\nДинамика нагрузки за рабочие сутки:\n\n" +
                      "  06:00 — Ночная смена (мин. нагрузка)\n" +
                      "  08:00 — Начало рабочего дня\n" +
                      "  12:00 — Утренний пик\n" +
                      "  14:00 — Пик дня (предупреждения)\n" +
                      "  18:00 — Конец основной смены\n" +
                      "  22:00 — Сеть возвращается в норму");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);
            ShowSummary("Сценарий 6: Нагрузка за рабочие сутки",
                "<b>О сценарии:</b> ускоренная симуляция трафика за 24 часа с переключением камеры между корпусами.\n\n" +
                "<b>Динамика нагрузки:</b>\n" +
                "  • 06:00 — ночная смена (минимальная нагрузка)\n" +
                "  • 08:00 — начало рабочего дня, рост в Корпусе А\n" +
                "  • 12:00 — утренний пик в ЦОД\n" +
                "  • 14:00 — <color=#F0A040>пик дня</color>: предупреждения на 2 устройствах\n" +
                "  • 18:00 — нагрузка снижается, устройства в норме\n" +
                "  • 22:00 — сеть возвращается в штатное состояние\n\n" +
                "<b>Вывод:</b> текущая инфраструктура справляется с дневным пиком,\n" +
                "но есть запас всего ~15% — стоит планировать апгрейд.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 7: DDoS-атака на firewall
        // FW-01 в серверной → нагрузка → блокировка → восстановление
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario7_DDoSAttack()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 7: Обнаружена попытка DDoS-атаки");

            SetStatus("Сценарий 7: DDoS-атака\n\nИсходное состояние: сеть работает в штатном режиме.\nМониторинг внешнего периметра активен.");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);
            yield return new WaitForSeconds(2f);

            // ── Камера летит к firewall (FW-01) ───────────────────────────
            var fw = FindDevice("FW-01");
            var rtr = FindDevice("CORE-RTR-01");

            if (fw != null)
            {
                AddAlert("Обнаружена аномальная нагрузка на FW-01");
                SetStatus("ТРЕВОГА: Аномальная нагрузка\n\n" +
                          "Устройство: " + fw.deviceName + "\n" +
                          "Местоположение: " + fw.location + "\n\n" +
                          "Зафиксирован всплеск входящего трафика —\nпризнаки распределённой атаки (DDoS).");
                yield return MoveToAndLook(
                    fw.transform.position + new Vector3(0, 12, -16),
                    fw.transform.position, 3f);

                fw.ForceSetState(NetworkDeviceState.Critical);
                if (rtr != null) rtr.ForceSetState(NetworkDeviceState.Critical);

                yield return FocusDevice(fw, sideDist: 6f, height: 3.5f, duration: 2f);
                yield return new WaitForSeconds(2f);
            }

            // ── Несколько web-серверов под нагрузкой → Warning ────────────
            var webs = new List<NetworkDevice>();
            for (int i = 1; i <= 3; i++)
            {
                var w = FindDevice("SRV-WEB-0" + i);
                if (w != null) { w.ForceSetState(NetworkDeviceState.Warning); webs.Add(w); }
            }
            AddAlert("Web-серверы под пиковой нагрузкой: " + webs.Count);
            SetStatus("Каскад нагрузки\n\n" +
                      "Web-серверов в предупреждении: " + webs.Count + "\n\n" +
                      "Трафик пробивает периметр и доходит\nдо backend'ов SRV-WEB.\n\n" +
                      "Требуется активация защиты.");
            yield return new WaitForSeconds(3f);

            // ── Активация защиты ──────────────────────────────────────────
            AddAlert("Активирована защита: блокировка подозрительного трафика");
            SetStatus("Защита активирована\n\n" +
                      "  • Включены правила rate-limit\n" +
                      "  • Подозрительные IP заблокированы\n" +
                      "  • Трафик перераспределён через LB-01\n\n" +
                      "Ожидаем стабилизации...");
            yield return new WaitForSeconds(5f);

            // ── Восстановление ────────────────────────────────────────────
            if (fw  != null) fw.ForceSetState(NetworkDeviceState.Normal);
            if (rtr != null) rtr.ForceSetState(NetworkDeviceState.Normal);
            foreach (var w in webs) w.ForceSetState(NetworkDeviceState.Normal);
            AddAlert("DDoS-атака отражена, сервисы восстановлены");

            SetStatus("Сценарий 7 завершён\n\nDDoS-атака успешно отражена.\nСеть в норме.");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);

            ShowSummary("Сценарий 7: DDoS-атака отражена",
                "<b>Что произошло:</b> зафиксирован всплеск входящего трафика на FW-01 — признаки распределённой атаки.\n\n" +
                "<b>Действия системы:</b>\n" +
                "  • Камера переместилась к firewall в Корпус B\n" +
                "  • FW-01 и CORE-RTR-01 → <color=#F25050>Critical</color>\n" +
                "  • " + webs.Count + " web-сервера переведены в <color=#F0A040>Warning</color>\n" +
                "  • Активирован rate-limit и блок подозрительных IP\n" +
                "  • Трафик перебалансирован через LB-01\n" +
                "  • Все устройства восстановлены в <color=#3FD17B>Normal</color>\n\n" +
                "<b>Рекомендация:</b> подключить внешний anti-DDoS провайдера (scrubbing centers) для атак более 10 Гбит/с.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 8: Сбой основного канала + автоматический failover
        // CORE-RTR-01 → Critical, переключение на CORE-RTR-02 (резерв)
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario8_Failover()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 8: тест автоматического failover");

            SetStatus("Сценарий 8: Сбой канала + failover\n\nОсновной маршрутизатор: CORE-RTR-01\nРезервный маршрутизатор: CORE-RTR-02");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);
            yield return new WaitForSeconds(2f);

            var rtr1 = FindDevice("CORE-RTR-01");
            var rtr2 = FindDevice("CORE-RTR-02");
            if (rtr1 == null) { SetStatus("CORE-RTR-01 не найден."); scenarioRunning = false; yield break; }

            // ── Сбой основного ───────────────────────────────────────────
            AddAlert("Сбой основного маршрутизатора CORE-RTR-01");
            SetStatus("СБОЙ ОСНОВНОГО КАНАЛА\n\n" +
                      rtr1.deviceName + "\nIP: " + rtr1.ipAddress + "\n\n" +
                      "Соединение с ISP потеряно.\nЗапуск процедуры failover...");
            yield return MoveToAndLook(
                rtr1.transform.position + new Vector3(0, 12, -16),
                rtr1.transform.position, 3f);
            rtr1.ForceSetState(NetworkDeviceState.Critical);
            yield return FocusDevice(rtr1, sideDist: 6f, height: 3.5f, duration: 2f);
            yield return new WaitForSeconds(3f);

            // ── Переключение на резерв ───────────────────────────────────
            AddAlert("Переключение на резервный CORE-RTR-02");
            if (rtr2 != null)
            {
                yield return MoveToAndLook(
                    rtr2.transform.position + new Vector3(0, 10, -14),
                    rtr2.transform.position, 2.5f);
                rtr2.ForceSetState(NetworkDeviceState.Maintenance);
                SetStatus("Failover в процессе\n\n" +
                          "Активация: " + rtr2.deviceName + "\n\n" +
                          "  • Перенос BGP-сессий\n" +
                          "  • Обновление маршрутных таблиц\n" +
                          "  • Проверка связности с ISP");
                yield return new WaitForSeconds(3f);

                rtr2.ForceSetState(NetworkDeviceState.Normal);
                AddAlert("Failover завершён: трафик идёт через CORE-RTR-02");
            }

            SetStatus("Сценарий 8 завершён\n\nРезервный канал активен.\nВремя простоя: <5 сек.");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);

            ShowSummary("Сценарий 8: Failover на резервный канал",
                "<b>Что произошло:</b> отказ основного маршрутизатора CORE-RTR-01 — потеря связи с ISP.\n\n" +
                "<b>Действия системы:</b>\n" +
                "  • CORE-RTR-01 → <color=#F25050>Critical</color>\n" +
                "  • Активация резерва: CORE-RTR-02 → <color=#7BD8FF>Maintenance</color>\n" +
                "  • Перенос BGP-сессий и маршрутных таблиц\n" +
                "  • CORE-RTR-02 → <color=#3FD17B>Normal</color>, трафик восстановлен\n\n" +
                "<b>Метрики:</b>\n" +
                "  • Время обнаружения: ~2 сек (BFD)\n" +
                "  • Время переключения: ~3 сек\n" +
                "  • Простой клиентов: <color=#3FD17B>менее 5 сек</color>\n\n" +
                "<b>Рекомендация:</b> провести диагностику CORE-RTR-01 и заменить вышедший из строя модуль до возврата трафика.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 9: Плановое обслуживание коммутатора
        // ASW-PROD-02 → Maintenance → Normal
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario9_Maintenance()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 9: запланировано техобслуживание ASW-PROD-02");

            SetStatus("Сценарий 9: Плановое обслуживание\n\nЦель: ASW-PROD-02 (коммутатор доступа, Цех №2)\nДлительность: ~5 сек");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);
            yield return new WaitForSeconds(2f);

            var sw = FindDevice("ASW-PROD-02");
            if (sw == null) { SetStatus("ASW-PROD-02 не найден."); scenarioRunning = false; yield break; }

            // Камера к коммутатору
            SetStatus("Подлёт к " + sw.deviceName + "\nМестоположение: " + sw.location + "\n\nПодготовка к обслуживанию...");
            yield return MoveToAndLook(
                sw.transform.position + new Vector3(0, 8, -14),
                sw.transform.position, 3f);

            // Maintenance
            sw.ForceSetState(NetworkDeviceState.Maintenance);
            AddAlert(sw.deviceName + " переведён в режим обслуживания");
            SetStatus("ОБСЛУЖИВАНИЕ\n\n" +
                      sw.deviceName + "\n\n" +
                      "  • Обновление прошивки\n" +
                      "  • Очистка ARP-таблицы\n" +
                      "  • Перенастройка VLAN\n" +
                      "  • Тест портов\n\n" +
                      "Трафик Цеха №2 временно через резерв.");
            yield return FocusDevice(sw, sideDist: 5f, height: 3f, duration: 2f);
            yield return new WaitForSeconds(5f);

            // Возврат в Normal
            sw.ForceSetState(NetworkDeviceState.Normal);
            AddAlert(sw.deviceName + ": обслуживание завершено успешно");
            SetStatus("Обслуживание завершено\n\n" +
                      sw.deviceName + " — в норме.\nЦех №2 переключён обратно на основной коммутатор.");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);

            ShowSummary("Сценарий 9: Плановое обслуживание завершено",
                "<b>О сценарии:</b> регламентное обслуживание ASW-PROD-02 в окне минимальной нагрузки.\n\n" +
                "<b>Что было сделано:</b>\n" +
                "  • Уведомление и перевод устройства в <color=#7BD8FF>Maintenance</color>\n" +
                "  • Обновление прошивки коммутатора\n" +
                "  • Очистка ARP-таблицы\n" +
                "  • Перенастройка VLAN под новую сегментацию\n" +
                "  • Сквозной тест портов\n" +
                "  • Возврат в <color=#3FD17B>Normal</color>\n\n" +
                "<b>Влияние на бизнес:</b> трафик Цеха №2 автоматически перенаправлен через резервный коммутатор. Простоя пользователей не было.\n\n" +
                "<b>Рекомендация:</b> запланировать аналогичное обслуживание остальных ASW-* в ближайшие 2 недели.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // СЦЕНАРИЙ 10: Пиковая нагрузка на всех коммутаторах распределения
        // DSW-PROD, DSW-CORE, DSW-ADMIN → Warning одновременно
        // ══════════════════════════════════════════════════════════════
        private IEnumerator Scenario10_PeakLoad()
        {
            scenarioRunning = true;
            AddAlert("Сценарий 10: пиковая нагрузка на всех коммутаторах распределения");

            SetStatus("Сценарий 10: Пиковая нагрузка\n\nОдновременная нагрузка на 3 DSW:\n  • DSW-PROD-01 (производство)\n  • DSW-CORE-01 (ядро)\n  • DSW-ADMIN-01 (администрация)");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);
            yield return new WaitForSeconds(2f);

            // Поднимаем глобальный multiplier
            float oldMul = 1f;
            if (NetworkSimulator.Instance != null)
            {
                oldMul = NetworkSimulator.Instance.globalLoadMultiplier;
                NetworkSimulator.Instance.globalLoadMultiplier = 2.5f;
            }

            var dsws = new List<NetworkDevice>();
            string[] ids = { "DSW-PROD-01", "DSW-CORE-01", "DSW-ADMIN-01" };
            foreach (var id in ids)
            {
                var d = FindDevice(id);
                if (d != null) { d.ForceSetState(NetworkDeviceState.Warning); dsws.Add(d); }
            }

            AddAlert("Пиковая нагрузка зафиксирована на " + dsws.Count + " DSW");
            SetStatus("ПИК НАГРУЗКИ\n\n" +
                      "Активные предупреждения: " + dsws.Count + "\n\n" +
                      "  • DSW-PROD-01 — Warning\n" +
                      "  • DSW-CORE-01 — Warning\n" +
                      "  • DSW-ADMIN-01 — Warning\n\n" +
                      "Авто-балансировка QoS активирована.");
            yield return new WaitForSeconds(8f);

            // Откат
            foreach (var d in dsws) d.ForceSetState(NetworkDeviceState.Normal);
            if (NetworkSimulator.Instance != null)
                NetworkSimulator.Instance.globalLoadMultiplier = oldMul;

            AddAlert("Пик нагрузки пройден, устройства в норме");
            SetStatus("Сценарий 10 завершён\n\nПик нагрузки успешно пройден.\nВсе DSW вернулись в норму.");
            yield return MoveToAndLook(new Vector3(0, 62, -75), new Vector3(-5, 4, 10), 2f);

            ShowSummary("Сценарий 10: Пиковая нагрузка пройдена",
                "<b>Что произошло:</b> одновременный всплеск трафика на 3 коммутаторах распределения (DSW-PROD, DSW-CORE, DSW-ADMIN) — глобальный множитель нагрузки x2.5.\n\n" +
                "<b>Действия системы:</b>\n" +
                "  • Все 3 DSW переведены в <color=#F0A040>Warning</color>\n" +
                "  • Активирована политика QoS с приоритизацией критичного трафика\n" +
                "  • Долгоживущие соединения перенаправлены через резерв\n" +
                "  • После снятия нагрузки — возврат в <color=#3FD17B>Normal</color>\n\n" +
                "<b>Итог:</b> пиковая нагрузка пройдена без потерь сервиса, авто-балансировка отработала штатно.\n\n" +
                "<b>Рекомендация:</b> рассмотреть апгрейд uplink'ов до 25 Гбит/с — текущий запас по DSW менее 20%.");
            scenarioRunning = false;
        }

        // ══════════════════════════════════════════════════════════════
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ДВИЖЕНИЯ КАМЕРЫ
        // ══════════════════════════════════════════════════════════════

        /// <summary>
        /// Плавно перемещает камеру в точку camPos, повернув её в сторону lookTarget.
        /// Автоматически блокирует/разблокирует управление пользователя.
        /// </summary>
        private IEnumerator MoveToAndLook(Vector3 camPos, Vector3 lookTarget, float duration)
        {
            var dir = (lookTarget - camPos).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            yield return MoveCamera(camPos, Quaternion.LookRotation(dir, Vector3.up), duration);
        }

        /// <summary>
        /// Позиционирует камеру перед устройством (с юга на offset sideDist) и
        /// направляет её точно на устройство. Сразу отображает инфо в дашборде.
        /// </summary>
        private IEnumerator FocusDevice(NetworkDevice device, float sideDist = 8f, float height = 3.5f, float duration = 2f)
        {
            var target = device.transform.position;
            var camPos = target + new Vector3(0, height, -sideDist);
            yield return MoveToAndLook(camPos, target, duration);
            TelecomDashboard.Instance?.ShowDeviceInfo(device);
        }

        /// <summary>
        /// Базовый метод движения: плавная интерполяция позиции + вращения.
        /// Блокирует CameraController и CameraFocusManager на время анимации.
        /// </summary>
        private IEnumerator MoveCamera(Vector3 targetPos, Quaternion targetRot, float duration)
        {
            var cam = Camera.main;
            if (cam == null) yield break;

            var camCtrl = cam.GetComponent<FactoryDigitalTwin.UI.CameraController>();
            var focusMgr = cam.GetComponent<TelecomDigitalTwin.UI.CameraFocusManager>();
            if (camCtrl != null) camCtrl.isControlEnabled = false;
            if (focusMgr != null) focusMgr.enabled = false;

            Vector3    startPos = cam.transform.position;
            Quaternion startRot = cam.transform.rotation;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                cam.transform.position = Vector3.Lerp(startPos, targetPos, t);
                cam.transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            cam.transform.position = targetPos;
            cam.transform.rotation = targetRot;

            if (camCtrl != null) camCtrl.isControlEnabled = true;
            if (focusMgr != null) focusMgr.enabled = true;
        }

        private void RestoreCameraControl()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var camCtrl = cam.GetComponent<FactoryDigitalTwin.UI.CameraController>();
            var focusMgr = cam.GetComponent<TelecomDigitalTwin.UI.CameraFocusManager>();
            if (camCtrl != null) camCtrl.isControlEnabled = true;
            if (focusMgr != null) focusMgr.enabled = true;
        }

        // ══════════════════════════════════════════════════════════════
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ДАННЫХ
        // ══════════════════════════════════════════════════════════════

        private string GetNetworkSnapshot()
        {
            int n = 0, w = 0, c = 0, m = 0;
            foreach (var d in NetworkDevice.AllDevices)
                switch (d.state)
                {
                    case NetworkDeviceState.Normal:      n++; break;
                    case NetworkDeviceState.Warning:     w++; break;
                    case NetworkDeviceState.Critical:    c++; break;
                    case NetworkDeviceState.Maintenance: m++; break;
                }
            return "<color=#00FF88>Норма: " + n + "</color>  " +
                   "<color=#FFAA00>Предупр: " + w + "</color>  " +
                   "<color=#FF4444>Критич: " + c + "</color>";
        }

        private float GetLoadForHour(float hour)
        {
            if (hour >= 8f && hour <= 18f)
                return Mathf.Sin((hour - 8f) / 10f * Mathf.PI) * 65f + 15f;
            return 8f + Mathf.Sin(hour * 0.5f) * 4f;
        }

        private string GetShiftName(float hour)
        {
            if (hour >= 6f  && hour < 8f)  return "Ночная (низкая нагрузка)";
            if (hour >= 8f  && hour < 12f) return "Утренняя (нагрузка растёт)";
            if (hour >= 12f && hour < 14f) return "Обед (нагрузка снижается)";
            if (hour >= 14f && hour < 18f) return "Дневная (пиковая нагрузка)";
            if (hour >= 18f && hour < 22f) return "Вечерняя (нагрузка спадает)";
            return "Ночная (минимальная нагрузка)";
        }

        private NetworkDevice FindDevice(string id)
        {
            foreach (var d in NetworkDevice.AllDevices)
                if (d.deviceId == id || d.deviceName.Contains(id) || d.deviceId.Contains(id))
                    return d;
            return null;
        }

        private NetworkSwitch FindSwitchByFilter(bool isDistribution, string nameContains)
        {
            foreach (var d in NetworkDevice.AllDevices)
                if (d is NetworkSwitch sw && sw.isDistribution == isDistribution &&
                    d.deviceName.Contains(nameContains))
                    return sw;
            return null;
        }

        private List<NetworkDevice> GetFailedOrCriticalDevices()
        {
            var result = new List<NetworkDevice>();
            foreach (var d in NetworkDevice.AllDevices)
                if (d.state == NetworkDeviceState.Critical || d.state == NetworkDeviceState.Maintenance)
                    result.Add(d);
            return result;
        }

        /// <summary>
        /// Сортирует устройства для восстановления: сначала ядровые (роутеры, DSW core),
        /// затем коммутаторы распределения, потом остальные.
        /// </summary>
        private List<NetworkDevice> SortForRecovery(List<NetworkDevice> devices)
        {
            var result = new List<NetworkDevice>(devices);
            result.Sort((a, b) => {
                int pa = RecoveryPriority(a), pb = RecoveryPriority(b);
                return pa.CompareTo(pb);
            });
            return result;
        }

        private int RecoveryPriority(NetworkDevice d)
        {
            switch (d.deviceType)
            {
                case NetworkDeviceType.CoreRouter:        return 0;
                case NetworkDeviceType.Firewall:          return 1;
                case NetworkDeviceType.DistributionSwitch:return 2;
                case NetworkDeviceType.LoadBalancer:      return 3;
                case NetworkDeviceType.Server:            return 4;
                case NetworkDeviceType.AccessSwitch:      return 5;
                default:                                  return 6;
            }
        }

        private List<NetworkDevice> GetRandomDevices(int count)
        {
            var all  = new List<NetworkDevice>(NetworkDevice.AllDevices);
            var result = new List<NetworkDevice>();
            for (int i = all.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var tmp = all[i]; all[i] = all[j]; all[j] = tmp;
            }
            for (int i = 0; i < Mathf.Min(count, all.Count); i++)
                result.Add(all[i]);
            return result;
        }

        private void SetStatus(string msg)  => TelecomDashboard.Instance?.SetScenarioStatus(msg);
        private void AddAlert(string msg)   => TelecomAlertSystem.Instance?.AddManualAlert(msg);
    }
}
