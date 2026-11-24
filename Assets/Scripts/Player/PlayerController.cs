using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Penghubung antara input, otak (GridModel), dan tubuh (objek 3D).
// Alurnya selalu: HITUNG DULU semuanya, BARU animasikan.
public class PlayerController : MonoBehaviour
{
    [SerializeField] private LevelLoader loader;
    [SerializeField] private SwipeInput input;

    [Header("Gerakan")]
    [Tooltip("Berapa kotak yang dilewati per detik.")]
    [SerializeField] private float speed = 6f;

    [Header("Aturan")]
    [Tooltip("Kalau dicentang, karakter berhenti tepat di kotak sampah yang diambil.")]
    [SerializeField] private bool stopOnPickup = false;

    // Arah hadap AWAL diatur per level, di aset LevelData, bukan di sini.
    // Satu hal diatur di satu tempat saja.
    [Header("Putaran")]
    [Tooltip("Derajat per detik. 0 = langsung menghadap tanpa animasi berputar. " +
             "Kalau diisi, putaran berjalan BERSAMAAN dengan luncuran, bukan sebelumnya.")]
    [SerializeField] private float turnSpeed = 0f;

    // Siaran untuk pihak lain (GameSession).
    public event Action OnBeforeAction;     // SEBELUM keadaan berubah -> waktunya memotret
    public event Action OnActionResolved;   // SETELAH langkah tuntas -> waktunya cek menang
    public event Action<bool, WasteItemData, string> OnBinResult;  // benar?, bendanya, fakta
    public event Action OnStateRestored;     // keadaan dipaksa mundur: undo atau reset

    public Vector2Int Position { get; private set; }
    public WasteItemData HeldTrash { get; private set; }   // null = tangan kosong
    public Vector2Int Facing { get; private set; }
    // Dibuat tahan null: sebelum Init() dipanggil, papan belum ada. Tanpa pengaman
    // ini, tampilan yang membacanya setiap frame akan membanjiri Console dan
    // menenggelamkan pesan error yang sebenarnya.
    public int RemainingTrash => Model != null ? Model.Trash.Count : 0;
    public bool IsMoving => isMoving;
    public bool InputLocked { get; set; }

    // Kotak yang menghentikan langkah yang sedang berjalan. Tampilan tong membacanya
    // untuk tahu apakah dirinya yang dituju, tanpa PlayerController perlu tahu
    // tong mana pun ada. null = tidak ada langkah yang sedang berjalan.
    public Vector2Int? TargetCell { get; private set; }

    private bool isMoving;
    private bool subscribed;
    private bool initialized;
    private Transform player;
    private GridModel Model => loader != null ? loader.Model : null;

    // Dipanggil LevelFlow SETELAH papan selesai dibangun, termasuk setiap kali
    // pindah level. Dulu isinya ada di Start dan mengandalkan urutan Awake-Start,
    // dan itu patah begitu papan dibangun ulang di tengah permainan.
    public void Init()
    {
        if (loader == null) loader = FindFirstObjectByType<LevelLoader>();
        if (input == null) input = FindFirstObjectByType<SwipeInput>();

        if (loader == null || input == null)
        {
            Debug.LogError("PlayerController: LevelLoader atau SwipeInput tidak ditemukan.");
            enabled = false;
            return;
        }

        if (loader.Model == null || loader.PlayerObject == null)
        {
            Debug.LogError("PlayerController: papan belum dibangun saat Init dipanggil.");
            enabled = false;
            return;
        }

        player = loader.PlayerObject.transform;
        Position = Model.PlayerStart;

        // Diambil dari level yang sedang dimuat, jadi tiap level bisa berbeda.
        GridDirection start = loader.Level != null ? loader.Level.startFacing : GridDirection.Down;
        Facing = start.ToVector();
        player.rotation = FacingRotation(Facing);

        HeldTrash = null;
        isMoving = false;
        InputLocked = false;
        TargetCell = null;

        // Berlangganan sekali saja, walau Init dipanggil tiap pindah level.
        if (!subscribed)
        {
            input.OnDirection += HandleDirection;
            subscribed = true;
        }

        initialized = true;
    }

    private void Start()
    {
        // Semua Awake sudah jalan saat Start dimulai, jadi kalau sampai di sini
        // belum ada yang memanggil Init, berarti LevelFlow memang belum terpasang.
        if (!initialized)
            Debug.LogError("PlayerController: Init() belum pernah dipanggil. " +
                           "Tambahkan komponen LevelFlow ke Scene dan isi kolomnya.");
    }

    private void OnDestroy()
    {
        if (input != null) input.OnDirection -= HandleDirection;
    }

    // ---------------- Gerakan ----------------

    private void HandleDirection(Vector2Int dir)
    {
        if (isMoving || InputLocked) return;

        // --- TAHAP HITUNG ---
        var path = new List<Vector2Int>();
        Vector2Int current = Position;
        Vector2Int next = current + dir;

        while (Model.IsWalkable(next))
        {
            current = next;
            path.Add(current);

            if (stopOnPickup && HeldTrash == null && Model.HasTrash(current))
                break;

            next = current + dir;
        }

        Vector2Int blocker = current + dir;
        bool willDispose = Model.GetCell(blocker).Type == TileType.Bin && HeldTrash != null;

        // Tidak ada yang berubah sama sekali: jangan catat langkah, jangan buang jatah undo.
        if (path.Count == 0 && !willDispose) return;

        TargetCell = blocker;

        OnBeforeAction?.Invoke();   // potret keadaan SEBELUM apa pun berubah

        // Hadap diubah SETELAH memotret, supaya undo bisa mengembalikan hadap yang lama.
        Facing = dir;
        if (turnSpeed <= 0f) player.rotation = FacingRotation(dir);

        if (path.Count == 0)        // menempel tong, membuang tanpa bergerak
        {
            CheckBin(blocker);
            OnActionResolved?.Invoke();
            return;
        }

        // --- TAHAP TAMPILKAN ---
        StartCoroutine(MoveRoutine(path, blocker));
    }

    private IEnumerator MoveRoutine(List<Vector2Int> path, Vector2Int blocker)
    {
        isMoving = true;
        float durationPerCell = 1f / speed;
        Quaternion targetRot = FacingRotation(Facing);

        try
        {
            foreach (Vector2Int cell in path)
            {
                Vector3 from = player.position;
                Vector3 to = loader.GridToWorld(cell);
                to.y = from.y;

                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / durationPerCell;
                    player.position = Vector3.Lerp(from, to, Mathf.Min(t, 1f));

                    // Berputar sambil meluncur, bukan sebelum meluncur.
                    if (turnSpeed > 0f)
                        player.rotation = Quaternion.RotateTowards(
                            player.rotation, targetRot, turnSpeed * Time.deltaTime);

                    yield return null;
                }

                Position = cell;
                TryPickup(cell);
            }
        }
        finally
        {
            isMoving = false;   // dijamin jalan, walau coroutine dihentikan di tengah
        }

        CheckBin(blocker);
        OnActionResolved?.Invoke();
    }

    private void TryPickup(Vector2Int cell)
    {
        if (HeldTrash != null) return;
        if (!Model.HasTrash(cell)) return;

        HeldTrash = Model.GetTrash(cell);
        Model.RemoveTrash(cell);

        // DISEMBUNYIKAN, bukan dihancurkan, supaya bisa dimunculkan lagi saat undo.
        if (loader.TrashObjects.TryGetValue(cell, out GameObject go))
            go.SetActive(false);
    }

    private void CheckBin(Vector2Int binPos)
    {
        Cell cell = Model.GetCell(binPos);
        if (cell.Type != TileType.Bin) return;
        if (HeldTrash == null) return;

        WasteRuleSet rules = loader.Rules;
        if (rules == null)
        {
            Debug.LogWarning("PlayerController: Aturan Wilayah kosong, tidak bisa menilai benar/salah.");
            return;
        }

        // Benar atau salah ditentukan oleh ATURAN WILAYAH, bukan oleh data sampahnya.
        WasteCategoryData shouldBe = rules.CategoryOf(HeldTrash);
        bool correct = shouldBe != null && shouldBe == cell.BinCategory;

        WasteItemData item = HeldTrash;          // disimpan dulu untuk dikirim lewat event
        string note = rules.NoteFor(item);

        if (correct) HeldTrash = null;           // salah = sampah ditolak, tetap di tangan

        OnBinResult?.Invoke(correct, item, note);
    }

    // ---------------- Untuk sistem undo ----------------

    public GameSnapshot Capture()
    {
        return new GameSnapshot
        {
            PlayerPos = Position,
            Facing = this.Facing,
            Held = HeldTrash,
            Trash = Model.CopyTrash()   // fotokopi, bukan alamat
        };
    }

    public void ApplySnapshot(GameSnapshot snap)
    {
        StopAllCoroutines();   // batalkan animasi yang mungkin sedang berjalan
        isMoving = false;

        Position = snap.PlayerPos;
        HeldTrash = snap.Held;

        // Bukan bagian foto: ini nilai sesaat milik langkah yang sedang berjalan,
        // jadi cukup dikosongkan, sama seperti isMoving.
        TargetCell = null;
        Facing = snap.Facing;
        Model.RestoreTrash(snap.Trash);

        // Samakan tubuh dengan otak.
        foreach (var pair in loader.TrashObjects)
            pair.Value.SetActive(Model.HasTrash(pair.Key));

        Vector3 pos = loader.GridToWorld(snap.PlayerPos);
        pos.y = player.position.y;
        player.position = pos;   // undo berpindah seketika, tanpa animasi
        player.rotation = FacingRotation(Facing);

        // Beritahu tubuh bahwa keadaan baru saja dipaksa mundur, supaya animasi
        // momen yang masih diputar atau masih mengantre bisa dibatalkan.
        OnStateRestored?.Invoke();
    }

    // Arah grid (x, y) menjadi arah dunia (x, 0, z), lalu menjadi rotasi.
    // LookRotation mengarahkan sumbu +Z (forward) objek ke arah itu, jadi
    // prefab-nya harus dibuat menghadap +Z agar hasilnya benar.
    private static Quaternion FacingRotation(Vector2Int dir)
    {
        if (dir == Vector2Int.zero) return Quaternion.identity;
        return Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y), Vector3.up);
    }
}