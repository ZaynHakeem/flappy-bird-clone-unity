using UnityEngine;

public class MovePipe : MonoBehaviour
{
    [SerializeField] private float _fallbackSpeed = 0.65f;
    [SerializeField] private float _despawnX = -3f;

    private bool _active;

    public void Activate()
    {
        _active = true;
    }

    private void OnEnable()
    {
        _active = true;
    }

    private void OnDisable()
    {
        _active = false;
    }

    private void Update()
    {
        if (!_active)
        {
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        float speed = GameManager.Instance != null ? GameManager.Instance.PipeSpeed : _fallbackSpeed;
        transform.position += Vector3.left * speed * Time.deltaTime;

        if (transform.position.x <= _despawnX)
        {
            PipeSpawner spawner = FindFirstObjectByType<PipeSpawner>();
            if (spawner != null)
            {
                spawner.ReturnToPool(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
