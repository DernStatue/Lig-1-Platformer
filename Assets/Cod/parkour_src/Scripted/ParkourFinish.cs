using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class ParkourFinish : MonoBehaviour
{
    public UnityEvent onCourseCompleted;
    private bool completed;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (completed || !other.CompareTag("Player")) return;
        completed = true;
        Debug.Log("Parkour course completed!");
        onCourseCompleted?.Invoke();
    }
}
