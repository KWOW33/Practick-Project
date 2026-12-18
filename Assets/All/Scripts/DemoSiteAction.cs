using UnityEngine;

/// <summary>A small local demonstration for a separately modelled site part.</summary>
public sealed class DemoSiteAction : MonoBehaviour
{
    public Transform movingPart;
    public Vector3 localTravel;
    public Vector3 localRotation;
    public float interactionDistance = 3.5f;
    public bool toggle;
    public AudioClip startSound;
    public AudioClip loopSound;
    public string actionLabel = "использовать прибор";

    public DemoEffectToggle linked;
    private Transform player;
    private AudioSource audioSource;
    private AudioSource loopSource;
    private Vector3 origin;
    private Quaternion originRotation;
    private bool active;
    private float returnAt;

    private void Start()
    {
        actionLabel = name.Contains("bending") ? "перевести рычаг станка" : name.StartsWith("Hydraulic") ? "запустить пресс" : name.StartsWith("Office") ? "распечатать акт" :
            name.StartsWith("Mechanical") ? "проверить отскок" : name.StartsWith("Levelling") ? "повернуть винт" :
            name.Contains("bucket") ? "открыть / закрыть затвор" : "включить / выключить вибратор";
        var visitor = GameObject.Find("Player - walkthrough");
        if (visitor != null) player = visitor.transform;
        if (movingPart != null)
        {
            origin = movingPart.localPosition;
            originRotation = movingPart.localRotation;
        }
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.maxDistance = 14f;
        if (loopSound != null)
        {
            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.clip = loopSound;
            loopSource.loop = true;
            loopSource.playOnAwake = false;
            loopSource.spatialBlend = 1f;
            loopSource.maxDistance = 14f;
        }
    }

    private void Update()
    {
        if (player != null && Camera.main != null &&
            (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E)) &&
            Vector3.Distance(player.position, transform.position) <= interactionDistance)
        {
            if (DemoAim.LookingAt(transform, 8f))
            {
                active = toggle ? !active : true;
                if(linked) linked.SetActive(active);
                returnAt = Time.time + (name.StartsWith("Office") ? 2.4f : 1.1f);
                if (startSound != null) audioSource.PlayOneShot(startSound);
                if (loopSource != null)
                {
                    if (active) loopSource.Play(); else loopSource.Stop();
                }
            }
        }
        if (!toggle && active && Time.time >= returnAt){
            active=false;
            if(loopSource)loopSource.Stop();
            if(linked)linked.SetActive(false);
        }
        if (movingPart != null)
        {
            movingPart.localPosition = Vector3.Lerp(movingPart.localPosition,
                origin + (active ? localTravel : Vector3.zero), Time.deltaTime * 6f);
            if(active && linked) movingPart.localPosition += Vector3.right*(.003f*Mathf.Sin(Time.time*83));
            movingPart.localRotation = Quaternion.Slerp(movingPart.localRotation,
                originRotation * Quaternion.Euler(active ? localRotation : Vector3.zero), Time.deltaTime * 6f);
        }
    }

    private void OnGUI()
    {
        if (player != null && Vector3.Distance(player.position, transform.position) <= interactionDistance &&
            DemoAim.LookingAt(transform, 8f))
            GUI.Label(new Rect(16, 78, 580, 28), "E или ЛКМ — " + actionLabel);
    }
}
