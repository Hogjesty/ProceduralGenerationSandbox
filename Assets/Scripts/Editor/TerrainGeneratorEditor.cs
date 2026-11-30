using UnityEditor;
using UnityEngine;

// Цей скрипт змінює лише вигляд TerrainGenerator в інспекторі: додає кнопки
// і автооновлення. У готову гру він не потрапляє, бо лежить у папці "Editor".
[CustomEditor(typeof(TerrainGenerator))]
public class TerrainGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        TerrainGenerator generator = (TerrainGenerator)target;

        // Малюємо звичайні поля (сід, розмір, ...) і дізнаємось, чи щось змінилося.
        bool changed = DrawDefaultInspector();

        if (changed && generator.autoUpdate)
        {
            generator.Generate();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Згенерувати"))
        {
            generator.Generate();
        }

        if (GUILayout.Button("Новий випадковий сід"))
        {
            Undo.RecordObject(generator, "New seed"); // щоб Ctrl+Z повертав попередній сід
            generator.seed = Random.Range(0, 1000000);
            generator.Generate();
        }
    }
}
