using UnityEngine;

/// <summary>
/// Contoh penghubung tombol Main Menu ke SceneLoader.
/// Pasang di objek kosong "MainMenu", lalu pilih fungsinya di On Click () setiap tombol.
/// Ganti nama scene sesuai yang ada di File > Build Settings.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Tooltip("Nama scene level pertama, persis seperti di Build Settings")]
    public string firstLevelScene = "Level1";
    [Tooltip("Judul yang tampil di layar loading")]
    public string firstLevelTitle = "Level 1 · Kitchen";
    public string levelSelectScene = "LevelSelect";
    public string characterSelectScene = "CharacterSelect";

    public void Play() => SceneLoader.Load(firstLevelScene, firstLevelTitle);
    public void OpenLevelSelect() => SceneLoader.Load(levelSelectScene, "Level Select");
    public void OpenCharacterSelect() => SceneLoader.Load(characterSelectScene, "Characters");

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
