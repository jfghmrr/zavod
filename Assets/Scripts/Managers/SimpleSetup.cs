using UnityEngine;
using FactoryDigitalTwin.Managers;

/// <summary>
/// Точка входа — создаёт SceneSetup и запускает построение сцены.
/// Размещается на любом объекте в сцене (напр. на "_Bootstrap").
/// </summary>
public class SimpleSetup : MonoBehaviour
{
    void Start()
    {
        Debug.Log("═══════════════════════════════════════");
        Debug.Log("   ЗАПУСК ЦИФРОВОГО ДВОЙНИКА ЗАВОДА");
        Debug.Log("   Телекоммуникационная инфраструктура");
        Debug.Log("═══════════════════════════════════════");

        // Создаём и запускаем SceneSetup
        var setupObj = new GameObject("SceneSetup_Auto");
        var setup = setupObj.AddComponent<SceneSetup>();
        setup.setupOnStart = false; // Уже вызываем вручную
        setup.SetupScene();

        Debug.Log("═══════════════════════════════════════");
        Debug.Log("   ✓ СИСТЕМА ГОТОВА К РАБОТЕ!");
        Debug.Log("═══════════════════════════════════════");
        Debug.Log("УПРАВЛЕНИЕ:");
        Debug.Log("• WASD — перемещение      • ПКМ drag — вращение камеры");
        Debug.Log("• Q/E — вверх/вниз        • Shift — ускорение (x3)");
        Debug.Log("• Ctrl — точный режим     • Колесо — зум (FOV)");
        Debug.Log("• ММБ drag — панорам.     • F — фокус на аварийном");
        Debug.Log("• Tab — смена LOD         • Esc — общий вид");
        Debug.Log("• ЛКМ по устр. — инфо    • UI: кнопки сценариев — демо");
    }
}
