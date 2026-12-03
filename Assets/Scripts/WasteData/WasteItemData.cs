using UnityEngine;

// Bentuk dasar Unity yang dipakai selama belum ada model 3D.
// Gunanya membedakan BENDA satu dengan lainnya, bukan menandai kategorinya.
public enum GreyboxShape
{
    Sphere,
    Cube,
    Capsule,
    Cylinder
}

// Satu jenis sampah konkret: baterai bekas, kotak susu, sisa makanan.
// Sengaja TIDAK menyimpan kategorinya. Kategori ditentukan oleh aturan wilayah
// (WasteRuleSet), karena benda yang sama bisa masuk tong berbeda di Taiwan dan Indonesia.
[CreateAssetMenu(fileName = "Sampah_", menuName = "Pilah Sampah/Jenis Sampah")]
public class WasteItemData : ScriptableObject
{
    public string displayName = "Sampah Baru";

    [Tooltip("Keterangan netral tentang bendanya, bukan aturan pemilahannya.")]
    [TextArea(2, 5)]
    public string description;

    [Tooltip("Model 3D. Kalau kosong, dipakai prefab umum atau bentuk greybox di bawah.")]
    public GameObject prefab;

    [Tooltip("Mengangkat model dari lantai, dalam satuan kotak (1 = setinggi satu kotak). " +
             "Untuk model yang pivot-nya di tengah, isi kira-kira setengah tinggi bendanya. " +
             "Hanya berlaku saat tergeletak di lantai, tidak saat dipegang, karena di tangan " +
             "pivot di tengah justru yang dibutuhkan.")]
    public float floorLift = 0f;

    [Tooltip("Opsional. Gambar bendanya, misalnya siluet botol. Kalau diisi, dipakai untuk " +
             "ikon di atas sampah menggantikan simbol kategori. Buat dalam warna PUTIH: " +
             "warnanya diberikan oleh kategori menurut aturan wilayah.")]
    public Sprite icon;

    [Header("Greybox (dipakai kalau prefab kosong)")]
    [Tooltip("Bentuk dasar. Pilih yang paling mirip bendanya, " +
             "supaya pemain bisa mengenali benda tanpa diberi tahu kategorinya.")]
    public GreyboxShape greyboxShape = GreyboxShape.Sphere;

    [Tooltip("Warna ASLI bendanya, misalnya baterai gelap atau tisu putih. " +
             "JANGAN diwarnai menurut kategori: itu membocorkan jawaban.")]
    public Color fallbackColor = new Color(0.85f, 0.85f, 0.85f);
}