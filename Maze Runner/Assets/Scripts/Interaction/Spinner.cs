using UnityEngine;

public class Spinner : MonoBehaviour
{
    [SerializeField] float spinSpeed = 90f;
    [SerializeField] float bobHeight = 0.1f;
    [SerializeField] float bobSpeed = 2f;

    Vector3 startPosition;

    void Awake()
    {
        startPosition = transform.localPosition;
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.localPosition = startPosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }
}
