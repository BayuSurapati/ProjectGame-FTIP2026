using System;
using System.Collections.Generic;
using UnityEngine;

// Satu huruf kecil di layout = satu jenis sampah.
[Serializable]
public class TrashSymbol
{
    [Tooltip("Satu huruf. Kalau diisi lebih, hanya huruf pertama yang dipakai.")]
    public string symbol = "a";
    public WasteItemData item;
}

// Satu huruf besar di layout = satu tong.
[Serializable]
public class BinSymbol
{
    [Tooltip("Satu huruf. Kalau diisi lebih, hanya huruf pertama yang dipakai.")]
    public string symbol = "A";
    public WasteCategoryData category;

    [Tooltip("Arah hadap tong. Down = menghadap kamera, supaya label kategorinya " +
             "terbaca. Ganti hanya kalau memang ada alasan.")]
    public GridDirection facing = GridDirection.Down;
}

// Satu file aset = satu level.
// Buat lewat menu: Assets > Create > Pilah Sampah > Level Data
[CreateAssetMenu(fileName = "Level_", menuName = "Pilah Sampah/Level Data")]
public class LevelData : ScriptableObject
{
    public string levelName = "Level Baru";

    [Tooltip("# tembok | . lantai | spasi = kosong | P pemain (wajib tepat satu).\n" +
             "Huruf lain diartikan lewat dua legenda di bawah.")]
    [TextArea(8, 20)]
    public string layout =
        "#######\n" +
        "#P..b.#\n" +
        "#.###.#\n" +
        "#.....#\n" +
        "#O.A.B#\n" +
        "#######";

    [Tooltip("Arah hadap karakter saat level ini dimulai. Down = menghadap kamera. " +
             "Berguna sebagai petunjuk halus: hadapkan ke arah gerakan pertama yang benar.")]
    public GridDirection startFacing = GridDirection.Down;

    [Header("Petunjuk")]
    [Tooltip("Menampilkan ikon berwarna kategori di atas setiap sampah. Ini MEMBERI TAHU " +
             "jawabannya, jadi cocok untuk level tutorial. Matikan di level yang menguji " +
             "pemahaman pemain.")]
    public bool showCategoryIcons = true;

    [Header("Legenda")]
    public List<TrashSymbol> trashLegend = new List<TrashSymbol>();
    public List<BinSymbol> binLegend = new List<BinSymbol>();

    [Tooltip("Kumpulan penghalang yang dipakai level ini. Satu aset bisa dipakai " +
             "banyak level, jadi cukup diisi sekali per level.")]
    public ObstacleSet obstacleSet;

    [Header("Dekorasi")]
    [Tooltip("Prefab dekorasi khusus level ini. Dimunculkan di posisi LevelLoader dan " +
             "ikut dibersihkan saat level berganti. Boleh dikosongkan.")]
    public GameObject environmentPrefab;

    // Unity tidak bisa menyimpan tipe char di Inspector, jadi simbol ditulis
    // sebagai string lalu diambil huruf pertamanya di sini.
    public WasteItemData FindTrash(char c)
    {
        foreach (TrashSymbol t in trashLegend)
            if (t != null && t.item != null && !string.IsNullOrEmpty(t.symbol) && t.symbol[0] == c)
                return t.item;

        return null;
    }

    public ObstacleSymbol FindObstacle(char c) =>
        obstacleSet != null ? obstacleSet.Find(c) : null;

    public WasteCategoryData FindBin(char c)
    {
        foreach (BinSymbol b in binLegend)
            if (b != null && b.category != null && !string.IsNullOrEmpty(b.symbol) && b.symbol[0] == c)
                return b.category;

        return null;
    }

    // Dicari dengan syarat yang sama persis dengan FindBin, supaya huruf yang
    // dikenali sebagai tong selalu punya arah hadap yang jelas.
    public GridDirection FindBinFacing(char c)
    {
        foreach (BinSymbol b in binLegend)
            if (b != null && b.category != null && !string.IsNullOrEmpty(b.symbol) && b.symbol[0] == c)
                return b.facing;

        return GridDirection.Down;
    }
}