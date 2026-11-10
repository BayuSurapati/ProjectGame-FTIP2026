using System.Collections.Generic;
using UnityEngine;

// "TUBUH" papan: membaca LevelData, membuat GridModel,
// lalu membangun tampilan 3D berdasarkan isi GridModel.
// partial: pratinjau Scene view ada di file terpisah, LevelLoaderPreview.cs
public partial class LevelLoader : MonoBehaviour
{
    [SerializeField] private LevelData level;

    [Tooltip("Aturan wilayah yang dipakai level ini: Indonesia, Taiwan, dst.")]
    [SerializeField] private WasteRuleSet rules;

    [SerializeField] private float cellSize = 1f;

    [Header("Prefab umum (boleh dikosongkan saat greybox)")]
    [Tooltip("Pivot prefab sebaiknya di dasar objek (bagian bawah menyentuh lantai).")]
    [SerializeField] private GameObject floorPrefab;
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject binPrefab;
    [SerializeField] private GameObject trashPrefab;
    [SerializeField] private GameObject playerPrefab;

    public GridModel Model { get; private set; }
    public WasteRuleSet Rules => rules;
    public LevelData Level => level;   // level yang sedang dimuat
    public GameObject PlayerObject { get; private set; }
    public Dictionary<Vector2Int, GameObject> TrashObjects { get; } =
        new Dictionary<Vector2Int, GameObject>();

    private Transform boardRoot;

    // TIDAK ada Awake yang membangun sendiri. LevelFlow yang memanggil Load(),
    // supaya urutan penyiapan jelas dan papan bisa dibangun ulang saat pindah level.
    // Inilah pengganti trik urutan Awake-Start yang dulu kita pakai.
    public void Load(LevelData newLevel, WasteRuleSet newRules)
    {
        level = newLevel;
        rules = newRules;
        Build();
    }

    public void Build()
    {
        if (level == null)
        {
            Debug.LogError("LevelLoader: LevelData belum diisi di Inspector.");
            return;
        }

        if (rules == null)
            Debug.LogWarning("LevelLoader: Aturan Wilayah belum diisi. " +
                             "Pengecekan benar/salah tidak akan bekerja.");

        // DestroyImmediate supaya papan lama benar-benar hilang sebelum yang baru
        // dibangun. Destroy biasa menundanya sampai akhir frame, dan saat pindah
        // level itu membuat dua papan sempat ada bersamaan.
        if (boardRoot != null) DestroyImmediate(boardRoot.gameObject);
        TrashObjects.Clear();

        boardRoot = new GameObject("Board").transform;
        boardRoot.SetParent(transform, false);

        // 1) Otak dibuat dulu...
        Model = new GridModel(level);

        // 2) ...lalu tubuh dibangun berdasarkan isi otak.
        for (int x = 0; x < Model.Width; x++)
        {
            for (int y = 0; y < Model.Height; y++)
            {
                var p = new Vector2Int(x, y);
                Cell cell = Model.GetCell(p);

                switch (cell.Type)
                {
                    case TileType.Floor:
                        SpawnFloor(p);
                        break;

                    case TileType.Wall:
                        SpawnObstacle(p, cell.Obstacle);
                        break;

                    case TileType.Bin:
                        SpawnFloor(p);
                        Spawn(binPrefab, PrimitiveType.Cube, p,
                              0.4f, Vector3.one * 0.8f, cell.BinCategory.color,
                              $"Tong {cell.BinCategory.displayName}");
                        break;

                        // TileType.Void: sengaja tidak dibuat apa-apa.
                }
            }
        }

        foreach (var pair in Model.Trash)
            TrashObjects[pair.Key] = SpawnTrash(pair.Key, pair.Value);

        PlayerObject = Spawn(playerPrefab, PrimitiveType.Capsule, Model.PlayerStart,
                             0.5f, Vector3.one * 0.5f, new Color(0.3f, 0.5f, 0.9f), "Player");

        // Dekorasi khusus level ini. Ikut masuk Board, jadi ikut terhapus saat ganti level.
        if (level.environmentPrefab != null)
        {
            GameObject env = Instantiate(level.environmentPrefab, boardRoot);
            env.transform.localPosition = Vector3.zero;
            env.name = "Environment";
        }
    }

    // Mengubah koordinat grid (x, y) menjadi posisi dunia 3D (x, 0, z).
    public Vector3 GridToWorld(Vector2Int p) => CellToWorld(p, Model);

    // Dipisah supaya pratinjau di Scene bisa memakai model sementara,
    // saat Model yang asli belum ada karena Play belum ditekan.
    private Vector3 CellToWorld(Vector2Int p, GridModel m)
    {
        var center = new Vector3((m.Width - 1) * 0.5f, 0f, (m.Height - 1) * 0.5f);
        return transform.position + (new Vector3(p.x, 0f, p.y) - center) * cellSize;
    }

    // ---------------- Helper pembuat objek ----------------

    // Tiap jenis sampah dapat bentuk greybox sendiri, supaya keenamnya bisa dibedakan
    // tanpa membocorkan kategorinya. Angka tinggi disesuaikan agar benda tidak
    // melayang atau tenggelam: kapsul dan tabung bawaan Unity tingginya 2 unit.
    private GameObject SpawnTrash(Vector2Int p, WasteItemData item)
    {
        // Prefab milik jenis sampah itu lebih diutamakan daripada prefab umum.
        GameObject prefab = item.prefab != null ? item.prefab : trashPrefab;

        PrimitiveType shape;
        Vector3 scale;
        float lift;

        switch (item.greyboxShape)
        {
            case GreyboxShape.Cube:
                shape = PrimitiveType.Cube;
                scale = new Vector3(0.4f, 0.4f, 0.4f);
                lift = 0.2f;
                break;

            case GreyboxShape.Capsule:
                shape = PrimitiveType.Capsule;
                scale = new Vector3(0.3f, 0.22f, 0.3f);
                lift = 0.22f;
                break;

            case GreyboxShape.Cylinder:
                shape = PrimitiveType.Cylinder;
                scale = new Vector3(0.36f, 0.16f, 0.36f);
                lift = 0.16f;
                break;

            default:
                shape = PrimitiveType.Sphere;
                scale = new Vector3(0.4f, 0.4f, 0.4f);
                lift = 0.2f;
                break;
        }

        return Spawn(prefab, shape, p, lift, scale, item.fallbackColor, item.displayName);
    }

    // Penghalang bisa bervariasi modelnya, ditentukan huruf di layout lewat ObstacleSet.
    // Kalau tidak ada yang cocok, jatuh kembali ke prefab tembok umum.
    private void SpawnObstacle(Vector2Int p, ObstacleSymbol obs)
    {
        GameObject prefab = (obs != null && obs.prefab != null) ? obs.prefab : wallPrefab;
        string label = (obs != null && !string.IsNullOrEmpty(obs.displayName))
            ? obs.displayName
            : "Wall";

        GameObject go = Spawn(prefab, PrimitiveType.Cube, p,
                              0.5f, Vector3.one, Color.gray, label);

        if (obs == null || !obs.randomYRotation) return;

        // Putaran kelipatan 90 derajat, dihitung DARI POSISI kotaknya. Jadi hasilnya
        // terlihat acak tapi selalu sama setiap level dimuat ulang. Kalau dipakai
        // Random betulan, papan akan berubah tiap kali undo atau pindah level.
        int step = Mathf.Abs(p.x * 73856093 ^ p.y * 19349663) % 4;
        go.transform.rotation = Quaternion.Euler(0f, step * 90f, 0f);
    }

    private void SpawnFloor(Vector2Int p)
    {
        Spawn(floorPrefab, PrimitiveType.Cube, p,
              -0.05f, new Vector3(0.95f, 0.1f, 0.95f), new Color(0.85f, 0.85f, 0.8f), "Floor");
    }

    private GameObject Spawn(GameObject prefab, PrimitiveType fallback, Vector2Int p,
                             float greyboxHeight, Vector3 greyboxScale, Color greyboxColor,
                             string label)
    {
        GameObject go;
        Vector3 pos = GridToWorld(p);

        if (prefab != null)
        {
            go = Instantiate(prefab, boardRoot);
        }
        else
        {
            go = GameObject.CreatePrimitive(fallback);
            go.transform.SetParent(boardRoot, false);
            go.transform.localScale = greyboxScale * cellSize;
            go.GetComponent<Renderer>().material.color = greyboxColor;
            Destroy(go.GetComponent<Collider>()); // kita tidak memakai fisika
            pos += Vector3.up * greyboxHeight * cellSize;
        }

        go.transform.position = pos;
        go.name = $"{label} ({p.x},{p.y})";
        return go;
    }
}