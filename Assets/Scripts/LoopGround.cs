using UnityEngine;

public class LoopGround : MonoBehaviour
{
    [SerializeField] private float _fallbackSpeed = 0.65f;
    [SerializeField] private float _coverWidth = 6f;

    private SpriteRenderer _spriteRenderer;
    private float _tileWidth;
    private float _startX;

    private void Start()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _startX = transform.position.x;

        _tileWidth = _spriteRenderer.sprite != null
            ? _spriteRenderer.sprite.bounds.size.x
            : 1.68f;

        _spriteRenderer.size = new Vector2(_coverWidth, _spriteRenderer.size.y);
    }

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
        {
            return;
        }

        float speed = GameManager.Instance.PipeSpeed > 0f
            ? GameManager.Instance.PipeSpeed
            : _fallbackSpeed;

        transform.position += Vector3.left * speed * Time.deltaTime;

        if (transform.position.x <= _startX - _tileWidth)
        {
            transform.position += new Vector3(_tileWidth, 0f, 0f);
        }
    }
}
