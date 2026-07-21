using System.Collections.Generic;
using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] private float _speedMultiplier = 0.25f;
    [SerializeField] private float _fallbackSpeed = 0.65f;
    [SerializeField] private int _segmentCount = 4;

    private readonly List<Segment> _segments = new List<Segment>();
    private Camera _camera;

    private struct Segment
    {
        public Transform Transform;
        public float Width;
    }

    private void Start()
    {
        _camera = Camera.main;
        SpriteRenderer primary = GetComponent<SpriteRenderer>();
        Sprite spriteA = primary != null && primary.sprite != null
            ? primary.sprite
            : FindSkySprite("Sprites_0");
        Sprite spriteB = FindSkySprite("Sprites_1");

        if (primary != null)
        {
            primary.drawMode = SpriteDrawMode.Simple;
            if (spriteA != null)
            {
                primary.sprite = spriteA;
            }
        }

        if (spriteA == null || spriteB == null)
        {
            return;
        }

        float y = transform.position.y;
        float z = transform.position.z;
        int sortingLayerId = primary != null ? primary.sortingLayerID : 0;
        int sortingOrder = primary != null ? primary.sortingOrder : 0;
        Material material = primary != null ? primary.sharedMaterial : null;

        var placements = new List<(Transform transform, Sprite sprite)>();
        placements.Add((transform, spriteA));

        for (int i = 1; i < _segmentCount; i++)
        {
            Sprite sprite = i % 2 == 1 ? spriteB : spriteA;
            GameObject segmentGo = new GameObject("SkySegment_" + i);
            segmentGo.transform.SetParent(transform.parent);

            SpriteRenderer renderer = segmentGo.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Simple;
            renderer.sortingLayerID = sortingLayerId;
            renderer.sortingOrder = sortingOrder;
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            placements.Add((segmentGo.transform, sprite));
        }

        float leftEdge = transform.position.x - spriteA.bounds.size.x * 0.5f;
        _segments.Clear();

        foreach ((Transform segmentTransform, Sprite sprite) in placements)
        {
            float width = sprite.bounds.size.x;
            float centerX = leftEdge + width * 0.5f;
            segmentTransform.position = new Vector3(centerX, y, z);
            leftEdge += width;

            _segments.Add(new Segment
            {
                Transform = segmentTransform,
                Width = width
            });
        }
    }

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
        {
            return;
        }

        if (_segments.Count == 0)
        {
            return;
        }

        float baseSpeed = GameManager.Instance.PipeSpeed > 0f
            ? GameManager.Instance.PipeSpeed
            : _fallbackSpeed;

        Vector3 delta = Vector3.left * baseSpeed * _speedMultiplier * Time.deltaTime;
        foreach (Segment segment in _segments)
        {
            segment.Transform.position += delta;
        }

        float recycleLeftX = GetRecycleLeftX();
        foreach (Segment segment in _segments)
        {
            float right = segment.Transform.position.x + segment.Width * 0.5f;
            if (right >= recycleLeftX)
            {
                continue;
            }

            float rightmostRight = GetRightmostRight();
            float newCenterX = rightmostRight + segment.Width * 0.5f;
            segment.Transform.position = new Vector3(
                newCenterX,
                segment.Transform.position.y,
                segment.Transform.position.z);
        }
    }

    private float GetRecycleLeftX()
    {
        if (_camera == null)
        {
            _camera = Camera.main;
        }

        if (_camera == null)
        {
            return -3f;
        }

        float halfWidth = _camera.orthographicSize * _camera.aspect;
        return _camera.transform.position.x - halfWidth - 0.25f;
    }

    private float GetRightmostRight()
    {
        float rightmostRight = float.MinValue;
        foreach (Segment segment in _segments)
        {
            float right = segment.Transform.position.x + segment.Width * 0.5f;
            if (right > rightmostRight)
            {
                rightmostRight = right;
            }
        }

        return rightmostRight;
    }

    private static Sprite FindSkySprite(string suffix)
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
}
