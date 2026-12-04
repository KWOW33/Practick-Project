using UnityEngine;

public sealed class StreetWorks : MonoBehaviour
{
    public Transform asphalt, paver, roller, dump, dumpBed;
    public Transform overview, closeView;
    private bool working, close;
    private float progress;
    private GUIStyle panel;
    private SiteWalk walk;

    private void Awake()
    {
        walk = gameObject.AddComponent<SiteWalk>();
        walk.enabled = false;
    }

    private void Update()
    {
        if (!working) return;
        progress = Mathf.MoveTowards(progress, 1f, Time.deltaTime / 27f);
        ApplyProgress();
        if (progress >= 1f) working = false;
    }

    private void ApplyProgress()
    {
        asphalt.gameObject.SetActive(progress > 0f);
        asphalt.localScale = new Vector3(3.45f, .06f, 25f * progress);
        asphalt.localPosition = new Vector3(24.65f, .17f, -12.5f + 12.5f * progress);
        paver.localPosition = new Vector3(24.65f, .19f, -10.2f + 25f * progress);
        roller.localPosition = new Vector3(24.65f, .19f, -15.8f + 25f * progress);
        dump.localPosition = new Vector3(24.65f, .19f, -3.2f + 25f * progress);
        dumpBed.localRotation = Quaternion.Euler(-34f * Mathf.Sin(Mathf.PI * progress), 0, 0);
    }

    private void OnGUI()
    {
        if (walk.enabled)
        {
            GUI.Box(new Rect(12, Screen.height - 42, 390, 30), "WASD — ходьба · Мышь — обзор · Esc — выйти");
            return;
        }
        panel ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(12, 12, 9, 9) };
        GUILayout.BeginArea(new Rect(Mathf.Max(8, Screen.width - 270), 12, 258, 184), "Ремонт правой полосы", panel);
        GUILayout.Space(22);
        GUILayout.Label(progress >= 1f ? "Укладка завершена" : $"Новый асфальт · {progress:P0}");
        if (GUILayout.Button(working ? "Пауза" : progress >= 1f ? "Уложить заново" : "Начать / продолжить"))
        {
            if (progress >= 1f) { progress = 0f; ApplyProgress(); }
            working = !working;
        }
        if (GUILayout.Button(close ? "Общий вид" : "Камера на дорогу"))
        {
            close = !close;
            Transform view = close ? closeView : overview;
            Camera.main.transform.SetPositionAndRotation(view.position, view.rotation);
            Camera.main.orthographicSize = close ? 16f : 41f;
        }
        if (GUILayout.Button("Прогуляться по кварталу"))
            walk.Begin(Camera.main, new Vector3(27.45f, .26f, -8f));
        GUILayout.EndArea();
    }
}
