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

    [Header("Ikon kategori di atas sampah")]
    [Tooltip("Tinggi ikon dari lantai, dalam satuan kotak.")]
    [SerializeField] private float trashIconHeight = 0.9f;

    [Tooltip("Lebar ikon, dalam satuan kotak.")]
    [SerializeField] private float trashIconSize = 0.4f;

    private static Sprite fallbackIcon;

    public GridModel Model { get; private set; }
    public WasteRuleSet Rules => rules;
    public LevelData Level => level;   // level yang sedang dimuat
    public GameObject PlayerObject { get; private set; }
    public Dictionary<Vector2Int, GameObject> TrashObjects { get; } =
        new Dictionary<Vector2Int, GameObject>();

    // Objek tong per kotak. Dipakai BinView untuk mengetahui kotak mana miliknya.
    public Dictionary<Vector2Int, GameObject> BinObjects { get; } =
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
        BinObjects.Clear();

        boardRoot = new GameObject("Board").transform;
        boardRoot.SetParent(transform, false);

        // 1) Otak dibuat dulu...
        Model = new GridModel(level);

        // Kotak milik objek besar dikumpulkan dulu, baru dimunculkan per kelompok
        // setelah seluruh papan dibaca. Satu kotak saja belum cukup untuk tahu
        // seberapa besar mejanya.
        var multiCells = new List<Vector2Int>();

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
                        // Lantai di bawah penghalang murni tampilan: bagi otak, kotak ini
                        // tetap tembok. Tembok '#' tanpa data penghalang juga diberi lantai.
                        if (cell.Obstacle == null || cell.Obstacle.floorBelow)
                            SpawnFloor(p);

                        if (cell.Obstacle != null && cell.Obstacle.multiCell)
                            multiCells.Add(p);
                        else
                            SpawnObstacle(p, cell.Obstacle);
                        break;

                    case TileType.Bin:
                        SpawnFloor(p);
                        BinObjects[p] = SpawnBin(p, cell.BinCategory, cell.BinFacing);
                        break;

                        // TileType.Void: sengaja tidak dibuat apa-apa.
                }
            }
        }

        SpawnMultiCellObstacles(multiCells);

        foreach (var pair in Model.Trash)
        {
            GameObject trash = SpawnTrash(pair.Key, pair.Value);
            TrashObjects[pair.Key] = trash;

            if (level.showCategoryIcons)
                SpawnCategoryIcon(trash, pair.Key, pair.Value);
        }

        PlayerObject = Spawn(playerPrefab, PrimitiveType.Capsule, Model.PlayerStart,
                             0.5f, Vector3.one * 0.5f, new Color(0.3f, 0.5f, 0.9f), "Player");

        // Dekorasi khusus level ini. Ikut masuk Board, jadi ikut terhapus saat ganti level.
        if (level.environmentPrefab != null)
        {
            GameObject env = Instantiate(level.environmentPrefab, boardRoot);
            env.transform.localPosition = Vector3.zero;
            env.name = "Environment";
        }

        // Dekorasi yang ditata langsung di Scene: nyalakan milik level ini, matikan sisanya.
        SyncSceneEnvironments();
    }

    // ---------------- Dekorasi yang ditata di Scene ----------------
    //
    // Dekorasi di Scene TIDAK dihapus saat ganti level, karena bukan bagian Board.
    // Jadi caranya bukan menghapus, tapi menyalakan dan mematikan. Ibaratnya lampu
    // panggung: semua set sudah berdiri, yang disorot hanya set adegan yang sedang main.
    public void SyncSceneEnvironments()
    {
        LevelEnvironment[] envs = FindObjectsByType<LevelEnvironment>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        bool sceneEnvFound = false;

        foreach (LevelEnvironment env in envs)
        {
            if (env.level == null)
            {
                Debug.LogWarning($"LevelLoader: dekorasi '{env.name}' belum diisi kolom Level-nya, " +
                                 "jadi dibiarkan apa adanya.", env);
                continue;
            }

            bool on = env.level == level;
            if (on) sceneEnvFound = true;
            if (env.gameObject.activeSelf != on) env.gameObject.SetActive(on);
        }

        // Dua sumber dekorasi untuk level yang sama hampir pasti tidak disengaja:
        // hasilnya dua set dekorasi bertumpuk di tempat yang sama.
        if (sceneEnvFound && level != null && level.environmentPrefab != null)
            Debug.LogWarning($"LevelLoader: level '{level.name}' punya dekorasi di Scene DAN " +
                             "Environment Prefab di LevelData. Keduanya akan muncul bertumpuk. " +
                             "Pakai salah satu saja.", this);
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

        GameObject go = Spawn(prefab, shape, p, lift, scale, item.fallbackColor, item.displayName);

        // Greybox sudah diangkat sendiri di atas. Model asli diangkat menurut datanya,
        // karena pivot-nya sengaja dibiarkan di tengah supaya pas saat dipegang.
        if (prefab != null)
            go.transform.position += Vector3.up * item.floorLift * cellSize;

        return go;
    }

    // ---------------- Ikon kategori ----------------
    //
    // Warnanya diambil dari ATURAN WILAYAH, bukan dari data sampahnya. Jadi botol yang
    // sama bisa berikon kuning di paket Indonesia dan berwarna lain di paket Taiwan,
    // sama seperti cara PlayerController menilai benar atau salah.
    private void SpawnCategoryIcon(GameObject trash, Vector2Int p, WasteItemData item)
    {
        if (rules == null) return;   // tanpa aturan wilayah, kategorinya tidak diketahui

        WasteCategoryData cat = rules.CategoryOf(item);
        if (cat == null)
        {
            Debug.LogWarning($"LevelLoader: '{item.displayName}' tidak punya kategori di aturan " +
                             $"'{rules.regionName}', jadi tidak diberi ikon.", trash);
            return;
        }

        // Urutan: gambar bendanya -> simbol kategorinya -> lingkaran polos.
        Sprite sprite = item.icon != null ? item.icon
                      : cat.icon != null ? cat.icon
                      : FallbackIcon();

        var go = new GameObject($"Ikon {cat.displayName} ({p.x},{p.y})");
        go.transform.SetParent(boardRoot, false);
        go.transform.position = GridToWorld(p) + Vector3.up * trashIconHeight * cellSize;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = cat.color;

        // Diskala supaya sisi terpanjang gambar = trashIconSize, berapa pun resolusinya.
        Vector3 size = sprite.bounds.size;
        float longest = Mathf.Max(size.x, size.y);
        if (longest > 0f) go.transform.localScale = Vector3.one * (trashIconSize * cellSize / longest);

        var icon = go.AddComponent<WorldIcon>();
        icon.showWhileActive = trash;
    }

    // Lingkaran putih yang dibuat lewat kode, supaya ikon tetap tampil
    // walaupun belum ada gambar ikon sama sekali.
    private static Sprite FallbackIcon()
    {
        if (fallbackIcon != null) return fallbackIcon;

        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float r = n * 0.5f;

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01(r - 1f - d);   // tepi dihaluskan satu piksel
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();

        fallbackIcon = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return fallbackIcon;
    }

    // Model tong diambil dari KATEGORINYA dulu, supaya tong Organik dan B3 bisa
    // berbeda bentuk. Kalau kategori tidak punya model, baru dipakai prefab tong umum,
    // dan kalau itu pun kosong, greybox berwarna kategori.
    private GameObject SpawnBin(Vector2Int p, WasteCategoryData cat, GridDirection facing)
    {
        GameObject prefab = cat.binPrefab != null ? cat.binPrefab : binPrefab;
        GameObject go = Spawn(prefab, PrimitiveType.Cube, p,
                              0.4f, Vector3.one * 0.8f, cat.color, $"Tong {cat.displayName}");

        // DIGABUNG dengan putaran bawaan prefab, bukan menimpanya. Jadi kalau
        // modelnya perlu diputar dulu supaya tegak (umum pada FBX), putaran itu
        // tetap terjaga, lalu baru dihadapkan ke arah yang diminta.
        go.transform.rotation = facing.ToWorldRotation() * go.transform.rotation;
        return go;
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

        if (obs == null) return;

        int degrees = (int)obs.rotation;

        if (obs.autoFaceFloor)
        {
            degrees = AutoFaceDegrees(p);
        }
        else if (obs.randomYRotation)
        {
            // Putaran kelipatan 90 derajat, dihitung DARI POSISI kotaknya. Jadi hasilnya
            // terlihat acak tapi selalu sama setiap level dimuat ulang. Kalau dipakai
            // Random betulan, papan akan berubah tiap kali undo atau pindah level.
            int step = Mathf.Abs(p.x * 73856093 ^ p.y * 19349663) % 4;
            degrees = step * 90;
        }

        ApplyYRotation(go, degrees);
    }

    // Arah hadap tembok diturunkan dari layout, bukan disimpan terpisah: tembok selalu
    // menghadap ke sisi yang ada lantainya, seperti pigura yang selalu menghadap ke
    // dalam kamar. Kalau lantainya ada di beberapa sisi, sisi yang menghadap kamera
    // didahulukan karena itu yang paling terlihat.
    //
    // Sudutnya: prefab dibuat dengan sisi hias menghadap kamera (-Z) pada 0°, dan
    // Rotation Y positif berputar searah jarum jam dilihat dari atas.
    private int AutoFaceDegrees(Vector2Int p)
    {
        if (IsOpenGround(p + Vector2Int.down)) return 0;     // menghadap kamera
        if (IsOpenGround(p + Vector2Int.left)) return 90;    // menghadap kiri
        if (IsOpenGround(p + Vector2Int.right)) return 270;   // menghadap kanan
        if (IsOpenGround(p + Vector2Int.up)) return 180;   // membelakangi kamera
        return 0;   // sudut: tidak ada lantai di keempat sisi, dibiarkan menghadap kamera
    }

    // Lantai yang "terbuka" = bagian dalam ruangan. Kotak sampah dan posisi pemain
    // juga Floor di otak, jadi ikut terhitung. Tong dihitung karena ia berdiri di lantai.
    private bool IsOpenGround(Vector2Int p)
    {
        TileType t = Model.GetCell(p).Type;
        return t == TileType.Floor || t == TileType.Bin;
    }

    // DIGABUNG dengan putaran bawaan prefab, bukan menimpanya. Dulu putaran acak
    // menimpanya, dan itu merusak model FBX yang butuh rotasi X -90 supaya tegak.
    private static void ApplyYRotation(GameObject go, int degrees)
    {
        if (degrees == 0) return;
        go.transform.rotation = Quaternion.Euler(0f, degrees, 0f) * go.transform.rotation;
    }

    // ---------------- Objek besar (beberapa kotak) ----------------
    //
    // Bagi OTAK, meja 3x2 tetap 6 kotak penghalang biasa: aturan puzzle tidak berubah.
    // Hanya TUBUH yang menggabungkannya menjadi satu model.
    private void SpawnMultiCellObstacles(List<Vector2Int> cells)
    {
        var done = new HashSet<Vector2Int>();

        foreach (Vector2Int start in cells)
        {
            if (done.Contains(start)) continue;

            ObstacleSymbol obs = Model.GetCell(start).Obstacle;
            List<Vector2Int> group = CollectGroup(start, obs, done);

            Vector2Int min = group[0], max = group[0];
            foreach (Vector2Int c in group)
            {
                min = Vector2Int.Min(min, c);
                max = Vector2Int.Max(max, c);
            }

            int w = max.x - min.x + 1;   // lebar, searah sumbu X
            int h = max.y - min.y + 1;   // dalam, searah sumbu Z
            string label = !string.IsNullOrEmpty(obs.displayName) ? obs.displayName : "Objek Besar";

            // Bentuk L atau bolong tidak bisa ditutup rapi oleh satu model persegi.
            // Gagal dengan berisik: tiap kotaknya dimunculkan sebagai kubus magenta,
            // supaya papan tetap bisa dimainkan dan kesalahannya langsung terlihat.
            if (group.Count != w * h)
            {
                Debug.LogError($"LevelLoader: kelompok '{obs.symbol}' ({label}) di level " +
                               $"'{level.name}' tidak berbentuk persegi panjang penuh. " +
                               $"Dimulai dari {TextPosition(start)}. Lengkapi atau pisahkan hurufnya.");

                foreach (Vector2Int c in group)
                    SpawnAt(null, PrimitiveType.Cube, GridToWorld(c), 0.5f, Vector3.one,
                            Color.magenta, $"{label} RUSAK ({c.x},{c.y})");
                continue;
            }

            // Titik tengah kelompok = tengah-tengah kotak pojok kiri-bawah dan kanan-atas.
            Vector3 center = (GridToWorld(min) + GridToWorld(max)) * 0.5f;

            // Kalau prefab kosong, greybox-nya ikut seukuran kelompok, bukan satu kotak.
            GameObject go = SpawnAt(obs.prefab, PrimitiveType.Cube, center, 0.5f,
                                    new Vector3(w - 0.04f, 1f, h - 0.04f), Color.gray,
                                    $"{label} {w}x{h} ({min.x},{min.y})");

            // Hanya model asli yang diputar. Greybox sudah dibuat seukuran kelompok,
            // jadi memutarnya 90° justru membuatnya keluar dari kotak-kotaknya.
            if (obs.prefab != null) ApplyYRotation(go, (int)obs.rotation);
        }
    }

    // Menelusuri kotak bersebelahan (atas, bawah, kiri, kanan) yang memakai huruf sama.
    // Dibandingkan per ObstacleSymbol, jadi dua huruf berbeda tidak akan tergabung
    // walaupun modelnya sama.
    private List<Vector2Int> CollectGroup(Vector2Int start, ObstacleSymbol obs, HashSet<Vector2Int> done)
    {
        var group = new List<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        done.Add(start);

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (queue.Count > 0)
        {
            Vector2Int c = queue.Dequeue();
            group.Add(c);

            foreach (Vector2Int d in dirs)
            {
                Vector2Int n = c + d;
                if (done.Contains(n)) continue;

                Cell nc = Model.GetCell(n);
                if (nc.Type != TileType.Wall || nc.Obstacle != obs) continue;

                done.Add(n);
                queue.Enqueue(n);
            }
        }
        return group;
    }

    // Posisi grid diterjemahkan ke cara manusia membaca teks layout,
    // karena di teks, baris pertama ada di ATAS sedangkan y = 0 ada di bawah.
    private string TextPosition(Vector2Int p) =>
        $"baris ke-{Model.Height - p.y} dari atas, kolom ke-{p.x + 1}";

    private void SpawnFloor(Vector2Int p)
    {
        Spawn(floorPrefab, PrimitiveType.Cube, p,
              -0.05f, new Vector3(0.95f, 0.1f, 0.95f), new Color(0.85f, 0.85f, 0.8f), "Floor");
    }

    private GameObject Spawn(GameObject prefab, PrimitiveType fallback, Vector2Int p,
                             float greyboxHeight, Vector3 greyboxScale, Color greyboxColor,
                             string label)
    {
        return SpawnAt(prefab, fallback, GridToWorld(p), greyboxHeight, greyboxScale,
                       greyboxColor, $"{label} ({p.x},{p.y})");
    }

    // Versi yang menerima posisi dunia langsung. Dipakai objek besar, yang
    // titiknya ada di tengah beberapa kotak, bukan di tengah satu kotak.
    private GameObject SpawnAt(GameObject prefab, PrimitiveType fallback, Vector3 pos,
                               float greyboxHeight, Vector3 greyboxScale, Color greyboxColor,
                               string objectName)
    {
        GameObject go;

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
        go.name = objectName;
        return go;
    }
}