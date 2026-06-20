using UnityEditor;
using UnityEngine;

/// <summary>
/// Минимальная batchmode-проверка: проект открывается, домен перезагружен без принудительного выхода по ошибке.
/// Запуск: Unity -batchmode -nographics -projectPath ... -executeMethod ZavodBatchSmoke.VerifyProjectLoads -logFile ... -quit
/// </summary>
public static class ZavodBatchSmoke
{
    public static void VerifyProjectLoads()
    {
        Debug.Log("[ZavodBatchSmoke] Проект загружен, компиляция завершена.");
        EditorApplication.Exit(0);
    }
}
