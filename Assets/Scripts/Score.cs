using System.Collections;
using TMPro;
using UnityEngine;

public class Score : MonoBehaviour
{
    public static Score Instance;

    [SerializeField] private TextMeshProUGUI _CurrentScoreText;
    [SerializeField] private TextMeshProUGUI _HighScoreText;
    [SerializeField] private float _popScale = 1.35f;
    [SerializeField] private float _popDuration = 0.12f;

    private int _score;
    private int _highScore;
    private Vector3 _scoreBaseScale = Vector3.one;
    private Coroutine _popRoutine;
    private Color _defaultColor = Color.white;

    public int CurrentScore => _score;
    public int HighScore => _highScore;
    public bool WasNewBestThisRun { get; private set; }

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

        _highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (_CurrentScoreText != null)
        {
            _scoreBaseScale = _CurrentScoreText.transform.localScale;
            _defaultColor = _CurrentScoreText.color;
        }
    }

    private void Start()
    {
        RefreshUi();
    }

    public void UpdateScore()
    {
        _score++;
        RefreshUi();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.NotifyScoreChanged(_score);
        }

        bool isNewBest = _score > _highScore;
        if (isNewBest)
        {
            _highScore = _score;
            WasNewBestThisRun = true;
            PlayerPrefs.SetInt("HighScore", _highScore);
            PlayerPrefs.Save();
            FlashHighScore();
        }

        PlayScorePop();
    }

    public void ResetScore()
    {
        _score = 0;
        WasNewBestThisRun = false;
        RefreshUi();
    }

    private void RefreshUi()
    {
        if (_CurrentScoreText != null)
        {
            _CurrentScoreText.text = _score.ToString();
        }

        if (_HighScoreText != null)
        {
            _HighScoreText.text = _highScore.ToString();
        }
    }

    private void PlayScorePop()
    {
        if (_CurrentScoreText == null)
        {
            return;
        }

        if (_popRoutine != null)
        {
            StopCoroutine(_popRoutine);
        }

        _popRoutine = StartCoroutine(ScorePopRoutine());
    }

    private IEnumerator ScorePopRoutine()
    {
        Transform t = _CurrentScoreText.transform;
        float elapsed = 0f;

        while (elapsed < _popDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float n = Mathf.Clamp01(elapsed / _popDuration);
            float scale = Mathf.Lerp(_popScale, 1f, n);
            t.localScale = _scoreBaseScale * scale;
            yield return null;
        }

        t.localScale = _scoreBaseScale;
        _popRoutine = null;
    }

    private void FlashHighScore()
    {
        if (_CurrentScoreText == null)
        {
            return;
        }

        StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        _CurrentScoreText.color = Color.yellow;
        yield return new WaitForSecondsRealtime(0.15f);
        _CurrentScoreText.color = _defaultColor;
    }
}
