using UnityEngine;

// Satu kategori tong sampah, misalnya Organik atau B3.
// Dulu ini enum di dalam kode; sekarang jadi aset supaya menambah kategori
// (termasuk kategori khas Taiwan) tidak perlu menyentuh kode sama sekali.
[CreateAssetMenu(fileName = "Kategori_", menuName = "Pilah Sampah/Kategori Sampah")]
public class WasteCategoryData : ScriptableObject
{
    public string displayName = "Kategori Baru";

    [Tooltip("Penjelasan kategori untuk ensiklopedia di menu.")]
    [TextArea(2, 5)]
    public string description;

    [Tooltip("Warna tong, dan warna ikon petunjuk di atas sampah kalau level menyalakannya. " +
             "Model sampahnya sendiri TIDAK diwarnai menurut kategori.")]
    public Color color = new Color(0.6f, 0.6f, 0.6f);

    [Tooltip("Simbol kategori, misalnya daun untuk Organik. Dipakai ikon di atas sampah " +
             "kalau sampah itu tidak punya ikon sendiri. Buat dalam warna PUTIH: warnanya " +
             "diberikan oleh kolom Color di atas.")]
    public Sprite icon;

    [Tooltip("Model tong khusus kategori ini. Isi supaya tong tiap kategori terlihat " +
             "berbeda. Kalau kosong, dipakai Bin Prefab umum di LevelLoader, dan semua " +
             "tong akan tampil sama.")]
    public GameObject binPrefab;
}