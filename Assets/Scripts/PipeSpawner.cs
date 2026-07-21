using System.Collections.Generic;
using UnityEngine;

public class PipeSpawner : MonoBehaviour
{
    [SerializeField] private float _maxTime = 1.5f;
    [SerializeField] private float _heightRange = 0.45f;
    [SerializeField] private GameObject _pipe;
    [SerializeField] private int _poolSize = 6;

    private float _timer;
    private bool _isSpawning;
    private readonly List<GameObject> _pool = new List<GameObject>();
    private readonly List<GameObject> _active = new List<GameObject>();

    private void Awake()
    {
        WarmPool();
    }

    private void Update()
    {
        if (!_isSpawning || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
        {
            return;
        }

        float interval = GameManager.Instance.SpawnInterval > 0f
            ? GameManager.Instance.SpawnInterval
            : _maxTime;

        _timer += Time.deltaTime;
        if (_timer >= interval)
        {
            SpawnPipe();
            _timer = 0f;
        }
    }

    public void BeginSpawning()
    {
        _isSpawning = true;
        _timer = 0f;
        SpawnPipe();
    }

    public void ClearAllPipes()
    {
        _isSpawning = false;
        _timer = 0f;

        for (int i = _active.Count - 1; i >= 0; i--)
        {
            ReturnToPool(_active[i]);
        }

        _active.Clear();
    }

    private void WarmPool()
    {
        if (_pipe == null)
        {
            return;
        }

        for (int i = 0; i < _poolSize; i++)
        {
            GameObject pipe = Instantiate(_pipe, transform);
            pipe.SetActive(false);
            _pool.Add(pipe);
        }
    }

    private void SpawnPipe()
    {
        if (_pipe == null)
        {
            return;
        }

        GameObject pipe = GetFromPool();
        Vector3 spawnPos = transform.position + new Vector3(0f, Random.Range(-_heightRange, _heightRange), 0f);
        pipe.transform.position = spawnPos;
        pipe.transform.rotation = Quaternion.identity;
        pipe.SetActive(true);

        PipeIncreaseScore scoreTrigger = pipe.GetComponent<PipeIncreaseScore>();
        if (scoreTrigger != null)
        {
            scoreTrigger.ResetScoreFlag();
        }

        MovePipe mover = pipe.GetComponent<MovePipe>();
        if (mover != null)
        {
            mover.Activate();
        }

        if (!_active.Contains(pipe))
        {
            _active.Add(pipe);
        }
    }

    private GameObject GetFromPool()
    {
        for (int i = 0; i < _pool.Count; i++)
        {
            if (!_pool[i].activeInHierarchy)
            {
                return _pool[i];
            }
        }

        GameObject pipe = Instantiate(_pipe, transform);
        pipe.SetActive(false);
        _pool.Add(pipe);
        return pipe;
    }

    public void ReturnToPool(GameObject pipe)
    {
        if (pipe == null)
        {
            return;
        }

        pipe.SetActive(false);
        pipe.transform.SetParent(transform);
        _active.Remove(pipe);

        if (!_pool.Contains(pipe))
        {
            _pool.Add(pipe);
        }
    }
}
