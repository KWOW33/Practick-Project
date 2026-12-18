using UnityEngine;

/// <summary>Q inspects a small tool in hand and puts it back on its display.</summary>
public sealed class DemoPickup : MonoBehaviour
{
    public float distance = 5f;
    public float heldScale = 1f;
    private static DemoPickup held;
    private static int returnedFrame=-1;
    private float strike=-1;
    private string reading="";
    public static void Swing(){
        if(held && held.name.Contains("Carpenter")) held.strike=Time.time;
    }
    private Transform player;
    private Transform originalParent;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Vector3 originalScale;
    private Collider[] colliders;
    private bool[] previous;

    private void Awake()
    {
        var visitor = GameObject.Find("Player - walkthrough");
        if (visitor != null) player = visitor.transform;
        colliders = GetComponentsInChildren<Collider>(true);
    }

    private void Update()
    {
        if(held==this && name.Contains("Carpenter")){
            float t=Mathf.Clamp01((Time.time-strike)/.32f);
            transform.localRotation=Quaternion.Euler(15+62*Mathf.Sin(t*Mathf.PI),-15,0);
        }
        if(held==this && name.Contains("measuring tape")&&Input.GetMouseButtonDown(0)){
            var cam=Camera.main;
            if(cam) reading=Physics.Raycast(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)),out var hit,100,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                ? "Дальность от камеры  "+hit.distance.ToString("F2")+" м" : "Вне диапазона";
        }
        if (!Input.GetKeyDown(KeyCode.Q) || returnedFrame==Time.frameCount) return;
        if (held == this) { PutBack(); return; }
        if (held != null || player == null || Camera.main == null ||
            Vector3.Distance(player.position, transform.position) > distance ||
            !DemoAim.LookingAt(transform, 8f)) return;
        originalParent = transform.parent;
        originalPosition = transform.position;
        originalRotation = transform.rotation;
        originalScale = transform.localScale;
        transform.SetParent(Camera.main.transform, false);
        transform.localPosition = new Vector3(.32f, -.25f, 1.15f);
        transform.localRotation = Quaternion.Euler(15f, -15f, 0f);
        transform.localScale = originalScale * heldScale;
        previous=new bool[colliders.Length];
        for(int i=0;i<colliders.Length;i++)if(colliders[i]){previous[i]=colliders[i].enabled;colliders[i].enabled=false;}
        held = this;
    }

    private void PutBack()
    {
        transform.SetParent(originalParent, true);
        transform.SetPositionAndRotation(originalPosition, originalRotation);
        transform.localScale = originalScale;
        for(int i=0;i<colliders.Length;i++)if(colliders[i])colliders[i].enabled=previous[i];
        returnedFrame=Time.frameCount; held = null;reading="";
    }

    private void OnDisable()
    {
        if (held == this) PutBack();
    }

    private void OnGUI()
    {
        if(held==this && name.Contains("measuring tape"))GUI.Label(new Rect(16,144,550,28),"ЛКМ — замер    "+reading);
        if (held == this)
            GUI.Label(new Rect(16, 108, 580, 28), "Q — положить инструмент обратно");
        else if (held == null && player != null && Vector3.Distance(player.position, transform.position) <= distance &&
                 DemoAim.LookingAt(transform, 8f))
            GUI.Label(new Rect(16, 108, 580, 28), "Q — взять / осмотреть: " + name);
    }
}
