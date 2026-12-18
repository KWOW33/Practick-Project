using UnityEngine;

/// <summary>Small self-contained walkthrough controller for the demonstration scene.</summary>
[RequireComponent(typeof(CharacterController))]
public sealed class DemoWalkController : MonoBehaviour
{
    public Transform viewCamera;
    public GameObject avatar;
    public float walkSpeed = 4.5f;
    public float sprintSpeed = 7f;
    public float mouseSensitivity = 2f;
    private CharacterController body;
    private float pitch;
    private Transform watch;
    public void Observe(Transform machine){watch=machine;}
    private float verticalSpeed;
    private bool thirdPerson;
    private Animator walker;

    private void Awake()
    {
        body = GetComponent<CharacterController>();
        gameObject.layer=2; // Ignore Raycast for local aiming, keep physical collisions.
        if(avatar){
            walker=avatar.GetComponentInChildren<Animator>(true);
            foreach(var col in avatar.GetComponentsInChildren<Collider>(true)) col.enabled=false;
            foreach(var patrol in avatar.GetComponentsInChildren<DemoNpcPatrol>(true))patrol.enabled=false;
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            var locked = Cursor.lockState != CursorLockMode.Locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
        if (Input.GetKeyDown(KeyCode.V))
        {
            thirdPerson = !thirdPerson;
            if (avatar != null) avatar.SetActive(thirdPerson);
        }
        if (viewCamera == null) return;
        if(walker&&thirdPerson&&walker.isActiveAndEnabled&&walker.runtimeAnimatorController){
            var state=walker.GetCurrentAnimatorStateInfo(0);
            if(!state.loop&&state.normalizedTime>=.995f)walker.Play(state.fullPathHash,0,0);
        }
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(0f, Input.GetAxis("Mouse X") * mouseSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -72f, 72f);
        }
        float forward = Input.GetAxisRaw("Vertical");
        float sideways = Input.GetAxisRaw("Horizontal");
        if(watch){
            if(forward!=0||sideways!=0||Mathf.Abs(Input.GetAxis("Mouse X"))+Mathf.Abs(Input.GetAxis("Mouse Y"))>.12f)watch=null;
            else{
                var look=watch.position+watch.forward*2.7f+Vector3.up*.39f-transform.position-Vector3.up*1.58f;
                transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(look,Vector3.up));
                pitch=Mathf.Atan2(-look.y,Vector3.ProjectOnPlane(look,Vector3.up).magnitude)*Mathf.Rad2Deg;
            }
        }
        var move = Vector3.ClampMagnitude(transform.forward * forward + transform.right * sideways, 1f);
        if(walker && thirdPerson)walker.speed=move.magnitude*(Input.GetKey(KeyCode.LeftShift)?1.75f:1.15f);
        if (body.isGrounded && verticalSpeed < 0f) verticalSpeed = -1f;
        if(transform.position.y < -2) verticalSpeed=0;
        verticalSpeed += Physics.gravity.y * Time.deltaTime;
        body.Move((move * (Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : walkSpeed) +
                   Vector3.up * verticalSpeed) * Time.deltaTime);
        var eye = transform.position + Vector3.up * 1.58f;
        var aim = Quaternion.Euler(pitch, transform.eulerAngles.y, 0f);
        var desired = thirdPerson ? eye - aim * Vector3.forward * 3.2f + Vector3.up * .35f : eye;
        if (thirdPerson && Physics.SphereCast(eye,.12f,(desired-eye).normalized,out RaycastHit hit,(desired-eye).magnitude,Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            desired = eye + (desired-eye).normalized * Mathf.Max(0,hit.distance-.05f);
        viewCamera.position = desired;
        viewCamera.rotation = aim;
    }

    public void ResetAfterVisit(float angle=0){verticalSpeed=0;pitch=angle;watch=null;}
    private void OnGUI()
    {
        GUI.Label(new Rect(16, 14, 850, 40), "WASD — движение   Shift — быстрее   V — камера   E — объекты   Q — взять   ЛКМ — приборы   Esc — курсор");
        if (Cursor.lockState == CursorLockMode.Locked)
            GUI.Label(new Rect(Screen.width / 2f - 4f, Screen.height / 2f - 10f, 20f, 20f), "+");
    }
}
