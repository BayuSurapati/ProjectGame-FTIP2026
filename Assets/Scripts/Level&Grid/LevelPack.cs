using System.Collections.Generic;
using UnityEngine;

// Satu paket level berurutan, beserta aturan wilayah yang dipakai seluruh paket.
//
// Aturan ditaruh di sini, bukan di tiap level, karena itu memang milik wilayahnya.
// Jadi nanti kamu bisa punya dua paket berisi level yang sama tapi aturan berbeda:
// satu paket Indonesia dan satu paket Taiwan, tanpa menduplikasi satu pun LevelData.
[CreateAssetMenu(fileName = "Paket_", menuName = "Pilah Sampah/Paket Level")]
public class LevelPack : ScriptableObject
{
    public string packName = "Paket Level";

    [Tooltip("Aturan pemilahan yang berlaku untuk semua level di paket ini.")]
    public WasteRuleSet rules;

    [Tooltip("Urutannya menentukan urutan main.")]
    public List<LevelData> levels = new List<LevelData>();

    public int Count => levels != null ? levels.Count : 0;

    public LevelData At(int i) =>
        (levels != null && i >= 0 && i < levels.Count) ? levels[i] : null;
}