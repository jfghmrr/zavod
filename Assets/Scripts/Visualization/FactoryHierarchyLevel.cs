namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Уровни детализации завода
    /// </summary>
    public enum FactoryHierarchyLevel
    {
        Site,       // Территория завода (вид сверху)
        Building,   // Здание (этажи)
        Room,       // Помещение (цех, серверная)
        Rack        // Стойка (детальный вид оборудования)
    }
}
