using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum GameState
{
    Title,
    GetReady,
    Playing,
    Paused,
    ResumeCountdown,
    GameOver
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("UI")]
    [SerializeField] private GameObject _GameOverCanvas;
    [SerializeField] private GameObject _scoreCanvas;

    [Header("Difficulty")]
    [SerializeField] private float _basePipeSpeed = 0.65f;
    [SerializeField] private float _maxPipeSpeed = 1.35f;
    [SerializeField] private float _baseSpawnInterval = 1.5f;
    [SerializeField] private float _minSpawnInterval = 0.85f;
    [SerializeField] private int _scorePerDifficultyStep = 5;

    [Header("Death Polish")]
    [SerializeField] private float _hitStopDuration = 0.08f;
    [SerializeField] private float _hitStopScale = 0.15f;
    [SerializeField] private float _gameOverUiDelay = 0.35f;

    [Header("Countdown")]
    [SerializeField] private float _countdownStepDuration = 0.85f;
    [SerializeField] private float _goHoldDuration = 0.35f;

    private GameObject _title;
    private GameObject _gameOverImage;
    private GameObject _playButton;
    private GameObject _titleGroup;
    private GameObject _gameOverGroup;
    private GameObject _pauseGroup;
    private GameObject _getReadyLabel;
    private GameObject _countdownLabel;
    private GameObject _tapToStartLabel;
    private GameObject _titleHighScoreLabel;
    private GameObject _newBestLabel;
    private GameObject _medalImage;
    private GameObject _finalScoreLabel;
    private Image _flashImage;

    private FlyBehaviour _bird;
    private PipeSpawner _pipeSpawner;
    private Coroutine _gameOverRoutine;
    private Coroutine _countdownRoutine;

    public GameState State { get; private set; }
    public bool IsPlaying => State == GameState.Playing;
    public bool IsGameOver => State == GameState.GameOver;
    public bool IsPaused => State == GameState.Paused;
    public bool IsOnTitleOrReady => State == GameState.Title || State == GameState.GetReady;
    public float PipeSpeed { get; private set; }
    public float SpawnInterval { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (_GameOverCanvas == null)
        {
            _GameOverCanvas = GameObject.Find("GameOverCanvas");
        }

        if (_scoreCanvas == null)
        {
            _scoreCanvas = GameObject.Find("ScoreCanvas");
        }

        _bird = FindFirstObjectByType<FlyBehaviour>();
        _pipeSpawner = FindFirstObjectByType<PipeSpawner>();

        CacheUiReferences();
        EnsureRuntimeUi();
        ResetDifficulty();
        SetState(GameState.Title);
    }

    private void Start()
    {
        RefreshTitleHighScore();
        if (_tapToStartLabel != null)
        {
            StartCoroutine(PulseTapToStart());
        }
    }

    private void RefreshTitleHighScore()
    {
        if (_titleHighScoreLabel == null)
        {
            return;
        }

        TextMeshProUGUI tmp = _titleHighScoreLabel.GetComponent<TextMeshProUGUI>();
        if (tmp == null)
        {
            return;
        }

        int best = Score.Instance != null ? Score.Instance.HighScore : PlayerPrefs.GetInt("HighScore", 0);
        tmp.text = "BEST: " + best;
    }

    private IEnumerator PulseTapToStart()
    {
        TextMeshProUGUI tmp = _tapToStartLabel.GetComponent<TextMeshProUGUI>();
        if (tmp == null)
        {
            yield break;
        }

        while (true)
        {
            if (_tapToStartLabel.activeInHierarchy)
            {
                float a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.5f));
                Color c = tmp.color;
                c.a = a;
                tmp.color = c;
            }

            yield return null;
        }
    }

    private void Update()
    {
        if (WasEscapePressed())
        {
            if (State == GameState.Playing)
            {
                PauseGame();
                return;
            }

            if (State == GameState.Paused)
            {
                BeginResumeCountdown();
                return;
            }
        }

        if (State != GameState.Title && State != GameState.GetReady && State != GameState.GameOver)
        {
            return;
        }

        // Allow tap-to-start / restart without requiring the Play button.
        if (WasWorldTapPressed())
        {
            OnPlayButtonPressed();
        }
    }

    private void CacheUiReferences()
    {
        if (_GameOverCanvas == null)
        {
            return;
        }

        Transform root = _GameOverCanvas.transform;
        _title = root.Find("Title")?.gameObject;
        _gameOverImage = root.Find("GameOver")?.gameObject;
        _playButton = root.Find("PlayButton")?.gameObject;
    }

    private void EnsureRuntimeUi()
    {
        if (_GameOverCanvas == null)
        {
            return;
        }

        Transform root = _GameOverCanvas.transform;

        _titleGroup = EnsureGroup(root, "TitleGroup");
        _gameOverGroup = EnsureGroup(root, "GameOverGroup");
        _pauseGroup = EnsurePauseGroup(root);

        if (_title != null && _title.transform.parent != _titleGroup.transform)
        {
            _title.transform.SetParent(_titleGroup.transform, true);
        }

        if (_gameOverImage != null && _gameOverImage.transform.parent != _gameOverGroup.transform)
        {
            _gameOverImage.transform.SetParent(_gameOverGroup.transform, true);
        }

        _tapToStartLabel = EnsureTmpLabel(_titleGroup.transform, "TapToStart", "TAP TO START", 28f, new Vector2(0f, -200f));
        _titleHighScoreLabel = EnsureTmpLabel(_titleGroup.transform, "TitleHighScore", "BEST: 0", 22f, new Vector2(0f, 200f));
        _getReadyLabel = EnsureTmpLabel(root, "GetReady", "GET READY", 36f, new Vector2(0f, 40f));
        _countdownLabel = EnsureTmpLabel(root, "GetReadyCountdown", "3", 52f, new Vector2(0f, -180f));
        _finalScoreLabel = EnsureTmpLabel(_gameOverGroup.transform, "FinalScore", "SCORE: 0", 28f, new Vector2(0f, -40f));
        _newBestLabel = EnsureTmpLabel(_gameOverGroup.transform, "NewBest", "NEW BEST!", 24f, new Vector2(0f, -90f));

        _medalImage = EnsureMedalImage(_gameOverGroup.transform);
        _flashImage = EnsureFlashOverlay(root);

        ApplyUiDefaults();
    }

    private GameObject EnsurePauseGroup(Transform root)
    {
        Transform existing = root.Find("PauseGroup");
        if (existing != null)
        {
            WirePauseButtons(existing);
            return existing.gameObject;
        }

        GameObject group = EnsureGroup(root, "PauseGroup");

        GameObject dim = new GameObject("PauseDim", typeof(RectTransform));
        dim.transform.SetParent(group.transform, false);
        RectTransform dimRt = dim.GetComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.55f);
        dimImage.raycastTarget = true;

        EnsureTmpLabel(group.transform, "PausedLabel", "PAUSED", 40f, new Vector2(0f, 60f));
        WirePauseButtons(group.transform);

        group.SetActive(false);
        return group;
    }

    private void WirePauseButtons(Transform pauseGroup)
    {
        EnsureTextButton(pauseGroup, "ResumeButton", "RESUME", new Vector2(0f, -20f), BeginResumeCountdown);
        EnsureTextButton(pauseGroup, "RestartButton", "RESTART", new Vector2(0f, -100f), RestartFromPause);
    }

    private void EnsureTextButton(Transform parent, string name, string label, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            Button existingButton = existing.GetComponent<Button>();
            if (existingButton != null)
            {
                existingButton.onClick.RemoveListener(BeginResumeCountdown);
                existingButton.onClick.RemoveListener(RestartFromPause);
                existingButton.onClick.AddListener(onClick);
            }

            return;
        }

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(220f, 56f);
        rt.anchoredPosition = anchoredPos;

        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
        bg.raycastTarget = true;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(onClick);

        GameObject textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 28f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        ApplyFlappyFont(tmp);
    }

    private void ApplyUiDefaults()
    {
        // TitleGroup layout is owned by the scene — edit it in the Hierarchy (Edit mode).
        SetUiSize(_gameOverImage, new Vector2(360f, 80f), new Vector2(0f, 80f));
        SetUiSize(_playButton, new Vector2(180f, 100f), new Vector2(0f, -300f));

        SetPreserveAspect(_title);
        SetPreserveAspect(_gameOverImage);
        SetPreserveAspect(_playButton);
        SetRaycast(_title, false);
        SetRaycast(_gameOverImage, false);
    }

    private static void SetRaycast(GameObject go, bool enabled)
    {
        if (go == null)
        {
            return;
        }

        Image image = go.GetComponent<Image>();
        if (image != null)
        {
            image.raycastTarget = enabled;
        }
    }

    private static void SetPreserveAspect(GameObject go)
    {
        if (go == null)
        {
            return;
        }

        Image image = go.GetComponent<Image>();
        if (image != null)
        {
            image.preserveAspect = true;
        }
    }

    private static void SetUiSize(GameObject go, Vector2 size, Vector2 anchoredPos)
    {
        if (go == null)
        {
            return;
        }

        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt == null)
        {
            return;
        }

        rt.localScale = Vector3.one;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;
    }

    private static GameObject EnsureGroup(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject group = new GameObject(name, typeof(RectTransform));
        group.transform.SetParent(parent, false);
        RectTransform rt = group.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return group;
    }

    private static void ReparentIfExists(GameObject child, Transform parent)
    {
        if (child != null)
        {
            child.transform.SetParent(parent, true);
        }
    }

    private GameObject EnsureTmpLabel(Transform parent, string name, string text, float fontSize, Vector2 anchoredPos)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return existing.gameObject;
        }

        // Fallback only — run Flappy Bird > Setup Editable Title UI to bake labels into the scene.
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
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

        return go;
    }

    private static void ApplyFlappyFont(TextMeshProUGUI tmp)
    {
        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        foreach (TMP_FontAsset candidate in fonts)
        {
            if (candidate != null && candidate.name.Contains("Flappy"))
            {
                tmp.font = candidate;
                break;
            }
        }
    }

    private GameObject EnsureMedalImage(Transform parent)
    {
        Transform existing = parent.Find("Medal");
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject go = new GameObject("Medal", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(96f, 96f);
        rt.anchoredPosition = new Vector2(-120f, -40f);

        Image image = go.AddComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        go.SetActive(false);
        return go;
    }

    private Image EnsureFlashOverlay(Transform parent)
    {
        Transform existing = parent.Find("FlashOverlay");
        if (existing != null)
        {
            return existing.GetComponent<Image>();
        }

        GameObject go = new GameObject("FlashOverlay", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.SetAsLastSibling();
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image image = go.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0f);
        image.raycastTarget = false;
        return image;
    }

    public void SetState(GameState newState)
    {
        State = newState;
        ApplyUiForState();
        Time.timeScale = newState == GameState.Playing ? 1f : 0f;
    }

    private void ApplyUiForState()
    {
        bool title = State == GameState.Title;
        bool getReady = State == GameState.GetReady;
        bool playing = State == GameState.Playing;
        bool paused = State == GameState.Paused;
        bool resumeCountdown = State == GameState.ResumeCountdown;
        bool gameOver = State == GameState.GameOver;
        bool showOverlayCanvas = !playing;

        if (_GameOverCanvas != null)
        {
            _GameOverCanvas.SetActive(showOverlayCanvas);
        }

        if (_scoreCanvas != null)
        {
            _scoreCanvas.SetActive(playing || gameOver || paused || resumeCountdown);
        }

        if (_titleGroup != null)
        {
            _titleGroup.SetActive(title);
        }

        if (_gameOverGroup != null)
        {
            _gameOverGroup.SetActive(gameOver);
        }

        if (_pauseGroup != null)
        {
            _pauseGroup.SetActive(paused);
        }

        if (_getReadyLabel != null)
        {
            _getReadyLabel.SetActive(getReady);
        }

        if (_countdownLabel != null)
        {
            _countdownLabel.SetActive(getReady || resumeCountdown);
        }

        if (_tapToStartLabel != null)
        {
            _tapToStartLabel.SetActive(title);
        }

        if (_playButton != null)
        {
            _playButton.SetActive(gameOver);
        }

        if (title)
        {
            RefreshTitleHighScore();
        }
    }

    public void BeginGetReady()
    {
        if (State != GameState.Title && State != GameState.Paused)
        {
            return;
        }

        ResetDifficulty();
        StopCountdown();
        SetState(GameState.GetReady);
        _countdownRoutine = StartCoroutine(RunCountdown(includeGo: true, thenEnterFreshRun: true));
    }

    private IEnumerator RunCountdown(bool includeGo, bool thenEnterFreshRun)
    {
        string[] steps = includeGo
            ? new[] { "3", "2", "1", "GO!" }
            : new[] { "3", "2", "1" };

        GameState expected = includeGo ? GameState.GetReady : GameState.ResumeCountdown;

        foreach (string step in steps)
        {
            if (State != expected)
            {
                _countdownRoutine = null;
                yield break;
            }

            SetCountdownText(step);
            PunchCountdown();

            float hold = step == "GO!" ? _goHoldDuration : _countdownStepDuration;
            float elapsed = 0f;
            while (elapsed < hold && State == expected)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        if (State != expected)
        {
            _countdownRoutine = null;
            yield break;
        }

        _countdownRoutine = null;

        if (thenEnterFreshRun)
        {
            EnterPlaying();
        }
        else
        {
            EnterPlayingFromResume();
        }
    }

    private void SetCountdownText(string text)
    {
        if (_countdownLabel == null)
        {
            return;
        }

        TextMeshProUGUI tmp = _countdownLabel.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text = text;
        }
    }

    private void PunchCountdown()
    {
        if (_countdownLabel == null)
        {
            return;
        }

        StartCoroutine(PunchCountdownScale());
    }

    private IEnumerator PunchCountdownScale()
    {
        if (_countdownLabel == null)
        {
            yield break;
        }

        Transform t = _countdownLabel.transform;
        Vector3 baseScale = Vector3.one;
        float duration = 0.12f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(1.25f, 1f, elapsed / duration);
            t.localScale = baseScale * s;
            yield return null;
        }

        t.localScale = baseScale;
    }

    private void StopCountdown()
    {
        if (_countdownRoutine != null)
        {
            StopCoroutine(_countdownRoutine);
            _countdownRoutine = null;
        }
    }

    public void EnterPlaying()
    {
        if (State != GameState.GetReady && State != GameState.Title)
        {
            return;
        }

        StopCountdown();
        ResetDifficulty();
        SetState(GameState.Playing);

        if (_pipeSpawner != null)
        {
            _pipeSpawner.BeginSpawning();
        }
    }

    private void EnterPlayingFromResume()
    {
        if (State != GameState.ResumeCountdown)
        {
            return;
        }

        StopCountdown();
        SetState(GameState.Playing);
    }

    public void PauseGame()
    {
        if (State != GameState.Playing)
        {
            return;
        }

        StopCountdown();
        SetState(GameState.Paused);
    }

    public void BeginResumeCountdown()
    {
        if (State != GameState.Paused)
        {
            return;
        }

        StopCountdown();
        SetState(GameState.ResumeCountdown);
        _countdownRoutine = StartCoroutine(RunCountdown(includeGo: false, thenEnterFreshRun: false));
    }

    public void RestartFromPause()
    {
        if (State != GameState.Paused)
        {
            return;
        }

        StopCountdown();

        if (_pipeSpawner != null)
        {
            _pipeSpawner.ClearAllPipes();
        }

        if (_bird != null)
        {
            _bird.ResetBird();
        }

        if (Score.Instance != null)
        {
            Score.Instance.ResetScore();
        }

        ResetDifficulty();
        BeginGetReady();
    }

    public void NotifyScoreChanged(int score)
    {
        if (!IsPlaying)
        {
            return;
        }

        int steps = score / Mathf.Max(1, _scorePerDifficultyStep);
        float t = Mathf.Clamp01(steps / 10f);
        PipeSpeed = Mathf.Lerp(_basePipeSpeed, _maxPipeSpeed, t);
        SpawnInterval = Mathf.Lerp(_baseSpawnInterval, _minSpawnInterval, t);
    }

    private void ResetDifficulty()
    {
        PipeSpeed = _basePipeSpeed;
        SpawnInterval = _baseSpawnInterval;
    }

    public void GameOver()
    {
        if (State == GameState.GameOver || State == GameState.Title)
        {
            return;
        }

        StopCountdown();

        if (_gameOverRoutine != null)
        {
            StopCoroutine(_gameOverRoutine);
        }

        _gameOverRoutine = StartCoroutine(GameOverSequence());
    }

    private IEnumerator GameOverSequence()
    {
        State = GameState.GameOver;

        if (_pauseGroup != null)
        {
            _pauseGroup.SetActive(false);
        }

        if (_countdownLabel != null)
        {
            _countdownLabel.SetActive(false);
        }

        if (_getReadyLabel != null)
        {
            _getReadyLabel.SetActive(false);
        }

        // Hit-stop.
        Time.timeScale = _hitStopScale;
        float hitElapsed = 0f;
        while (hitElapsed < _hitStopDuration)
        {
            hitElapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = 1f;

        if (_bird != null)
        {
            _bird.PlayDeathFall();
        }

        StartCoroutine(FlashScreen());

        float delay = 0f;
        while (delay < _gameOverUiDelay)
        {
            delay += Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = 0f;
        ShowGameOverUi();
        _gameOverRoutine = null;
    }

    private IEnumerator FlashScreen()
    {
        if (_flashImage == null)
        {
            yield break;
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.12f;
            float a = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.35f;
            _flashImage.color = new Color(1f, 1f, 1f, a);
            yield return null;
        }

        _flashImage.color = new Color(1f, 1f, 1f, 0f);
    }

    private void ShowGameOverUi()
    {
        if (_GameOverCanvas != null)
        {
            _GameOverCanvas.SetActive(true);
        }

        if (_titleGroup != null)
        {
            _titleGroup.SetActive(false);
        }

        if (_gameOverGroup != null)
        {
            _gameOverGroup.SetActive(true);
        }

        if (_pauseGroup != null)
        {
            _pauseGroup.SetActive(false);
        }

        if (_getReadyLabel != null)
        {
            _getReadyLabel.SetActive(false);
        }

        if (_countdownLabel != null)
        {
            _countdownLabel.SetActive(false);
        }

        if (_playButton != null)
        {
            _playButton.SetActive(true);
        }

        if (_scoreCanvas != null)
        {
            _scoreCanvas.SetActive(true);
        }

        int score = Score.Instance != null ? Score.Instance.CurrentScore : 0;
        bool isNewBest = Score.Instance != null && Score.Instance.WasNewBestThisRun;

        if (_finalScoreLabel != null)
        {
            TextMeshProUGUI tmp = _finalScoreLabel.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = "SCORE: " + score;
            }
        }

        if (_newBestLabel != null)
        {
            _newBestLabel.SetActive(isNewBest);
        }

        UpdateMedal(score);
    }

    private void UpdateMedal(int score)
    {
        if (_medalImage == null)
        {
            return;
        }

        Image image = _medalImage.GetComponent<Image>();
        if (image == null)
        {
            return;
        }

        Sprite medal = null;
        string[] candidates;

        if (score >= 100)
        {
            candidates = new[] { "Sprites_70", "Sprites_48", "Sprites_47" };
        }
        else if (score >= 50)
        {
            candidates = new[] { "Sprites_48", "Sprites_47" };
        }
        else if (score >= 25)
        {
            candidates = new[] { "Sprites_47", "Sprites_48" };
        }
        else if (score >= 10)
        {
            candidates = new[] { "Sprites_47" };
        }
        else
        {
            _medalImage.SetActive(false);
            return;
        }

        foreach (string suffix in candidates)
        {
            medal = FindSpriteBySuffix(suffix);
            if (medal != null)
            {
                break;
            }
        }

        if (medal == null)
        {
            _medalImage.SetActive(false);
            return;
        }

        image.sprite = medal;
        _medalImage.SetActive(true);

        int bestMedal = PlayerPrefs.GetInt("BestMedal", 0);
        int tier = score >= 100 ? 4 : score >= 50 ? 3 : score >= 25 ? 2 : 1;
        if (tier > bestMedal)
        {
            PlayerPrefs.SetInt("BestMedal", tier);
            PlayerPrefs.Save();
        }
    }

    private static Sprite FindSpriteBySuffix(string suffix)
    {
        Sprite[] sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        foreach (Sprite sprite in sprites)
        {
            if (sprite != null && sprite.name.EndsWith(suffix))
            {
                return sprite;
            }
        }

        return null;
    }

    public void OnPlayButtonPressed()
    {
        if (State == GameState.GameOver)
        {
            SoftRestart();
            return;
        }

        if (State == GameState.Title)
        {
            BeginGetReady();
            return;
        }

        if (State == GameState.GetReady)
        {
            EnterPlaying();
        }
    }

    public void SoftRestart()
    {
        if (_gameOverRoutine != null)
        {
            StopCoroutine(_gameOverRoutine);
            _gameOverRoutine = null;
        }

        StopCountdown();
        Time.timeScale = 1f;

        if (_pipeSpawner != null)
        {
            _pipeSpawner.ClearAllPipes();
        }

        if (_bird != null)
        {
            _bird.ResetBird();
        }

        if (Score.Instance != null)
        {
            Score.Instance.ResetScore();
        }

        ResetDifficulty();

        if (_flashImage != null)
        {
            _flashImage.color = new Color(1f, 1f, 1f, 0f);
        }

        SetState(GameState.Title);
    }

    private static bool WasEscapePressed()
    {
        return UnityEngine.InputSystem.Keyboard.current != null &&
               UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
    }

    private static bool WasWorldTapPressed()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
        {
            // Still allow Space.
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                return true;
            }

            return false;
        }

        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            return true;
        }

        if (UnityEngine.InputSystem.Mouse.current != null &&
            UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }

        if (UnityEngine.InputSystem.Touchscreen.current != null &&
            UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }
}
