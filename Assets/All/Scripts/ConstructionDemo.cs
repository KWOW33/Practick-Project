using UnityEngine;

public sealed class ConstructionDemo : MonoBehaviour
{
    public Transform craneHead, trolley, cable, hook;
    public Transform drum, chute, extension, lever;
    public Transform wedge, spacer, snapPoint;
    public Transform barrier;
    public ParticleSystem[] washJets;

    private bool movingCrane, mixing, chuteOpen, locked, snapped, barrierOpen, washing;
    private Vector3 wedgeStart, spacerStart, extensionStart;
    private Quaternion chuteStart, leverStart, barrierStart;
    private Vector3 trolleyStart;
    private float craneTime;

    private void Start()
    {
        wedgeStart = wedge.localPosition;
        spacerStart = spacer.position;
        extensionStart = extension.localPosition;
        chuteStart = chute.localRotation;
        leverStart = lever.localRotation;
        barrierStart = barrier.localRotation;
        trolleyStart = trolley.localPosition;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (movingCrane)
        {
            craneTime += dt;
            craneHead.Rotate(Vector3.up, 12f * dt, Space.Self);
            trolley.localPosition = trolleyStart + Vector3.right * (1f + Mathf.Sin(craneTime)) * 1.5f;
            float length = 2.7f + Mathf.Sin(craneTime * .7f) * 1.2f;
            cable.localScale = new Vector3(1f, length, 1f);
            hook.localPosition = Vector3.down * length;
        }

        if (mixing)
            drum.Rotate(Vector3.forward, 75f * dt, Space.Self);

        float blend = 1f - Mathf.Exp(-6f * dt);
        chute.localRotation = Quaternion.Slerp(chute.localRotation,
            chuteStart * Quaternion.Euler(chuteOpen ? -26f : 0f, 0f, 0f), blend);
        extension.localPosition = Vector3.Lerp(extension.localPosition,
            extensionStart + Vector3.back * (chuteOpen ? .62f : 0f), blend);
        lever.localRotation = Quaternion.Slerp(lever.localRotation,
            leverStart * Quaternion.Euler(chuteOpen ? 38f : 0f, 0f, 0f), blend);
        wedge.localPosition = Vector3.Lerp(wedge.localPosition,
            wedgeStart + Vector3.down * (locked ? .10f : 0f), blend);
        spacer.position = Vector3.Lerp(spacer.position, snapped ? snapPoint.position : spacerStart, blend);
        barrier.localRotation = Quaternion.Slerp(barrier.localRotation,
            barrierStart * Quaternion.Euler(0f, 0f, barrierOpen ? 78f : 0f), blend);
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(12, 12, 220, 285), GUI.skin.box);
        GUILayout.Label("Construction site | Demo");
        if (GUILayout.Button(movingCrane ? "Stop crane" : "Run crane")) movingCrane = !movingCrane;
        if (GUILayout.Button(mixing ? "Stop drum" : "Run drum")) mixing = !mixing;
        if (GUILayout.Button(chuteOpen ? "Retract chute" : "Extend chute")) chuteOpen = !chuteOpen;
        if (GUILayout.Button(locked ? "Release wedge" : "Seat wedge")) locked = !locked;
        if (GUILayout.Button(snapped ? "Detach spacer" : "Snap spacer")) snapped = !snapped;
        if (GUILayout.Button(barrierOpen ? "Lower barrier" : "Raise barrier")) barrierOpen = !barrierOpen;
        if (GUILayout.Button(washing ? "Stop wash" : "Start wash"))
        {
            washing = !washing;
            foreach (var jet in washJets)
            {
                if (washing) jet.Play();
                else jet.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
        GUILayout.EndArea();
    }
}
