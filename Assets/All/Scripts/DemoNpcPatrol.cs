using UnityEngine;
using System.Collections.Generic;
public sealed class DemoNpcPatrol : MonoBehaviour
{
    public float travel=1.5f,speed=.5f;
    Vector3 origin;
    Quaternion initial;
    Animator anim;
    readonly RaycastHit[] footHits=new RaycastHit[8];
    int role;
    readonly Dictionary<HumanBodyBones,Transform> bones=new Dictionary<HumanBodyBones,Transform>();
    readonly Dictionary<HumanBodyBones,Quaternion> pose=new Dictionary<HumanBodyBones,Quaternion>();
    void Start(){
        if(GetComponentInParent<DemoWalkController>()){enabled=false;return;}
        origin=transform.position;initial=transform.rotation;
        if(name.Length>=2)int.TryParse(name.Substring(0,2),out role);
        anim=GetComponentInChildren<Animator>();
        if(!anim||!anim.isHuman)return;
        foreach(var k in new[]{HumanBodyBones.Head,HumanBodyBones.Spine,HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.RightLowerArm,HumanBodyBones.Hips}){
            var bone=anim.GetBoneTransform(k);if(!bone)continue;
            bones[k]=bone;pose[k]=bone.localRotation;
        }
        if(role!=7){if(anim.runtimeAnimatorController)anim.Play("Walk",0,.13f);anim.Update(0);anim.speed=0;
            foreach(var pair in bones)pose[pair.Key]=pair.Value.localRotation;}
        // The hard hat is part of the skinned mesh. Only tint its original UV islands.
        if(role!=1 && role!=6){
            var skin=anim.GetComponentInChildren<SkinnedMeshRenderer>();
            var tex=Resources.Load<Texture2D>("HelmetOrange");
            if(skin&&tex){
                var props=new MaterialPropertyBlock();
                skin.GetPropertyBlock(props);props.SetTexture("_BaseMap",tex);props.SetTexture("_MainTex",tex);
                skin.SetPropertyBlock(props);
            }
        }
        if(bones.TryGetValue(HumanBodyBones.Hips,out var hips)){
            if(role==6)Gear(hips,PrimitiveType.Cube,new Vector3(.1f,.29f,.17f),new Vector3(.135f,.066f,.014f),new Color(.16f,.24f,.36f));
            if(role==2){Gear(hips,PrimitiveType.Cylinder,new Vector3(.19f,-.13f,.02f),new Vector3(.032f,.17f,.032f),Color.yellow);Gear(hips,PrimitiveType.Cube,new Vector3(.19f,.028f,.02f),new Vector3(.07f,.065f,.17f),Color.gray);}
            if(role==1)Gear(hips,PrimitiveType.Cube,new Vector3(.09f,.19f,.26f),new Vector3(.29f,.021f,.2f),Color.white);
            if(role==4||role==5)for(int i=0;i<3;i++)Gear(hips,PrimitiveType.Cylinder,new Vector3(0,.16f+.056f*i,0),new Vector3(.43f,.028f,.323f),i==1?Color.white:new Color(.9f,.96f,.03f));
        }
    }
    void Gear(Transform bone,PrimitiveType shape,Vector3 offset,Vector3 size,Color color){
        var item=GameObject.CreatePrimitive(shape);item.GetComponent<Collider>().enabled=false;Destroy(item.GetComponent<Collider>());
        SiteDetails.Finish(item,shape);
        item.transform.SetPositionAndRotation(bone.position+transform.rotation*offset,transform.rotation);
        item.transform.localScale=size;item.transform.SetParent(bone,true);
        var r=item.GetComponent<Renderer>();r.sharedMaterial=SiteDirector.Paint(color);
    }
    void Bend(HumanBodyBones k,float x,float y,float z){
        if(bones.TryGetValue(k,out var b))b.localRotation=pose[k]*Quaternion.Euler(x,y,z);
    }
    void LateUpdate(){
        float phase=Time.time*speed;
        if(role==8){
            float shake=.5f*Mathf.Sin(Time.time*71);
            Bend(HumanBodyBones.Spine,15+shake,0,0);
            Bend(HumanBodyBones.LeftUpperArm,-40+shake,0,-9);
            Bend(HumanBodyBones.RightUpperArm,-40-shake,0,9);
            return;
        }
        if(role==7){
            // Follow ground without snapping the worker to tall props.
            
            var next=origin+initial*Vector3.forward*(Mathf.Sin(phase)*travel);
            int count=Physics.RaycastNonAlloc(next+Vector3.up*.48f,Vector3.down,footHits,.88f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float floor=float.NegativeInfinity;
            for(int i=0;i<count;i++){
                var hit=footHits[i];
                if(hit.transform.IsChildOf(transform)||hit.normal.y<.72f)continue;
                floor=Mathf.Max(floor,hit.point.y);
            }
            if(!float.IsNegativeInfinity(floor))next.y=floor;
            transform.position=next;
            transform.rotation=Quaternion.RotateTowards(transform.rotation,initial*Quaternion.Euler(0,Mathf.Cos(phase)>=0?0:180,0),Time.deltaTime*340);
            if(anim && anim.runtimeAnimatorController){
                var state=anim.GetCurrentAnimatorStateInfo(0);
                if(!state.loop && state.normalizedTime>=.995f)anim.Play(state.fullPathHash,0,0);
                anim.speed=Mathf.Abs(Mathf.Cos(phase))*speed*travel/1.1f;
            }
            return;
        }
        float wave=Mathf.Sin(Time.time*2+role);
        Bend(HumanBodyBones.Head,4+wave*3,8*wave,0);
        Bend(HumanBodyBones.Spine,role==5?23+wave*3:role==3?12+wave*5:wave*2,3*wave,0);
        Bend(HumanBodyBones.RightUpperArm,role==2?35*wave:role==3?18*wave:6*wave,0,role==4?85+wave*35:0);
        Bend(HumanBodyBones.RightLowerArm,0,role==1?38+wave*12:role==3?24:0,0);
        Bend(HumanBodyBones.LeftUpperArm,role==1?-32:role==3?-22+9*wave:0,0,role==4?-65:0);
    }
}
