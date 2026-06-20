using UnityEngine;

namespace FactoryDigitalTwin.Core
{
    /// <summary>
    /// Типы производственного оборудования
    /// </summary>
    public enum EquipmentType
    {
        CNCMachine,         // Станок ЧПУ
        ConveyorBelt,       // Конвейер
        AssemblyLine,       // Сборочная линия
        WeldingRobot,       // Сварочный робот
        PressMachine,       // Пресс
        QualityControl,     // Контроль качества
        MaterialHandler,    // Погрузчик
        PackagingMachine,   // Упаковочная машина
        Unknown             // Неизвестное оборудование
    }

    /// <summary>
    /// Состояние оборудования
    /// </summary>
    public enum EquipmentStatus
    {
        Active,         // Активно
        Idle,           // Простаивает
        Warning,        // Предупреждение
        Critical,       // Критическое состояние
        Offline,        // Не в сети
        Maintenance     // Обслуживание
    }

    /// <summary>
    /// Тип потока материалов между оборудованием
    /// </summary>
    public enum MaterialFlowType
    {
        ConveyorBelt,       // Конвейерная лента
        ManualTransport,    // Ручная транспортировка
        RoboticTransport,   // Роботизированная транспортировка
        PipelineFlow        // Трубопроводный поток
    }

    /// <summary>
    /// Приоритет уведомления
    /// </summary>
    public enum AlertPriority
    {
        Low,
        Medium,
        High,
        Critical
    }
}
