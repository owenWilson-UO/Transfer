using UnityEngine;
using System.Linq;

public class PsylinkInteractableObject : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PsylinkThrowable pt;
    [SerializeField] private Transform b;
    private Vector3 a;

    [Header("Settings")]
    [SerializeField] private float speed = 10f;
    public bool isMoving {  get; private set; }

    private void Start()
    {
        a = transform.position;
    }

    private void Update()
    {
        bool isActive = pt.activePsylinks.Any(item => item.obj == gameObject);
        Vector3 target = isActive ? b.position : a;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        
        isMoving = Vector3.Distance(transform.position, target) > 0.01f;
    }
}
