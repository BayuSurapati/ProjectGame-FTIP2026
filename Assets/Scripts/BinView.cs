using System.Collections.Generic;
using UnityEngine;

// "TUBUH" satu tong sampah: bersiap saat didekati, membuka saat benar,
// menolak saat salah.
//
// Prinsipnya sama dengan PlayerView:
//   KEADAAN (sedang didekati pemain yang membawa sampah) dibaca tiap frame sebagai Bool.
//   MOMEN   (menerima atau menolak) ditangkap lewat event sebagai Trigger.
//
// Reaksi saat didekati sengaja NETRAL, sama untuk tong benar maupun salah.
// Kalau tong yang benar sudah membuka sejak pemain mulai meluncur, animasinya
// membocorkan jawaban sebelum hasilnya keluar.
//
// Satu tong boleh punya BEBERAPA Animator, misalnya satu di tutup dan satu di badan.
// Semuanya menerima perintah yang sama pada frame yang sama.
//
// Tempelkan ke prefab tong, boleh di akar atau di anaknya. Prefab itu harus
// dimunculkan oleh LevelLoader, bukan ditaruh manual di Scene.
public class BinView : MonoBehaviour
{
    [Tooltip("Boleh dikosongkan: semua Animator di prefab tong ini dicari sendiri, " +
             "termasuk kalau tutup dan badan punya Animator masing-masing.")]
    [SerializeField] private Animator[] animators;

    [Header("Nama parameter di Animator Controller tong")]
    [SerializeField] private string approachingParam = "IsApproaching";
    [SerializeField] private string openParam = "Open";
    [SerializeField] private string rejectParam = "Reject";

    [Tooltip("Opsional. Nama state diam. Kalau diisi, setiap Animator dipaksa kembali " +
             "ke sana saat undo atau reset, supaya tidak tertinggal dalam pose terbuka.")]
    [SerializeField] private string idleStateName = "Idle";

    // Satu Animator beserta daftar parameter yang benar-benar ia punya.
    // Bagian yang berbeda boleh punya parameter berbeda: tutup mungkin butuh
    // IsApproaching, badan mungkin cuma butuh Reject.
    private class Driven
    {
        public Animator anim;
        public HashSet<int> available;
    }

    private readonly List<Driven> driven = new List<Driven>();

    private PlayerController playerController;
    private LevelLoader loader;
    private Vector2Int cell;
    private Transform binRoot;

    private int approachingHash, openHash, rejectHash;
    private bool ready;

    private void Start()
    {
        playerController = FindFirstObjectByType<PlayerController>();
        loader = FindFirstObjectByType<LevelLoader>();

        if (playerController == null || loader == null)
        {
            Debug.LogError($"BinView ({name}): PlayerController atau LevelLoader tidak ditemukan.");
            enabled = false;
            return;
        }

        if (!FindMyCell())
        {
            Debug.LogError($"BinView ({name}): tong ini tidak terdaftar di LevelLoader. " +
                           "BinView harus menempel di prefab tong yang dimunculkan LevelLoader, " +
                           "bukan di objek yang ditaruh manual di Scene.");
            enabled = false;
            return;
        }

        approachingHash = Animator.StringToHash(approachingParam);
        openHash = Animator.StringToHash(openParam);
        rejectHash = Animator.StringToHash(rejectParam);

        // Dicari dari AKAR tong, bukan dari objek tempat BinView menempel.
        // Jadi BinView di tutup pun tetap menemukan Animator di badan, dan sebaliknya.
        if (animators == null || animators.Length == 0)
            animators = binRoot.GetComponentsInChildren<Animator>();

        foreach (Animator a in animators)
        {
            if (a == null) continue;

            if (a.runtimeAnimatorController == null)
            {
                Debug.LogWarning($"BinView ({name}): Animator di '{a.gameObject.name}' belum " +
                                 "punya Controller, jadi dilewati.");
                continue;
            }

            var set = new HashSet<int>();
            foreach (AnimatorControllerParameter p in a.parameters) set.Add(p.nameHash);
            driven.Add(new Driven { anim = a, available = set });

            ReportMissing(a, set);
        }

        if (driven.Count == 0)
        {
            Debug.LogError($"BinView ({name}): tidak ada Animator yang bisa digerakkan di prefab tong ini.");
            enabled = false;
            return;
        }

        playerController.OnBinResult += HandleBinResult;
        playerController.OnStateRestored += HandleStateRestored;
        ready = true;
    }

    private void OnDestroy()
    {
        if (playerController == null) return;
        playerController.OnBinResult -= HandleBinResult;
        playerController.OnStateRestored -= HandleStateRestored;
    }

    // Kotak milik tong ini dicari dari daftar LevelLoader, bukan dihitung dari posisi.
    // IsChildOf juga bernilai benar untuk dirinya sendiri, jadi BinView boleh
    // menempel di akar prefab maupun di anaknya.
    private bool FindMyCell()
    {
        foreach (var pair in loader.BinObjects)
        {
            if (pair.Value != null && transform.IsChildOf(pair.Value.transform))
            {
                cell = pair.Key;
                binRoot = pair.Value.transform;
                return true;
            }
        }
        return false;
    }

    // Dilaporkan SEKALI per Animator, supaya salah ketik nama parameter ketahuan.
    // Ini bukan error: wajar kalau satu bagian memang tidak butuh semua parameter.
    private void ReportMissing(Animator a, HashSet<int> set)
    {
        var missing = new List<string>();
        if (!set.Contains(approachingHash)) missing.Add(approachingParam);
        if (!set.Contains(openHash)) missing.Add(openParam);
        if (!set.Contains(rejectHash)) missing.Add(rejectParam);

        if (missing.Count > 0)
            Debug.Log($"BinView ({name}): Animator di '{a.gameObject.name}' tidak punya parameter " +
                      string.Join(", ", missing) + ", jadi bagian itu tidak bereaksi pada perintah tersebut.");
    }

    // ---------------- Keadaan: didekati ----------------

    private void Update()
    {
        if (!ready) return;

        // Diturunkan dari otak setiap frame, jadi undo dan reset ikut benar sendiri:
        // begitu luncuran dibatalkan, IsMoving mati dan tong kembali tenang.
        bool approaching = playerController.IsMoving
                           && playerController.HeldTrash != null
                           && playerController.TargetCell == cell;

        SetBool(approachingHash, approaching);
    }

    // ---------------- Momen: vonis ----------------

    private void HandleBinResult(bool correct, WasteItemData item, string note)
    {
        // Semua tong mendengar event yang sama. Hanya tong yang dituju yang bereaksi.
        if (playerController.TargetCell != cell) return;

        SetTrigger(correct ? openHash : rejectHash);
    }

    // Undo atau reset: buang trigger yang masih mengantre dan kembali ke pose diam.
    private void HandleStateRestored()
    {
        int idleHash = string.IsNullOrEmpty(idleStateName) ? 0 : Animator.StringToHash(idleStateName);

        foreach (Driven d in driven)
        {
            if (d.available.Contains(openHash)) d.anim.ResetTrigger(openHash);
            if (d.available.Contains(rejectHash)) d.anim.ResetTrigger(rejectHash);
            if (d.available.Contains(approachingHash)) d.anim.SetBool(approachingHash, false);

            if (idleHash != 0 && d.anim.HasState(0, idleHash)) d.anim.Play(idleHash, 0, 0f);
        }
    }

    // ---------------- Perintah ke semua bagian ----------------

    private void SetBool(int hash, bool value)
    {
        foreach (Driven d in driven)
            if (d.available.Contains(hash)) d.anim.SetBool(hash, value);
    }

    private void SetTrigger(int hash)
    {
        foreach (Driven d in driven)
            if (d.available.Contains(hash)) d.anim.SetTrigger(hash);
    }
}