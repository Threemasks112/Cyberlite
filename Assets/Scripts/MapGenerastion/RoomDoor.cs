using UnityEngine;

/// <summary>
/// An exit door inside a room prefab. Needs a Collider set to "Is Trigger".
/// </summary>
[RequireComponent(typeof(Collider))]
public class RoomDoor : MonoBehaviour
{
    [Tooltip("Blocking visual/collider shown while the door is sealed.")]
    [SerializeField] private GameObject barrier;

    [Tooltip("Optional visual shown while the door is open (glow, portal, etc.).")]
    [SerializeField] private GameObject openVisual;

    /// <summary>The room prefab this door leads to (null = sealed / unused).</summary>
    public Room Destination { get; private set; }

    public bool IsOpen => Destination != null;

    public void Setup(Room destination)
    {
        Destination = destination;
        if (barrier != null) barrier.SetActive(!IsOpen);
        if (openVisual != null) openVisual.SetActive(IsOpen);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsOpen || !other.CompareTag("Player")) return;
        if (MapGenerator.Instance != null)
            MapGenerator.Instance.TakeDoor(this);
    }
}
