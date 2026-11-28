using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Меню главного экрана. Иерархия лежит в сцене Menu (объект Menu_Canvas):
/// заголовок, кнопка «Играть», кнопка «Выйти». Скрипт ничего не создаёт —
/// только находит готовые объекты и подписывается на кнопки.
/// </summary>
public class MenuUI : MonoBehaviour
{
    private const string RootName = "Menu_Canvas";

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        var root = GameObject.Find(RootName);
        if (root == null)
        {
            Debug.LogError("[Menu] В сцене нет объекта " + RootName + ". Меню не будет работать.");
            return;
        }

        var play = FindButton(root.transform, "PlayButton");
        if (play != null) play.onClick.AddListener(() => SceneManager.LoadScene("Glubina_Station"));

        var quit = FindButton(root.transform, "QuitButton");
        if (quit != null) quit.onClick.AddListener(Quit);
    }

    private static Button FindButton(Transform root, string path)
    {
        if (root == null) return null;
        var t = root.Find(path);
        if (t == null)
        {
            Debug.LogError("[Menu] В сцене нет объекта " + RootName + "/" + path + ".");
            return null;
        }
        var b = t.GetComponent<Button>();
        if (b == null) Debug.LogError("[Menu] На объекте " + path + " нет компонента Button.");
        return b;
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
