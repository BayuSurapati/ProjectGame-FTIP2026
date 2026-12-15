using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Efek tombol gaya "Kardus" untuk TONG.
/// - Saat diam: tombol sedikit miring (idleTilt).
/// - Saat disorot kursor / dipilih keyboard: berdiri tegak dan membesar sedikit.
/// - Saat ditekan: mengecil sedikit.
/// - Saat muncul: "berayun" masuk dengan efek memantul.
/// - Opsional: menyalakan objek sorotan di adegan (mis. outline kulkas) saat tombol disorot.
/// Tidak butuh DOTween. Pasang di GameObject tombol (yang punya komponen Button).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class KardusButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [Header("Gerak dasar")]
    [Tooltip("Kemiringan saat diam (derajat). Beri nilai berbeda tiap tombol, mis. -3, 2.5, -2, 3, -1.5")]
    public float idleTilt = -3f;
    public float hoverScale = 1.05f;
    public float pressScale = 0.97f;
    [Tooltip("Kecepatan mengejar posisi target. Makin besar makin cepat.")]
    public float speed = 14f;

    [Header("Animasi masuk (ayunan)")]
    public bool playIntro = true;
    [Tooltip("Jeda sebelum tombol muncul, mis. 0.35, 0.47, 0.59 ... supaya bergiliran")]
    public float introDelay = 0.35f;
    public float introDuration = 0.6f;

    [Header("Sorotan di adegan (opsional)")]
    [Tooltip("Benda 3D pasangannya (punya komponen SceneHoverTarget), mis. kulkas untuk tombol Level Select")]
    public SceneHoverTarget sceneTarget;
    [Tooltip("Cara lama/sederhana: objek yang sekadar dinyalakan saat tombol disorot")]
    public GameObject sceneHighlight;

    RectTransform rt;
    Vector3 baseScale;
    bool hovered, pressed;
    float introTime;

    void Awake()
    {
        rt = (RectTransform)transform;
        baseScale = rt.localScale;
    }

    void OnEnable()
    {
        hovered = pressed = false;
        introTime = playIntro ? -introDelay : introDuration;
        rt.localScale = playIntro ? Vector3.zero : baseScale;
        rt.localRotation = Quaternion.Euler(0f, 0f, idleTilt);
        if (sceneHighlight != null) sceneHighlight.SetActive(false);
    }

    void Update()
    {
        // unscaled: tetap jalan walau game di-pause. Dibatasi 1/30 detik supaya frame pertama
        // yang tersendat saat scene dimuat tidak "menghabiskan" animasi masuk.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

        if (introTime < introDuration)
        {
            introTime += dt;
            if (introTime <= 0f) return; // masih menunggu giliran
            float t = EaseOutBack(Mathf.Clamp01(introTime / introDuration));
            rt.localScale = baseScale * t;
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(-25f, idleTilt, t));
            return;
        }

        bool active = hovered || pressed;
        float targetTilt = active ? 0f : idleTilt;
        float targetScale = pressed ? pressScale : (hovered ? hoverScale : 1f);
        float k = 1f - Mathf.Exp(-speed * dt);

        float z = Mathf.LerpAngle(rt.localEulerAngles.z, targetTilt, k);
        rt.localRotation = Quaternion.Euler(0f, 0f, z);
        rt.localScale = Vector3.Lerp(rt.localScale, baseScale * targetScale, k);
    }

    /// Klik kanan komponen di Inspector (saat Play) → "Putar Ulang Intro".
    [ContextMenu("Putar Ulang Intro")]
    public void ReplayIntro()
    {
        introTime = playIntro ? -introDelay : introDuration;
        rt.localScale = playIntro ? Vector3.zero : baseScale;
        rt.localRotation = Quaternion.Euler(0f, 0f, idleTilt);
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    void SetHover(bool value)
    {
        hovered = value;
        if (sceneHighlight != null) sceneHighlight.SetActive(value);
        if (sceneTarget != null) sceneTarget.SetHighlight(value, true);
    }

    /// Dipanggil SceneHoverTarget saat bendanya disorot langsung dengan kursor:
    /// tombol ikut berdiri tegak tanpa memicu sorotan balik.
    public void SetHoverFromScene(bool value)
    {
        hovered = value;
        if (!value) pressed = false;
    }

    public void OnPointerEnter(PointerEventData e) => SetHover(true);
    public void OnPointerExit(PointerEventData e) { SetHover(false); pressed = false; }
    public void OnPointerDown(PointerEventData e) => pressed = true;
    public void OnPointerUp(PointerEventData e) => pressed = false;
    public void OnSelect(BaseEventData e) => SetHover(true);
    public void OnDeselect(BaseEventData e) => SetHover(false);
}