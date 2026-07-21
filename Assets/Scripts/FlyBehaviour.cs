using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class FlyBehaviour : MonoBehaviour
{
    [SerializeField] private float _velocity = 1.5f;
    [SerializeField] private float _rotationSpeed = 10f;
    [SerializeField] private float _maxUpAngle = 45f;
    [SerializeField] private float _maxDownAngle = -90f;
    [SerializeField] private float _idleBobAmplitude = 0.08f;
    [SerializeField] private float _idleBobSpeed = 2.5f;
    [SerializeField] private float _flapPunchScale = 1.12f;
    [SerializeField] private float _flapPunchDuration = 0.08f;

    private Rigidbody2D _rb;
    private Camera _camera;
    private Animator _animator;
    private Vector3 _startPosition;
    private Vector3 _baseScale;
    private bool _isDying;
    private float _idleTime;
    private Coroutine _punchRoutine;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
        _camera = Camera.main;
        _startPosition = transform.position;
        _baseScale = transform.localScale;
    }

    private void Start()
    {
        SetPhysicsEnabled(false);
    }

    private void Update()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        if (GameManager.Instance.State == GameState.ResumeCountdown ||
            GameManager.Instance.State == GameState.Paused)
        {
            return;
        }

        if (GameManager.Instance.IsOnTitleOrReady && !_isDying)
        {
            UpdateIdleBob();

            if (GameManager.Instance.State == GameState.GetReady && WasFlapPressed() && !IsPointerOverUi())
            {
                GameManager.Instance.EnterPlaying();
                DoFlap();
            }

            return;
        }

        if (!GameManager.Instance.IsPlaying || _isDying)
        {
            return;
        }

        if (IsPointerOverUi())
        {
            return;
        }

        if (WasFlapPressed())
        {
            DoFlap();
        }

        CheckCeiling();
    }

    private void FixedUpdate()
    {
        if (_rb == null || _isDying)
        {
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.IsPlaying)
        {
            float angle = Mathf.Clamp(_rb.linearVelocity.y * _rotationSpeed, _maxDownAngle, _maxUpAngle);
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
        else if (GameManager.Instance != null && GameManager.Instance.IsOnTitleOrReady)
        {
            transform.rotation = Quaternion.identity;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameOver || _isDying)
        {
            return;
        }

        if (!GameManager.Instance.IsPlaying)
        {
            return;
        }

        GameManager.Instance.GameOver();
    }

    private void UpdateIdleBob()
    {
        _idleTime += Time.unscaledDeltaTime;
        float y = _startPosition.y + Mathf.Sin(_idleTime * _idleBobSpeed) * _idleBobAmplitude;
        transform.position = new Vector3(_startPosition.x, y, _startPosition.z);

        if (_animator != null)
        {
            _animator.speed = 0.6f;
        }
    }

    private void DoFlap()
    {
        SetPhysicsEnabled(true);
        _rb.linearVelocity = Vector2.up * _velocity;

        if (_animator != null)
        {
            _animator.speed = 1.4f;
        }

        if (_punchRoutine != null)
        {
            StopCoroutine(_punchRoutine);
        }

        _punchRoutine = StartCoroutine(FlapPunch());
    }

    private IEnumerator FlapPunch()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / _flapPunchDuration;
            float scale = Mathf.Lerp(_flapPunchScale, 1f, t);
            transform.localScale = _baseScale * scale;
            yield return null;
        }

        transform.localScale = _baseScale;
        _punchRoutine = null;

        if (_animator != null && GameManager.Instance != null && GameManager.Instance.IsPlaying)
        {
            _animator.speed = 1f;
        }
    }

    public void PlayDeathFall()
    {
        _isDying = true;
        SetPhysicsEnabled(true);
        _rb.linearVelocity = Vector2.down * 1.5f;
        _rb.angularVelocity = -420f;

        if (_animator != null)
        {
            _animator.speed = 0f;
        }
    }

    public void ResetBird()
    {
        _isDying = false;
        if (_punchRoutine != null)
        {
            StopCoroutine(_punchRoutine);
            _punchRoutine = null;
        }

        transform.position = _startPosition;
        transform.rotation = Quaternion.identity;
        transform.localScale = _baseScale;
        _idleTime = 0f;

        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
        }

        SetPhysicsEnabled(false);

        if (_animator != null)
        {
            _animator.speed = 0.6f;
        }
    }

    private void SetPhysicsEnabled(bool enabled)
    {
        if (_rb == null)
        {
            return;
        }

        _rb.simulated = enabled;
        if (!enabled)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.bodyType = RigidbodyType2D.Kinematic;
        }
        else
        {
            _rb.bodyType = RigidbodyType2D.Dynamic;
        }
    }

    private void CheckCeiling()
    {
        if (_camera == null)
        {
            _camera = Camera.main;
        }

        if (_camera == null)
        {
            return;
        }

        float topBound = _camera.orthographicSize;
        if (transform.position.y >= topBound)
        {
            GameManager.Instance.GameOver();
        }
    }

    private bool WasFlapPressed()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }

    private bool IsPointerOverUi()
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            return EventSystem.current.IsPointerOverGameObject(Touchscreen.current.primaryTouch.touchId.ReadValue());
        }

        return EventSystem.current.IsPointerOverGameObject();
    }
}
