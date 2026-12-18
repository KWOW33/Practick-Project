using UnityEngine;

/// <summary>Small demonstration of a moving, separately named construction part.</summary>
public sealed class DemoMovePart : MonoBehaviour
{
    public Vector3 localDisplacement = new Vector3(0f, -.2f, 0f);
    public float duration = .35f;
    private Vector3 start;
    private float progress;
    private void Awake() { start = transform.localPosition; }
    private void OnGUI(){
        if(DemoAim.LookingAt(transform,6f))GUI.Label(new Rect(16,174,540,26),"ЛКМ   Удар по клину / возврат");
    }
    private void Update()
    {
        if ((Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E)) && Camera.main != null)
        {
            if (DemoAim.LookingAt(transform, 7f))
            {
                DemoPickup.Swing();
                progress = progress > .5f ? 0f : 1f;
                var sound = GetComponent<AudioSource>();
                if (sound != null && sound.clip != null) sound.PlayOneShot(sound.clip);
            }
        }
        transform.localPosition = Vector3.Lerp(transform.localPosition,
            start + localDisplacement * progress, Time.deltaTime / Mathf.Max(.01f, duration));
    }
}
