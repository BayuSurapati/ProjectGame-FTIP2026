using System;
using System.Collections.Generic;
using UnityEngine;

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

    [Tooltip("Memutar objek 90, 180, atau 270 derajat supaya deretan objek yang sama " +
             "tidak terlihat seragam. Putarannya tetap sama setiap level dimuat ulang.")]
    public bool randomYRotation = false;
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