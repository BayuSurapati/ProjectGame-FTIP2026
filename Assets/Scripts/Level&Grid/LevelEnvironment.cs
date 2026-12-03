using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Label pemilik untuk dekorasi yang ditata LANGSUNG di Scene.
// Pasang di objek induk dekorasi satu level, lalu isi kolom Level.
// LevelLoader yang menyalakan dekorasi milik level yang sedang dimuat dan
// mematikan sisanya, baik saat Play maupun saat menata di Editor.
//
// Kenapa labelnya ditempel di objek Scene, bukan didaftarkan di LevelData?
// Aset tidak bisa menunjuk objek Scene, aturan yang sama dengan prefab.
// Arah sebaliknya boleh: objek Scene boleh menunjuk aset.
public class LevelEnvironment : MonoBehaviour
{
    [Tooltip("Level pemilik dekorasi ini. Dekorasi hanya menyala saat level ini dimuat.")]
    public LevelData level;

#if UNITY_EDITOR
    // Kalau kolom Level diganti, tampilan Scene langsung disesuaikan.
    // Ditunda dengan delayCall karena Unity melarang SetActive di dalam OnValidate.
    private void OnValidate()
    {
        if (Application.isPlaying) return;

        EditorApplication.delayCall += () =>
        {
            if (this == null || Application.isPlaying) return;
            LevelLoader loader = FindFirstObjectByType<LevelLoader>();
            if (loader != null) loader.SyncSceneEnvironmentsInEditor();
        };
    }
#endif
}