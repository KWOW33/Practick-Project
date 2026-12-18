using UnityEngine;
public static class DemoAim
{
    static int frame=-1;
    static RaycastHit focus;
    static bool found;
    public static bool LookingAt(Transform target,float maximumDistance)
    {
        if(frame!=Time.frameCount){
            frame=Time.frameCount;
            var camera=Camera.main;
            if(!camera)return found=false;
            Ray ray=Cursor.lockState==CursorLockMode.Locked ?
                camera.ViewportPointToRay(new Vector3(.5f,.5f,0)) : camera.ScreenPointToRay(Input.mousePosition);
            found=Physics.Raycast(ray,out focus,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        return found && target && focus.collider && focus.distance<=maximumDistance && focus.transform.IsChildOf(target);
    }
}
