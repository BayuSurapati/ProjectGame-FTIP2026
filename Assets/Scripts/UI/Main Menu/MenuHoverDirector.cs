using UnityEngine;

/// <summary>
/// "Sutradara" Main Menu. Cukup SATU di scene.
/// Menjaga agar hanya satu benda yang disorot pada satu waktu, lalu:
///  - memutar karakter agar menoleh ke benda yang disorot,
///  - memutar animasi karakter (Trigger) bila benda itu memintanya,
///  - menggeser kamera sedikit ke arah benda tersebut.
/// </summary>
public class MenuHoverDirector : MonoBehaviour
{
    public static MenuHoverDirector Instance { get; private set; }

    [Header("Karakter menoleh")]
    [Tooltip("Sebaiknya objek INDUK (pivot) karakter, bukan objek yang punya Animator, supaya putarannya tidak ditimpa animasi.")]
    public Transform characterPivot;
    public Animator characterAnimator;
    public float turnSpeed = 6f;
    [Tooltip("Batas putaran karakter dari arah awalnya (derajat)")]
    [Range(0f, 180f)] public float maxTurn = 70f;

    [Header("Kamera bergeser")]
    [Tooltip("Kamera utama, atau objek induknya bila kamera punya induk")]
    public Transform cameraRig;
    [Tooltip("Pergeseran kiri-kanan maksimal (derajat)")]
    public float cameraYaw = 3f;
    [Tooltip("Pergeseran atas-bawah maksimal (derajat)")]
    public float cameraPitch = 1.5f;
    public float cameraSpeed = 3f;

    SceneHoverTarget current;
    Quaternion charBaseRot, camBaseRot;

    void Awake()
    {
        Instance = this;
        if (characterPivot != null) charBaseRot = characterPivot.rotation;
        if (cameraRig != null) camBaseRot = cameraRig.rotation;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// Dipanggil oleh SceneHoverTarget setiap kali sorotannya berubah.
    public void OnTargetChanged(SceneHoverTarget target, bool on)
    {
        if (on)
        {
            var previous = current;
            current = target;
            if (previous != null && previous != target) previous.SetHighlight(false);

            if (characterAnimator != null && !string.IsNullOrEmpty(target.characterAnimTrigger))
                characterAnimator.SetTrigger(target.characterAnimTrigger);
        }
        else if (current == target)
        {
            current = null;
        }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        bool focusOther = current != null && !current.isCharacter;

        // --- Karakter menoleh (hanya di sumbu Y) ---
        if (characterPivot != null)
        {
            Quaternion desired = charBaseRot;
            if (focusOther)
            {
                Vector3 dir = current.LookPosition - characterPivot.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f)
                    desired = Quaternion.RotateTowards(charBaseRot, Quaternion.LookRotation(dir), maxTurn);
            }
            characterPivot.rotation = Quaternion.Slerp(characterPivot.rotation, desired, 1f - Mathf.Exp(-turnSpeed * dt));
        }

        // --- Kamera bergeser sedikit ke arah benda ---
        if (cameraRig != null)
        {
            Quaternion desiredCam = camBaseRot;
            if (current != null)
            {
                Vector3 local = Quaternion.Inverse(camBaseRot) * (current.LookPosition - cameraRig.position);
                if (local.z > 0.01f)
                {
                    float yaw = Mathf.Clamp(local.x / local.z, -1f, 1f) * cameraYaw;
                    float pitch = -Mathf.Clamp(local.y / local.z, -1f, 1f) * cameraPitch;
                    desiredCam = camBaseRot * Quaternion.Euler(pitch, yaw, 0f);
                }
            }
            cameraRig.rotation = Quaternion.Slerp(cameraRig.rotation, desiredCam, 1f - Mathf.Exp(-cameraSpeed * dt));
        }
    }
}