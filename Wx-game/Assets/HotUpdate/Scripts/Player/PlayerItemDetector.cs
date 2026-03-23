using UnityEngine;

public class PlayerItemDetector : MonoBehaviour
{
    public float detectRadius = 4f;
    public LayerMask itemLayer;

    private readonly Collider2D[] _buffer = new Collider2D[64];

    void Update()
    {
        int count = Physics2D.OverlapCircleNonAlloc(transform.position, detectRadius, _buffer, itemLayer);
        for (int i = 0; i < count; i++)
        {
            if (_buffer[i].CompareTag("ExpOrb"))
                _buffer[i].GetComponent<ItemAttractor>()?.StartMove();
            if (_buffer[i].CompareTag("HpItem"))
                _buffer[i].GetComponent<HpItemAttractor>()?.StartMove();
        }
    }
}
