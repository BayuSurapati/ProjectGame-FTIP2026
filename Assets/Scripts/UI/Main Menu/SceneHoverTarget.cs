using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>
/// Pasang di benda 3D yang bisa "disorot" di Main Menu: kulkas, kompor, karakter, meja.
/// Saat disorot (lewat tombol UI yang terhubung ATAU kursor langsung di benda):
///  - benda bersinar berdenyut (Emission) dan membesar sedikit,
///  - label kardus di atasnya muncul dengan efek memantul,
///  - MenuHoverDirector menggerakkan karakter dan kamera ke arah benda ini.
/// Agar benda bisa disorot/diklik langsung dengan kursor, kamera butuh Physics Raycaster
/// dan benda butuh Collider.
/// </summary>
public class SceneHoverTarget : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Efek sinar")]
    [Tooltip("Kosongkan = otomatis mengambil semua Renderer di objek ini dan anak-anaknya")]
    public Renderer[] renderers;
    public Color glowColor = new Color(1f, 0.85f, 0.4f);
    [Range(0f, 2f)] public float glowStrength = 0.5f;
    [Tooltip("Kecepatan denyut sinar")]
    public float pulseSpeed = 5f;
    [Tooltip("Seberapa besar benda membesar saat disorot (1 = tidak membesar)")]
    public float popScale = 1.03f;
    [Tooltip("Kecepatan transisi nyala/padam")]
    public float fadeSpeed = 10f;

    [Header("Label & titik pandang")]
    [Tooltip("Label world-space (Canvas World Space berisi label_tag + teks). Matikan dulu di Hierarchy.")]
    public GameObject label;
    [Tooltip("Titik yang dilihat karakter & kamera. Kosongkan = posisi objek ini.")]
    public Transform lookPoint;
    [Tooltip("Centang untuk objek karakter itu sendiri: karakter menghadap kamera, bukan menoleh ke dirinya.")]
    public bool isCharacter = false;
    [Tooltip("Nama Trigger di Animator karakter yang diputar saat benda ini disorot (mis. Wave). Kosongkan bila tidak ada.")]
    public string characterAnimTrigger = "";

    [Header("Hubungan dengan tombol UI")]
    [Tooltip("Tombol menu pasangannya. Saat benda disorot langsung, tombol ini ikut berdiri tegak.")]
    public KardusButton linkedButton;
    [Tooltip("Aksi saat benda diklik langsung, isi sama seperti On Click tombolnya")]
    public UnityEvent onClick;

    public bool IsHighlighted { get; private set; }
    public Vector3 LookPosition => lookPoint != null ? lookPoint.position : transform.position;

    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    Material[] mats;
    Color[] baseEmission;
    Vector3 baseScale;
    Vector3 labelBaseScale;
    float glow;      // 0..1, seberapa menyala
    float labelT;    // 0..1, progres munculnya label

    void Awake()
    {
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>();

        // .materials (bukan .sharedMaterials) membuat salinan material khusus benda ini,
        // jadi benda lain yang memakai material yang sama tidak ikut menyala.
        var list = new System.Collections.Generic.List<Material>();
        foreach (var r in renderers)
        {
            if (r == null) continue;
            if (label != null && r.transform.IsChildOf(label.transform)) continue;
            list.AddRange(r.materials);
        }
        mats = list.ToArray();
        baseEmission = new Color[mats.Length];
        for (int i = 0; i < mats.Length; i++)
        {
            if (!mats[i].HasProperty(EmissionId)) continue;
            baseEmission[i] = mats[i].GetColor(EmissionId);
            mats[i].EnableKeyword("_EMISSION");
        }

        baseScale = transform.localScale;
        if (label != null)
        {
            labelBaseScale = label.transform.localScale;
            label.SetActive(false);
        }
    }

    void OnDisable()
    {
        IsHighlighted = false;
        glow = 0f; labelT = 0f;
        ApplyVisuals(0f);
        if (label != null) label.SetActive(false);
    }

    /// <summary>Nyalakan/padamkan sorotan. fromButton = true bila dipanggil oleh tombol pasangannya.</summary>
    public void SetHighlight(bool on, bool fromButton = false)
    {
        if (IsHighlighted == on) return;
        IsHighlighted = on;

        if (label != null && on) label.SetActive(true);
        if (!fromButton && linkedButton != null) linkedButton.SetHoverFromScene(on);
        if (MenuHoverDirector.Instance != null) MenuHoverDirector.Instance.OnTargetChanged(this, on);
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        float k = 1f - Mathf.Exp(-fadeSpeed * dt);
        float target = IsHighlighted ? 1f : 0f;
        glow = Mathf.Lerp(glow, target, k);
        if (!IsHighlighted && glow < 0.001f) glow = 0f;

        // Label: muncul memantul (0,25 dtk), hilang cepat
        if (label != null)
        {
            labelT = Mathf.MoveTowards(labelT, target, dt / (IsHighlighted ? 0.25f : 0.12f));
            float s = IsHighlighted ? EaseOutBack(labelT) : labelT;
            label.transform.localScale = labelBaseScale * s;
            if (!IsHighlighted && labelT <= 0f && label.activeSelf) label.SetActive(false);
        }

        ApplyVisuals(glow);
    }

    void ApplyVisuals(float g)
    {
        if (mats == null) return;
        float pulse = g * (0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
        Color add = glowColor * (glowStrength * pulse);
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] != null && mats[i].HasProperty(EmissionId))
                mats[i].SetColor(EmissionId, baseEmission[i] + add);
        }
        transform.localScale = baseScale * (1f + (popScale - 1f) * g);
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    // --- Kursor langsung di benda 3D (butuh Physics Raycaster + Collider) ---
    public void OnPointerEnter(PointerEventData e) => SetHighlight(true);
    public void OnPointerExit(PointerEventData e) => SetHighlight(false);
    public void OnPointerClick(PointerEventData e) => onClick.Invoke();
}