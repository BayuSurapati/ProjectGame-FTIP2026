using System;
using System.Collections.Generic;
using UnityEngine;

// Putaran seperempat lingkaran, dihitung dari arah bawaan prefab.
// Searah jarum jam kalau dilihat dari atas, sama seperti Rotation Y di Unity.
public enum QuarterTurn
{
    [InspectorName("0° (bawaan prefab)")] None = 0,
    [InspectorName("90°")] Deg90 = 90,
    [InspectorName("180°")] Deg180 = 180,
    [InspectorName("270°")] Deg270 = 270
}

// Satu huruf di layout = satu jenis penghalang.
[Serializable]
public class ObstacleSymbol
{
    [Tooltip("Satu huruf. Kalau diisi lebih, hanya huruf pertama yang dipakai.")]
    public string symbol = "#";

    [Tooltip("Nama untuk ditampilkan di Hierarchy. Memudahkan saat menelusuri papan.")]
    public string displayName = "Tembok";

    [Tooltip("Model 3D-nya. Kalau kosong, dipakai prefab tembok umum di LevelLoader.")]
    public GameObject prefab;

    [Tooltip("Arah hadap penghalang, diputar dari arah bawaan prefab. Searah jarum jam " +
             "dilihat dari atas. Untuk objek besar, 90° dan 270° menukar lebar dan dalamnya: " +
             "wastafel 1x2 yang diputar 90° harus ditulis 2x1 di layout.")]
    public QuarterTurn rotation = QuarterTurn.None;

    [Tooltip("Memutar objek 90, 180, atau 270 derajat supaya deretan objek yang sama " +
             "tidak terlihat seragam. Putarannya tetap sama setiap level dimuat ulang. " +
             "Kalau dicentang, Rotation di atas diabaikan.")]
    public bool randomYRotation = false;

    [Tooltip("Untuk tembok. Menghadap otomatis ke sisi yang ada lantainya, jadi tembok " +
             "atas menghadap ke bawah dan tembok samping menghadap ke tengah. Prefab harus " +
             "dibuat dengan sisi hias menghadap kamera (-Z) pada 0°. Kalau dicentang, " +
             "Rotation dan Random Y Rotation diabaikan. Tidak berlaku untuk objek besar.")]
    public bool autoFaceFloor = false;

    [Tooltip("Objek besar yang memakan beberapa kotak, misalnya meja 3x2. Kotak-kotak " +
             "BERSEBELAHAN dengan huruf ini digabung jadi satu kelompok, lalu modelnya " +
             "dimunculkan SEKALI di tengah kelompok. Kelompok wajib berbentuk persegi " +
             "panjang penuh. Putaran acak diabaikan untuk objek besar.")]
    public bool multiCell = false;

    [Tooltip("Memunculkan ubin lantai di bawah penghalang ini, supaya lantai tidak " +
             "terlihat bolong di sela kaki meja atau di sekitar model yang lebih kecil " +
             "dari satu kotak. Matikan untuk penghalang yang berdiri di luar lantai, " +
             "misalnya pohon di atas rumput dari Environment Prefab.")]
    public bool floorBelow = true;
}

// Kumpulan penghalang yang dipakai bersama oleh banyak level.
//
// Sengaja dibuat aset tersendiri, bukan daftar di dalam LevelData, karena pohon
// dan batu yang sama akan dipakai di semua level. Dengan begini kamu mengisinya
// sekali, lalu tiap level cukup menunjuk aset ini.
[CreateAssetMenu(fileName = "Penghalang_", menuName = "Pilah Sampah/Kumpulan Penghalang")]
public class ObstacleSet : ScriptableObject
{
    public string setName = "Penghalang";
    public List<ObstacleSymbol> obstacles = new List<ObstacleSymbol>();

    public ObstacleSymbol Find(char c)
    {
        foreach (ObstacleSymbol o in obstacles)
            if (o != null && !string.IsNullOrEmpty(o.symbol) && o.symbol[0] == c)
                return o;

        return null;
    }
}