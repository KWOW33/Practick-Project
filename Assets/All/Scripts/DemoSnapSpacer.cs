using UnityEngine;

/// <summary>Snaps the plastic spacer centre onto a prepared rebar demo point.</summary>
public sealed class DemoSnapSpacer : MonoBehaviour
{
    public Transform snapPoint;
    public Transform target;
    private Transform player;
    private Vector3 initialPosition;
    private bool attached;
    private void Start()
    {
        var visitor = GameObject.Find("Player - walkthrough");
        if (visitor != null) player = visitor.transform;
        initialPosition = transform.position;
    }
    private void Update()
    {
        if (!DemoAim.LookingAt(transform,7f) || player == null || target == null || snapPoint == null ||
            Vector3.Distance(player.position, transform.position) > 2.5f || !Input.GetKeyDown(KeyCode.E)) return;
        attached = !attached;
        transform.position = attached ? target.position + (transform.position - snapPoint.position) : initialPosition;
        var sound = GetComponent<AudioSource>();
        if (attached && sound != null && sound.clip != null) sound.PlayOneShot(sound.clip);
    }
    private void OnGUI()
    {
        if (DemoAim.LookingAt(transform,7f) && player != null && Vector3.Distance(player.position, transform.position) <= 2.5f)
            GUI.Label(new Rect(16, 108, 520, 28), "E — защёлкнуть / снять фиксатор арматуры");
    }
}
