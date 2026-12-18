using UnityEngine;

/// <summary>Allows the visitor to start/stop a local demonstration effect with E.</summary>
public sealed class DemoEffectToggle : MonoBehaviour
{
    public Transform player;
    public ParticleSystem[] systems;
    public float distance = 3f;
    public string prompt = "Включить эффект";
    public bool linked;
    private bool active;
    public bool Active => active;

    private void Update()
    {
        if (linked || player == null || Vector3.Distance(transform.position, player.position) > distance) return;
        if (!Input.GetKeyDown(KeyCode.T)) return;
        SetActive(!active);
    }
    public void SetActive(bool value)
    {
        active = value;
        foreach (var system in systems)
        {
            if (system == null) continue;
            if (active) system.Play(true);
            else system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        foreach (var line in GetComponentsInChildren<LineRenderer>()) line.enabled = active;
        var sound = GetComponent<AudioSource>();
        if (sound != null && sound.clip != null)
        {
            if (active) sound.Play();
            else sound.Stop();
        }
    }

    private void OnGUI()
    {
        if (!linked && player != null && Vector3.Distance(transform.position, player.position) <= distance)
            GUI.Label(new Rect(16, 42, 540, 30), "T — " + (prompt??"Эффект").Replace(" — E",""));
    }
}
