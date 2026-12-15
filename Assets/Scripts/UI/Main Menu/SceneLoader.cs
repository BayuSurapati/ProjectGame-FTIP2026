using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Layar loading gaya Kardus untuk TONG.
/// Alur: dua tutup kardus menutup layar → selotip menyegel → layar loading
/// (judul level, tips "Did you know?", 5 tong menyala bergiliran sebagai progres, bilah progres)
/// → scene baru aktif → tutup kardus terbuka.
///
/// Pasang di Canvas khusus loading (Screen Space - Overlay, Sort Order tinggi, mis. 100).
/// Objek ini ikut pindah scene (DontDestroyOnLoad). Jadikan prefab dan taruh di setiap scene:
/// salinan kedua akan menghapus dirinya sendiri, jadi aman.
///
/// Memanggil dari skrip lain:  SceneLoader.Load("Level1", "Level 1 · Kitchen");
/// </summary>
public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    [Header("Tutup kardus")]
    public RectTransform flapLeft;
    public RectTransform flapRight;
    [Tooltip("Lebar tumpang-tindih kedua tutup di tengah layar")]
    public float flapOverlap = 40f;
    public float closeDuration = 0.55f;
    public float openDuration = 0.55f;

    [Header("Isi layar loading (anak dari CanvasGroup ini)")]
    public CanvasGroup loadingContent;
    [Tooltip("Opsional: selotip vertikal di tengah, pivot Y = 1 supaya memanjang dari atas")]
    public RectTransform sealTape;
    public TMP_Text levelTitle;
    public TMP_Text tipText;
    public Image[] tipDots;
    public Sprite dotOn;
    public Sprite dotOff;

    [Header("Progres")]
    [Tooltip("Image dengan Image Type = Filled, Fill Method = Horizontal")]
    public Image progressFill;
    public TMP_Text progressText;
    public string progressFormat = "Loading... {0}%";
    [Tooltip("5 Image tong, urut: plastik, kaca, besi, kertas, PET")]
    public Image[] bins;
    public Sprite[] binOn;
    public Sprite[] binOff;
    [Range(0f, 1f)] public float binOffAlpha = 0.45f;
    public RectTransform spinner;

    [Header("Tips")]
    [TextArea(2, 4)]
    public string[] tips =
    {
        "Empty PET bottles go in the purple bin. Pour out the drink first!",
        "Rinse plastic containers before they go in the red bin.",
        "Glass jars and bottles belong in the green bin.",
        "Cans and foil go in the brown metal bin.",
        "Flatten paper boxes so the light-blue bin holds more."
    };
    public float tipInterval = 2.2f;
    [Tooltip("Waktu minimal layar loading tampil (detik), supaya tips sempat terbaca walau loading cepat")]
    public float minShowTime = 2.5f;

    public bool IsLoading { get; private set; }

    RectTransform root;
    int tipIndex;
    bool[] binLit;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        root = (RectTransform)transform;
        binLit = new bool[bins != null ? bins.Length : 0];
        SetFlapsActive(false);        // tutup kardus disembunyikan sampai dipakai
        SetContentVisible(0f);
    }

    void SetFlapsActive(bool on)
    {
        if (flapLeft != null) flapLeft.gameObject.SetActive(on);
        if (flapRight != null) flapRight.gameObject.SetActive(on);
    }

    /// <summary>Pindah ke scene lain dengan layar loading. title boleh kosong.</summary>
    public static void Load(string sceneName, string title = null)
    {
        if (Instance == null)
        {
            Debug.LogWarning("SceneLoader belum ada di scene ini. Memuat langsung tanpa layar loading.");
            SceneManager.LoadScene(sceneName);
            return;
        }
        if (Instance.IsLoading) return;
        Instance.StartCoroutine(Instance.LoadRoutine(sceneName, title));
    }

    IEnumerator LoadRoutine(string sceneName, string title)
    {
        IsLoading = true;

        // Siapkan isi layar loading
        if (levelTitle != null)
        {
            levelTitle.gameObject.SetActive(!string.IsNullOrEmpty(title));
            if (!string.IsNullOrEmpty(title)) levelTitle.text = title;
        }
        tipIndex = tips.Length > 0 ? Random.Range(0, tips.Length) : 0;
        ShowTip();
        for (int i = 0; i < binLit.Length; i++) { binLit[i] = false; SetBin(i, false); }
        SetProgress(0f);
        if (sealTape != null) sealTape.localScale = new Vector3(1f, 0f, 1f);

        // 1. Tutup kardus menutup layar
        FitFlaps();
        SetFlaps(0f);
        SetFlapsActive(true);
        yield return Animate(closeDuration, t => SetFlaps(EaseInOutCubic(t)));

        // 2. Selotip menyegel + isi muncul
        if (sealTape != null)
            yield return Animate(0.3f, t => sealTape.localScale = new Vector3(1f, EaseOutCubic(t), 1f));
        yield return Animate(0.25f, t => SetContentVisible(t));

        // 3. Muat scene di belakang layar
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError("Scene '" + sceneName + "' tidak ditemukan. Sudah dimasukkan ke File > Build Settings?");
            yield return Animate(0.2f, t => SetContentVisible(1f - t));
            yield return Animate(openDuration, t => SetFlaps(1f - EaseInOutCubic(t)));
            SetFlapsActive(false);
            IsLoading = false;
            yield break;
        }
        op.allowSceneActivation = false;

        float elapsed = 0f, shown = 0f, tipTimer = 0f;
        while (shown < 0.999f)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            elapsed += dt;
            tipTimer += dt;

            // Progres asli Unity berhenti di 0.9 sampai scene diaktifkan
            float real = Mathf.Clamp01(op.progress / 0.9f);
            float byTime = minShowTime > 0f ? Mathf.Clamp01(elapsed / minShowTime) : 1f;
            shown = Mathf.MoveTowards(shown, Mathf.Min(real, byTime), dt * 1.5f);
            SetProgress(shown);

            if (tipTimer >= tipInterval && tips.Length > 1)
            {
                tipTimer = 0f;
                tipIndex = (tipIndex + 1) % tips.Length;
                ShowTip();
            }
            if (spinner != null) spinner.Rotate(0f, 0f, -260f * dt);
            yield return null;
        }

        SetProgress(1f);
        yield return WaitUnscaled(0.35f);

        // 4. Aktifkan scene baru
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        yield return null; // beri satu frame agar scene baru sempat menyiapkan diri

        // 5. Isi menghilang, tutup kardus terbuka
        yield return Animate(0.2f, t => SetContentVisible(1f - t));
        FitFlaps();
        yield return Animate(openDuration, t => SetFlaps(1f - EaseInOutCubic(t)));
        SetFlapsActive(false);

        IsLoading = false;
    }

    // ---------- Tampilan ----------

    void FitFlaps()
    {
        if (root == null) root = (RectTransform)transform;
        float w = root.rect.width * 0.5f + flapOverlap;
        float h = root.rect.height;
        if (flapLeft != null)
        {
            flapLeft.anchorMin = flapLeft.anchorMax = new Vector2(0f, 0.5f);
            flapLeft.pivot = new Vector2(0f, 0.5f);
            flapLeft.sizeDelta = new Vector2(w, h);
        }
        if (flapRight != null)
        {
            flapRight.anchorMin = flapRight.anchorMax = new Vector2(1f, 0.5f);
            flapRight.pivot = new Vector2(1f, 0.5f);
            flapRight.sizeDelta = new Vector2(w, h);
        }
    }

    /// closed = 0 (terbuka, di luar layar) .. 1 (menutup layar)
    void SetFlaps(float closed)
    {
        float w = root.rect.width * 0.5f + flapOverlap;
        float off = w * 1.06f * (1f - closed);
        if (flapLeft != null) flapLeft.anchoredPosition = new Vector2(-off, 0f);
        if (flapRight != null) flapRight.anchoredPosition = new Vector2(off, 0f);

        // Tutup hanya menghalangi klik saat sedang menutup layar
        bool block = closed > 0.01f;
        SetRaycast(flapLeft, block);
        SetRaycast(flapRight, block);
    }

    static void SetRaycast(RectTransform rt, bool on)
    {
        if (rt == null) return;
        var img = rt.GetComponent<Image>();
        if (img != null) img.raycastTarget = on;
    }

    void SetContentVisible(float a)
    {
        if (loadingContent == null) return;
        loadingContent.alpha = a;
        loadingContent.blocksRaycasts = a > 0.01f;
        loadingContent.interactable = false;
    }

    void SetProgress(float p)
    {
        if (progressFill != null) progressFill.fillAmount = p;
        if (progressText != null) progressText.text = string.Format(progressFormat, Mathf.FloorToInt(p * 100f));

        for (int i = 0; i < binLit.Length; i++)
        {
            bool on = p >= (i + 1f) / binLit.Length - 0.0001f;
            if (on && !binLit[i])
            {
                binLit[i] = true;
                SetBin(i, true);
                if (bins[i] != null) StartCoroutine(Punch(bins[i].rectTransform));
            }
        }
    }

    void SetBin(int i, bool on)
    {
        if (bins == null || i >= bins.Length || bins[i] == null) return;
        Sprite[] set = on ? binOn : binOff;
        if (set != null && i < set.Length && set[i] != null) bins[i].sprite = set[i];
        var c = bins[i].color;
        c.a = on ? 1f : binOffAlpha;
        bins[i].color = c;
        bins[i].rectTransform.localScale = Vector3.one;
    }

    void ShowTip()
    {
        if (tipText != null && tips.Length > 0)
        {
            tipText.text = tips[tipIndex];
            StartCoroutine(Punch(tipText.rectTransform, 1.04f, 0.3f));
        }
        if (tipDots != null)
        {
            for (int i = 0; i < tipDots.Length; i++)
            {
                if (tipDots[i] == null) continue;
                tipDots[i].sprite = (i == tipIndex) ? dotOn : dotOff;
            }
        }
    }

    // ---------- Animasi bantu ----------

    IEnumerator Punch(RectTransform rt, float peak = 1.25f, float duration = 0.4f)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float k = Mathf.Clamp01(t / duration);
            float s = 1f + (peak - 1f) * Mathf.Sin(k * Mathf.PI);
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    static IEnumerator Animate(float duration, System.Action<float> step)
    {
        float t = 0f;
        step(0f);
        while (t < duration)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            step(Mathf.Clamp01(t / duration));
            yield return null;
        }
        step(1f);
    }

    static IEnumerator WaitUnscaled(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
    }

    static float EaseInOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
}
