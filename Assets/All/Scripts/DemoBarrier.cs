using UnityEngine;

public sealed class DemoBarrier : MonoBehaviour
{
    public Transform armPivot;
    public Transform player;
    public AudioSource effect;
    public float interactionDistance = 4.5f;
    private bool open;
    private float angle;

    private void OnGUI(){
        if(player && (transform.position-player.position).sqrMagnitude<interactionDistance*interactionDistance)
            GUI.Label(new Rect(16,72,560,30),"E   Шлагбаум");
    }
    private void Update()
    {
        if (armPivot == null || player == null) return;
        if (Input.GetKeyDown(KeyCode.E) && Vector3.Distance(player.position, transform.position) < interactionDistance)
        {
            open = !open;
            if (effect != null && effect.clip != null) effect.PlayOneShot(effect.clip);
        }
        angle = Mathf.MoveTowards(angle, open ? 76f : 0f, 48f * Time.deltaTime);
        armPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
