using UnityEngine;

public class ManageTimer : MonoBehaviour
{
    [SerializeField] private Timer timer;
    [SerializeField] private bool start;

    [Header("Finish")]
    [SerializeField] private Elevator finishElevator;
    [SerializeField] private EndScreen endScreen;
    [SerializeField] private Collider doorWall;

    [Header("Close Door Only")]
    [SerializeField] private bool closeDoorOnly;
    [SerializeField] private ElevatorDropFloor drop;

    private void OnTriggerEnter(Collider other)
    {
        // A thrown tool crossing a gate must never start or finish a run.
        if (!other.CompareTag("Player") || other.attachedRigidbody == null ||
            !other.attachedRigidbody.TryGetComponent<PlayerMovement>(out _))
            return;

        if (closeDoorOnly)
        {
            finishElevator.startDoorMovement = true;
            doorWall.isTrigger = false;
            drop.StartMove();
        }
        else
        {
            if (start)
            {
                timer.StartTimer();
            }
            else
            {
                if(endScreen.levelComplete) return;
                timer.StopTimer();
                doorWall.isTrigger = false;
                endScreen.StartEndScreen(finishElevator,other.attachedRigidbody);
            }
        }
    }
}
