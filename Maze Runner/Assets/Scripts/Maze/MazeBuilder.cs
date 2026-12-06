using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

[RequireComponent(typeof(NavMeshSurface))]
public class MazeBuilder : MonoBehaviour
{
    const string GeneratedName = "Generated";

    [SerializeField, TextArea(10, 30)] string layout =
        "###############\n" +
        "#P....#......K#\n" +
        "#.###.#.#####.#\n" +
        "#.#...#.#..K#.#\n" +
        "#.#.###.#.#.#.#\n" +
        "#C..#...#.#...#\n" +
        "###.#.###.###.#\n" +
        "#...#.....#X..#\n" +
        "#.#######.#.#.#\n" +
        "#K........#...#\n" +
        "#############E#";

    [SerializeField] float cellSize = 3f;
    [SerializeField] float wallHeight = 3f;
    [SerializeField] Material wallMaterial;
    [SerializeField] Material floorMaterial;

    [Header("Spawning")]
    [SerializeField] PlayerController player;
    [SerializeField] List<MazeSpawn> spawns = new List<MazeSpawn>();

    void Awake()
    {
        BuildGeometry();
        GetComponent<NavMeshSurface>().BuildNavMesh();
        SpawnActors();
    }

    [ContextMenu("Build Maze")]
    public void BuildGeometry()
    {
        Transform old = transform.Find(GeneratedName);
        if (old != null)
        {
            if (Application.isPlaying)
            {
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            else
            {
                DestroyImmediate(old.gameObject);
            }
        }

        Transform root = new GameObject(GeneratedName).transform;
        root.SetParent(transform, false);

        string[] rows = Rows();
        int width = 0;
        foreach (string row in rows) width = Mathf.Max(width, row.Length);

        GameObject floor = CreateBlock("Floor", root, floorMaterial);
        floor.transform.localPosition = new Vector3(width * cellSize / 2f, -0.05f, rows.Length * cellSize / 2f);
        floor.transform.localScale = new Vector3(width * cellSize, 0.1f, rows.Length * cellSize);

        for (int r = 0; r < rows.Length; r++)
        {
            for (int c = 0; c < rows[r].Length; c++)
            {
                if (rows[r][c] != '#') continue;

                GameObject wall = CreateBlock($"Wall_{r}_{c}", root, wallMaterial);
                wall.transform.localPosition = CellCenter(r, c, rows.Length) + Vector3.up * (wallHeight / 2f);
                wall.transform.localScale = new Vector3(cellSize, wallHeight, cellSize);
            }
        }
    }

    void SpawnActors()
    {
        string[] rows = Rows();
        bool playerPlaced = false;

        for (int r = 0; r < rows.Length; r++)
        {
            for (int c = 0; c < rows[r].Length; c++)
            {
                Vector3 position = transform.TransformPoint(CellCenter(r, c, rows.Length));

                char symbol = rows[r][c];
                if (symbol == 'P')
                {
                    if (player != null && !playerPlaced)
                    {
                        player.Teleport(position + Vector3.up * 0.05f, transform.rotation);
                        playerPlaced = true;
                    }
                    continue;
                }

                GameObject prefab = PrefabFor(symbol);
                if (prefab != null) Instantiate(prefab, position, transform.rotation);
            }
        }
    }

    GameObject PrefabFor(char symbol)
    {
        foreach (MazeSpawn spawn in spawns)
        {
            if (!string.IsNullOrEmpty(spawn.symbol) && spawn.symbol[0] == symbol) return spawn.prefab;
        }
        return null;
    }

    string[] Rows()
    {
        List<string> rows = new List<string>();
        foreach (string line in layout.Replace("\r", "").Split('\n'))
        {
            string trimmed = line.TrimEnd();
            if (trimmed.Length > 0) rows.Add(trimmed);
        }
        return rows.ToArray();
    }

    Vector3 CellCenter(int row, int col, int rowCount)
    {
        return new Vector3((col + 0.5f) * cellSize, 0f, (rowCount - 1 - row + 0.5f) * cellSize);
    }

    static GameObject CreateBlock(string name, Transform parent, Material material)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        if (material != null) block.GetComponent<MeshRenderer>().sharedMaterial = material;
        return block;
    }
}

[System.Serializable]
public class MazeSpawn
{
    public string symbol;
    public GameObject prefab;
}
