using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Pengatur urutan level, dan sekaligus pengatur URUTAN PENYIAPAN.
//
// Inilah pola yang dulu saya sebut "inisialisasi eksplisit". Dulu urutan penyiapan
// bergantung pada Awake berjalan sebelum Start, dan itu cukup selama papan hanya
// dibangun sekali saat game mulai. Begitu papan dibangun ulang di tengah permainan,
// trik itu patah. Sekarang urutannya tertulis jelas dan bisa dibaca dari atas ke bawah.
public class LevelFlow : MonoBehaviour
{
    [SerializeField] private LevelPack pack;

    [Tooltip("Boleh dikosongkan: dicari sendiri di Scene.")]
    [SerializeField] private LevelLoader loader;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private GameSession session;

    [Header("Pindah level")]
    [Tooltip("Jeda setelah menang sebelum level berikutnya dimuat, supaya animasi " +
             "dan kartu fakta sempat terbaca.")]
    [SerializeField] private float advanceDelay = 1.5f;

    [SerializeField] private bool showDebugUI = true;

    [Header("Uji coba (hanya di Editor)")]
    [Tooltip("Mulai dari level yang sedang ditampilkan pratinjau LevelLoader, bukan dari " +
             "level pertama paket. Jadi yang terlihat di Scene, itulah yang dimainkan. " +
             "Untuk menguji alur penuh dari awal, isi kolom Level di LevelLoader dengan " +
             "level pertama, atau matikan centang ini. Di build selalu mulai dari level 1.")]
    [SerializeField] private bool startFromPreviewLevel = true;

    public int Index { get; private set; }
    public LevelData Current => pack != null ? pack.At(Index) : null;

    private Coroutine advanceRoutine;

    // Awake, bukan Start: seluruh penyiapan harus selesai sebelum Start komponen
    // lain berjalan, supaya mereka menemukan papan dalam keadaan siap.
    private void Awake()
    {
        if (loader == null) loader = FindFirstObjectByType<LevelLoader>();
        if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
        if (session == null) session = FindFirstObjectByType<GameSession>();

        if (pack == null || loader == null || playerController == null || session == null)
        {
            Debug.LogError("LevelFlow: Pack, LevelLoader, PlayerController, atau GameSession " +
                           "belum terisi. Isi kolom Pack di Inspector.");
            enabled = false;
            return;
        }

        // Dua LevelLoader dalam satu Scene = pratinjau yang kamu lihat bisa jadi
        // milik LevelLoader yang BUKAN dipakai LevelFlow. Sering terjadi setelah
        // menyalin Scene atau menaruh LevelLoader baru tanpa menghapus yang lama.
        LevelLoader[] loaders = FindObjectsByType<LevelLoader>(FindObjectsSortMode.None);
        if (loaders.Length > 1)
            Debug.LogError($"LevelFlow: ada {loaders.Length} LevelLoader di Scene. Yang dipakai " +
                           $"adalah '{loader.name}' (level: {(loader.Level != null ? loader.Level.name : "kosong")}). " +
                           "Hapus yang lain supaya pratinjau dan permainan sama.", loader);

        if (pack.Count == 0)
        {
            Debug.LogError($"LevelFlow: paket '{pack.packName}' belum berisi level satu pun.");
            enabled = false;
            return;
        }

        session.OnWon += HandleWon;
        LoadLevel(StartIndex());
    }

    // Dulu selalu 0, padahal pratinjau Scene menggambar level yang ada di kolom
    // LevelLoader. Akibatnya yang terlihat dan yang dimainkan bisa berbeda.
    //
    // SETIAP jalur melaporkan keputusannya. Versi sebelumnya diam saja saat centang
    // mati atau kolom Level kosong, sehingga yang terlihat hanya "memuat level 1"
    // tanpa petunjuk kenapa.
    private int StartIndex()
    {
#if UNITY_EDITOR
        if (!startFromPreviewLevel)
        {
            Debug.Log("LevelFlow: Start From Preview Level MATI, jadi mulai dari level 1.", this);
            return 0;
        }

        if (loader.Level == null)
        {
            Debug.LogWarning($"LevelFlow: kolom Level di LevelLoader '{loader.name}' kosong, " +
                             "jadi mulai dari level 1.", loader);
            return 0;
        }

        int i = pack.levels.IndexOf(loader.Level);
        if (i >= 0)
        {
            Debug.Log($"LevelFlow: mulai dari level pratinjau '{loader.Level.name}' " +
                      $"(LevelLoader '{loader.name}'), urutan ke-{i + 1} di paket '{pack.packName}'.", loader);
            return i;
        }

        // Gagal dengan berisik: level yang tidak ada di paket tidak punya
        // "level berikutnya", jadi Next dan menang tidak akan masuk akal.
        Debug.LogWarning($"LevelFlow: level '{loader.Level.name}' di LevelLoader '{loader.name}' " +
                         $"tidak ada di paket '{pack.packName}', jadi mulai dari level 1. " +
                         "Tambahkan level itu ke daftar Levels di paketnya.", loader);
#endif
        return 0;
    }

    private void OnDestroy()
    {
        if (session != null) session.OnWon -= HandleWon;
    }

    // ---------------- Urutan penyiapan ----------------

    public void LoadLevel(int i)
    {
        if (pack == null || pack.Count == 0) return;

        CancelAdvance();
        Index = Mathf.Clamp(i, 0, pack.Count - 1);

        LevelData level = pack.At(Index);
        if (level == null)
        {
            Debug.LogError($"LevelFlow: level nomor {Index} di paket ini kosong.");
            return;
        }

        // Urutannya WAJIB begini, dan inilah inti dari seluruh refactor ini:
        // 1) papan dibangun, 2) otak menyesuaikan diri ke papan baru,
        // 3) pencatat sesi mengambil foto awal dari keadaan yang sudah siap.
        loader.Load(level, pack.rules);
        playerController.Init();
        session.Init();

        Debug.Log($"LevelFlow: memuat level {Index + 1} dari {pack.Count} — {level.levelName}");
    }

    public void Next() => LoadLevel(Index + 1);
    public void Previous() => LoadLevel(Index - 1);
    public void Reload() => LoadLevel(Index);

    // ---------------- Menang ----------------

    private void HandleWon()
    {
        CancelAdvance();

        if (Index + 1 >= pack.Count)
        {
            Debug.Log($"LevelFlow: level terakhir selesai. Paket '{pack.packName}' tuntas.");
            return;
        }

        advanceRoutine = StartCoroutine(AdvanceRoutine());
    }

    private IEnumerator AdvanceRoutine()
    {
        yield return new WaitForSeconds(advanceDelay);
        advanceRoutine = null;
        Next();
    }

    private void CancelAdvance()
    {
        if (advanceRoutine == null) return;
        StopCoroutine(advanceRoutine);
        advanceRoutine = null;
    }

    // ---------------- Kontrol & tampilan sementara ----------------

    private void Update()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;

        if (k.nKey.wasPressedThisFrame) Next();
        if (k.pKey.wasPressedThisFrame) Previous();
    }

    // SEMENTARA: diganti UI asli nanti. Sengaja ditaruh di baris bawah supaya
    // tidak bertumpuk dengan tampilan sementara milik GameSession.
    private void OnGUI()
    {
        if (!showDebugUI || pack == null || pack.Count == 0) return;

        LevelData level = Current;
        string nama = level != null ? level.levelName : "-";

        GUI.Label(new Rect(10, 230, 600, 20),
            $"Level {Index + 1} / {pack.Count}   —   {nama}");

        if (GUI.Button(new Rect(10, 252, 110, 30), "< Prev (P)")) Previous();
        if (GUI.Button(new Rect(130, 252, 110, 30), "Next (N) >")) Next();
        if (GUI.Button(new Rect(250, 252, 110, 30), "Muat ulang")) Reload();
    }
}