using UnityEngine;

public class PipeIncreaseScore : MonoBehaviour
{
    private bool _scored;

    public void ResetScoreFlag()
    {
        _scored = false;
    }

    private void OnEnable()
    {
        _scored = false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_scored || !collision.CompareTag("Player"))
        {
            return;
        }

        if (Score.Instance == null)
        {
            return;
        }

        _scored = true;
        Score.Instance.UpdateScore();
    }
}
