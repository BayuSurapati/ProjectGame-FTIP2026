using UnityEngine;

// Gambar kecil yang melayang di dunia 3D dan selalu menghadap kamera (billboard).
// Dipakai untuk ikon kategori di atas sampah.
//
// Sengaja TIDAK dijadikan anak objek sampahnya. Sampah greybox diskala tidak rata
// (misalnya kapsul 0.3 x 0.22 x 0.3), dan anak dari objek yang skalanya tidak rata
// akan ikut gepeng atau miring begitu diputar menghadap kamera.
// Jadi ikon berdiri sendiri, cuma ikut tampil atau sembunyi mengikuti sampahnya.
public class WorldIcon : MonoBehaviour
{
    [Tooltip("Ikon hanya terlihat selama objek ini aktif. Sampah yang diambil " +
             "disembunyikan, jadi ikonnya ikut hilang; undo memunculkannya lagi.")]
    public GameObject showWhileActive;

    private SpriteRenderer sr;
    private Transform cam;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (sr != null && showWhileActive != null)
            sr.enabled = showWhileActive.activeInHierarchy;

        if (cam == null)
        {
            Camera c = Camera.main;
            if (c == null) return;
            cam = c.transform;
        }

        // Disejajarkan dengan bidang kamera, bukan diarahkan ke titik kamera.
        // Hasilnya semua ikon terlihat tegak, termasuk yang ada di pinggir layar.
        transform.rotation = cam.rotation;
    }
}