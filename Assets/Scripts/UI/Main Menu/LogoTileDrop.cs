using UnityEngine;

/// <summary>
/// Animasi ubin logo TONG: jatuh dari atas sambil berputar, lalu memantul ke posisinya.
/// Pasang di tiap ubin (logo_tile_T, _O, _N, _G) dan beri delay bergiliran:
/// T = 0.05, O = 0.15, N = 0.25, G = 0.35. Atur kemiringan akhir lewat finalTilt
/// (di prototipe: T -5, O 4, N -3, G 5).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class LogoTileDrop : MonoBehaviour
{
    public float delay = 0.05f;
    public float duration = 0.8f;
    public float dropHeight = 130f;
    public float startTilt = -20f;
    public float finalTilt = -5f;

    RectTransform rt;
    Vector2 restPos;
    float time;
    CanvasGroup group;

    void Awake()
    {
        rt = (RectTransform)transform;
        restPos = rt.anchoredPosition;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        time = -delay;
        Apply(0f);
    }

    void Update()
    {
        if (time >= duration) return;
        // Dibatasi maks 1/30 detik per frame: frame pertama setelah scene dimuat
        // sering tersendat lama dan bisa "menghabiskan" animasi dalam satu frame.
        time += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        Apply(Mathf.Clamp01(time / duration));
    }

    /// Klik kanan komponen di Inspector (saat Play) → "Putar Ulang" untuk mengetes tanpa restart.
    [ContextMenu("Putar Ulang")]
    public void Replay()
    {
        time = -delay;
        Apply(0f);
    }

    void Apply(float t)
    {
        float e = EaseOutBack(t);
        rt.anchoredPosition = restPos + Vector2.up * dropHeight * (1f - e);
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startTilt, finalTilt, e));
        group.alpha = Mathf.Clamp01(t * 3f);
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}