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

    [Tooltip("Warna tong. Sampah TIDAK ikut diwarnai menurut kategori, " +
             "supaya pemain tidak bisa sekadar mencocokkan warna.")]
    public Color color = new Color(0.6f, 0.6f, 0.6f);

    [Tooltip("Model tong khusus kategori ini. Isi supaya tong tiap kategori terlihat " +
             "berbeda. Kalau kosong, dipakai Bin Prefab umum di LevelLoader, dan semua " +
             "tong akan tampil sama.")]
    public GameObject binPrefab;
}