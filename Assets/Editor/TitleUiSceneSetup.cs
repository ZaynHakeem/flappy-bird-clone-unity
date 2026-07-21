#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class TitleUiSceneSetup
{
    private const string MenuPath = "Flappy Bird/Setup Editable Title UI";

    [InitializeOnLoadMethod]
    private static void AutoSetupOnLoad()
    {
        EditorApplication.delayCall += TryAutoSetup;
    }

    [MenuItem(MenuPath)]
    public static void SetupFromMenu()
    {
        if (TrySetupCurrentScene())
        {
            Debug.Log("Title UI is now editable under GameOverCanvas in the Hierarchy (Edit mode).");
        }
    }

    private static void TryAutoSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (EditorSceneManager.GetActiveScene().name != "SampleScene")
        {
            return;
        }

        TrySetupCurrentScene();
    }

    private static bool TrySetupCurrentScene()
    {
        GameObject canvasGo = GameObject.Find("GameOverCanvas");
        if (canvasGo == null)
        {
            Debug.LogWarning("GameOverCanvas not found in the active scene.");
            return false;
        }

        Transform root = canvasGo.transform;
        if (root.Find("TitleGroup") != null)
        {
            return false;
        }

        GameObject titleGroup = GetOrCreateStretchGroup(root, "TitleGroup");
        GameObject gameOverGroup = GetOrCreateStretchGroup(root, "GameOverGroup");

        Transform title = root.Find("Title");
        if (title != null)
        {
            title.SetParent(titleGroup.transform, true);
            ConfigureTitleImage(title.gameObject);
        }

        Transform gameOver = root.Find("GameOver");
        if (gameOver != null)
        {
            gameOver.SetParent(gameOverGroup.transform, true);
        }

        CreateTmpLabel(titleGroup.transform, "TapToStart", "TAP TO START", 28f, new Vector2(0f, -200f));
        CreateTmpLabel(titleGroup.transform, "TitleHighScore", "BEST: 0", 22f, new Vector2(0f, 200f));
        CreateTmpLabel(root, "GetReady", "GET READY", 36f, new Vector2(0f, 40f));
        CreateTmpLabel(root, "GetReadyCountdown", "3", 52f, new Vector2(0f, -180f));

        titleGroup.SetActive(true);
        gameOverGroup.SetActive(false);
        root.Find("GetReady")?.gameObject.SetActive(false);
        root.Find("GetReadyCountdown")?.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return true;
    }

    private static GameObject GetOrCreateStretchGroup(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject group = new GameObject(name, typeof(RectTransform));
        group.transform.SetParent(parent, false);
        group.layer = parent.gameObject.layer;

        RectTransform rt = group.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return group;
    }

    private static void ConfigureTitleImage(GameObject title)
    {
        Image image = title.GetComponent<Image>();
        if (image != null)
        {
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
    }

    private static void CreateTmpLabel(Transform parent, string name, string text, float fontSize, Vector2 anchoredPos)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return;
        }

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(400f, 70f);
        rt.anchoredPosition = anchoredPos;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        ApplyFlappyFont(tmp);
    }

    private static void ApplyFlappyFont(TextMeshProUGUI tmp)
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/FlappyBirdFont.asset");
        if (font != null)
        {
            tmp.font = font;
        }
    }
}
#endif
