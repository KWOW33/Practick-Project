using UnityEngine;

public sealed class SiteWalk : MonoBehaviour
{
    private const float EyeHeight = 1.65f;
    private Camera view;
    private CharacterController player;
    private Vector3 savedPosition;
    private Quaternion savedRotation;
    private bool savedOrthographic;
    private float yaw, pitch, fall;

    public void Begin(Camera camera, Vector3 spawn)
    {
        if (camera == null || enabled) return;
        view = camera;
        savedPosition = camera.transform.position;
        savedRotation = camera.transform.rotation;
        savedOrthographic = camera.orthographic;
        var avatar = new GameObject("Site visitor");
        avatar.transform.position = spawn;
        player = avatar.AddComponent<CharacterController>();
        player.height = 1.8f;
        player.radius = .34f;
        player.center = Vector3.up * .9f;
        player.stepOffset = .29f;
        yaw = -38f;
        pitch = 0;
        fall = 0;
        camera.orthographic = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        enabled = true;
        PositionCamera();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            enabled = false;
            return;
        }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (!Input.GetMouseButtonDown(0)) return;
            Cursor.lockState = CursorLockMode.Locked;
        }
        yaw += Input.GetAxisRaw("Mouse X") * 2f;
        pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2f, -78f, 78f);
        float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        float z = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
        Vector3 horizontal = Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(new Vector3(x, 0, z), 1f);
        fall = player.isGrounded ? -2f : Mathf.Max(fall - 18f * Time.deltaTime, -26f);
        player.Move((horizontal * 4.1f + Vector3.up * fall) * Time.deltaTime);
        if (player.transform.position.y < -5f)
        {
            enabled = false;
            return;
        }
        PositionCamera();
    }

    private void PositionCamera()
    {
        view.transform.SetPositionAndRotation(player.transform.position + Vector3.up * EyeHeight,
            Quaternion.Euler(pitch, yaw, 0));
    }

    private void OnDisable()
    {
        if (player == null) return;
        if (view != null)
        {
            view.transform.SetPositionAndRotation(savedPosition, savedRotation);
            view.orthographic = savedOrthographic;
        }
        Destroy(player.gameObject);
        player = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
