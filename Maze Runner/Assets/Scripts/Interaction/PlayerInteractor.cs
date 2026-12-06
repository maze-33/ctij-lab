using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] Transform viewPoint;
    [SerializeField] float range = 3f;
    [SerializeField] KeyCode interactKey = KeyCode.E;

    public IInteractable Current { get; private set; }

    void Awake()
    {
        if (viewPoint == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) viewPoint = cam.transform;
        }
    }

    void OnDisable()
    {
        Current = null;
    }

    void Update()
    {
        Current = null;

        Ray ray = new Ray(viewPoint.position, viewPoint.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Collide))
        {
            Current = hit.collider.GetComponentInParent<IInteractable>();
        }

        if (Current != null && Input.GetKeyDown(interactKey)) Current.Interact(gameObject);
    }
}
