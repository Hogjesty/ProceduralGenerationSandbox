using UnityEngine;

// Цей скрипт будує ландшафт із шуму Перліна.
// RequireComponent означає: коли ти додаєш TerrainGenerator на об'єкт,
// Unity сам додасть туди Terrain і TerrainCollider (без них скрипт не працює).
[RequireComponent(typeof(Terrain), typeof(TerrainCollider))]
public class TerrainGenerator : MonoBehaviour
{
    // ── Налаштування, які видно в інспекторі ──────────────────────────────

    [Header("Сід")]
    [Tooltip("Одне число, з якого виростає весь світ. Той самий сід = той самий світ.")]
    public int seed = 12345;

    [Header("Розмір світу")]
    [Tooltip("Ширина і довжина світу в метрах.")]
    public float worldSize = 500f;

    [Tooltip("Максимальна висота в метрах (найвища можлива точка).")]
    public float maxHeight = 60f;

    [Tooltip("Скільки клітинок у карті висот по одній стороні. Більше = детальніше, але повільніше. " +
             "Unity вимагає число виду 2^n + 1, тому скрипт сам підправить його (129, 257, 513...).")]
    public int resolution = 257;

    [Header("Шум")]
    [Tooltip("Наскільки широкі НАЙБІЛЬШІ пагорби (перший шар), у метрах.")]
    public float hillSize = 200f;

    [Tooltip("Скільки шарів шуму накладаємо. 1 = лише великі хвилі, 5-6 = природний рельєф з дрібними деталями.\n" +
             "Офіційна назва: octaves (октави).")]
    [Range(1, 8)]
    public int layers = 5;

    [Tooltip("У скільки разів кожен наступний шар ДРІБНІШИЙ (вужчі горби). 2 = удвічі дрібніший.\n" +
             "Офіційна назва: lacunarity.")]
    [Range(1f, 4f)]
    public float detailStep = 2f;

    [Tooltip("Яку частку ВИСОТИ має кожен наступний шар порівняно з попереднім. 0.5 = удвічі нижчий.\n" +
             "Менше = гладкий рельєф, більше = шорсткий і скелястий.\n" +
             "Офіційна назва: persistence.")]
    [Range(0f, 1f)]
    public float heightStep = 0.5f;

    [Header("Редактор")]
    [Tooltip("Якщо увімкнено, ландшафт перебудовується одразу, коли ти змінюєш будь-яке число.")]
    public bool autoUpdate = true;

    // ── Unity викликає Start один раз, коли ти натискаєш Play ─────────────
    private void Start()
    {
        Generate();
    }

    // ── Головна функція: будує ландшафт ───────────────────────────────────
    public void Generate()
    {
        // 1. Підправляємо роздільність до найближчого допустимого числа (2^n + 1).
        resolution = Mathf.Clamp(Mathf.ClosestPowerOfTwo(resolution - 1) + 1, 33, 1025);

        // 2. Сід → зсув шуму.
        //    Шум Перліна — це одна нескінченна "карта хвиль". Сід просто вибирає,
        //    з якого місця цієї карти ми почнемо читати. Різний сід = інше місце = інший світ.
        //    Кожен шар отримує СВІЙ зсув. Якби всі шари читали шум з одного місця,
        //    їхні горби збігалися б і рельєф виглядав би штучно.
        System.Random random = new System.Random(seed);
        Vector2[] layerOffsets = new Vector2[layers];
        for (int i = 0; i < layers; i++)
        {
            layerOffsets[i] = new Vector2(random.Next(-10000, 10000), random.Next(-10000, 10000));
        }

        // 3. Таблиця висот: по одному числу (від 0 до 1) на кожну клітинку.
        float[,] heights = new float[resolution, resolution];

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                // Переводимо номер клітинки в метри світу.
                // Наприклад, при worldSize 500 і resolution 257 одна клітинка ≈ 2 метри.
                float worldX = (float)x / (resolution - 1) * worldSize;
                float worldZ = (float)z / (resolution - 1) * worldSize;

                // Накладаємо шари шуму один на одного, як художник:
                // спочатку великі мазки (гори й долини), потім усе дрібніші деталі.
                float height = 0f;
                float layerSize = hillSize; // ширина горбів поточного шару, у метрах
                float layerHeight = 1f;     // наскільки сильно поточний шар впливає на висоту
                float maxPossible = 0f;     // сума всіх layerHeight, щоб потім звести результат до 0..1

                for (int i = 0; i < layers; i++)
                {
                    // Ділимо на layerSize: так ми "розтягуємо" шум до потрібної ширини горбів.
                    float sampleX = worldX / layerSize + layerOffsets[i].x;
                    float sampleZ = worldZ / layerSize + layerOffsets[i].y;

                    // Mathf.PerlinNoise повертає плавне число від 0 до 1.
                    height += Mathf.PerlinNoise(sampleX, sampleZ) * layerHeight;
                    maxPossible += layerHeight;

                    // Наступний шар: дрібніший і нижчий.
                    layerSize /= detailStep;
                    layerHeight *= heightStep;
                }

                // Ділимо на максимально можливу суму, щоб висота лишилась у межах 0..1,
                // скільки б шарів ми не додали.
                height /= maxPossible;

                // Увага: Unity зберігає висоти як [рядок, стовпець] = [z, x], а не [x, z].
                heights[z, x] = height;
            }
        }

        // 4. Віддаємо таблицю в Terrain.
        TerrainData data = GetOrCreateTerrainData();
        data.heightmapResolution = resolution;
        data.size = new Vector3(worldSize, maxHeight, worldSize); // висота 1 у таблиці = maxHeight метрів
        data.SetHeights(0, 0, heights);
    }

    // ── Допоміжне: дає TerrainData, з яким можна працювати ────────────────
    // TerrainData — це "дані ландшафту" (висоти, текстури, дерева).
    // Ми створюємо його в пам'яті й не зберігаємо файлом: світ однаково
    // можна відтворити з сіда, тож зберігати мегабайти висот нема сенсу.
    private TerrainData GetOrCreateTerrainData()
    {
        Terrain terrain = GetComponent<Terrain>();
        TerrainCollider terrainCollider = GetComponent<TerrainCollider>();

        // Для об'єктів Unity завжди "== null", а не "is null":
        // лише "==" помічає знищені об'єкти (ті, що в інспекторі показуються як Missing).
        if (terrain.terrainData == null)
        {
            TerrainData data = new TerrainData();
            data.name = "Generated Terrain";
            data.hideFlags = HideFlags.DontSave; // не записувати в сцену

            terrain.terrainData = data;
        }

        // Матеріал визначає, як ландшафт малюється на екрані.
        // Якщо його немає, ландшафт буде рожевим (так Unity показує "шейдер не знайдено").
        // Беремо стандартний шейдер ландшафту з URP.
        if (terrain.materialTemplate == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shader != null)
            {
                terrain.materialTemplate = new Material(shader) { hideFlags = HideFlags.DontSave };
            }
        }

        // Колайдер (те, об що спотикаються гравець і предмети) має знати ті самі дані.
        terrainCollider.terrainData = terrain.terrainData;
        return terrain.terrainData;
    }
}
