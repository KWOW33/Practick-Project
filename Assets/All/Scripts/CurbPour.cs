using UnityEngine;

public sealed class CurbPour : MonoBehaviour
{
    const int NX=61,NZ=15;
    readonly Vector3[] points=new Vector3[NX*NZ];
    Mesh skin;
    MeshRenderer visible;
    BoxCollider solid;
    Material wet;
    public Vector3 Target=>solid.transform.position;
    Mesh stream;
    MeshRenderer jet;
    const int Rings=36,Sides=14;
    readonly Vector3[] spine=new Vector3[Rings*Sides];
    readonly Vector2[] uvJet=new Vector2[Rings*Sides];
    public bool FlowVisible=>jet&&jet.enabled;
    void MakeJet(){
        var obj=new GameObject("Разгрузка • смесь");
        obj.transform.SetParent(solid.transform,false);
        stream=new Mesh{name="Поток из лотка"};stream.MarkDynamic();
        obj.AddComponent<MeshFilter>().sharedMesh=stream;
        jet=obj.AddComponent<MeshRenderer>();jet.sharedMaterial=wet;jet.enabled=false;
        var faces=new int[6*(Rings-1)*Sides];int t=0;
        for(int j=0;j<Rings-1;j++)for(int i=0;i<Sides;i++){
            int a=j*Sides+i,b=j*Sides+(i+1)%Sides;
            faces[t++]=a;faces[t++]=b;faces[t++]=a+Sides;
            faces[t++]=b;faces[t++]=b+Sides;faces[t++]=a+Sides;
        }
        stream.vertices=spine;stream.triangles=faces;
    }
    public void StopJet(){if(jet)jet.enabled=false;}
    public void Discharge(Vector3 inlet,Vector3 tip){
        if(!jet||Full){StopJet();return;}
        var down=Target+Vector3.up*(Surface-.012f);
        var side=Vector3.Cross(Vector3.up,tip-inlet).normalized;
        for(int j=0;j<Rings;j++){
            float u=Mathf.Clamp01((j-14f)/(Rings-15));
            float a=Mathf.Min(j/14f,1);
            var centre=Vector3.Lerp(inlet,tip,a);
            centre=Vector3.Lerp(centre,down,u*(.35f+.65f*u));
            var dir=Vector3.Slerp((tip-inlet).normalized,Vector3.down,Mathf.Clamp01(u*6));
            var normal=Vector3.Cross(dir,side);
            for(int i=0;i<Sides;i++){
                float angle=i*Mathf.PI*2/Sides;
                int index=j*Sides+i;
                float r=(.092f-.038f*u+.074f*Mathf.Pow(u,12))*(1+.082f*Mathf.Sin(3*angle+j*.86f-Time.time*17));
                spine[index]=centre-Target+r*(side*Mathf.Cos(angle)*(1.37f-.37f*u)+normal*Mathf.Sin(angle)*(.46f+.54f*Mathf.Clamp01(u*6)));
                uvJet[index]=new Vector2(i*.04f,j*.09f-Time.time*1.35f);
            }
        }
        stream.vertices=spine;stream.uv=uvJet;stream.RecalculateNormals();stream.RecalculateBounds();jet.enabled=true;
    }
    public float Fraction {get;private set;}
    public bool Full=>Fraction>=1;
    public float Surface {get;private set;}=-.615f;
    public void Prepare(){
        var bed=GameObject.Find("Trench bottom");
        if(!bed)return;
        var obj=new GameObject("Бетон • основание бордюра");
        obj.transform.position=new Vector3(bed.transform.position.x,0,bed.transform.position.z);
        skin=new Mesh{name="Смесь"};skin.MarkDynamic();
        obj.AddComponent<MeshFilter>().sharedMesh=skin;
        wet=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        wet.color=new Color(.44f,.435f,.405f);wet.SetFloat("_Smoothness",.57f);
        wet.SetTexture("_BaseMap",Resources.Load<Texture2D>("CementNoise"));
        visible=obj.AddComponent<MeshRenderer>();visible.sharedMaterial=wet;
        solid=obj.AddComponent<BoxCollider>();MakeJet();
        var tex=new Vector2[points.Length];
        int[] tris=new int[(NX-1)*(NZ-1)*6];int t=0;
        for(int j=0;j<NZ;j++)for(int i=0;i<NX;i++){
            int k=j*NX+i;
            float x=4.8f*(i/(NX-1f)-.5f),z=j/(NZ-1f)-.5f;
            points[k]=new Vector3(x,-.615f,z);tex[k]=new Vector2(x,z);
            if(i==NX-1||j==NZ-1)continue;
            tris[t++]=k;tris[t++]=k+NX;tris[t++]=k+1;
            tris[t++]=k+1;tris[t++]=k+NX;tris[t++]=k+NX+1;
        }
        skin.vertices=points;skin.uv=tex;skin.triangles=tris;ResetPour();
    }
    public void ResetPour(){StopJet();Fraction=0;if(skin){solid.enabled=false;Rebuild(false);}}
    public void AddMix(){
        if(!skin||Full)return;
        Fraction=Mathf.Min(1,Fraction+Time.deltaTime/22f);
        Rebuild(true);
    }
    void Rebuild(bool active){
        
        visible.enabled=active;if(!active){Surface=-.615f;return;}
        float f=Fraction;
        float mean=-.62f+.68f*f;
        float dome=.24f*Mathf.Sin(f*Mathf.PI);
        for(int k=0;k<points.Length;k++){
            var p=points[k];float d=Mathf.Sqrt(p.x*p.x+p.z*p.z);
            float ripple=.014f*Mathf.Sin(19*d-Time.time*12)*Mathf.Exp(-3*d)*(1-f);
            float front=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Sqrt(f)*4.3f-d+.14f)/.22f));
            float height=mean+dome*(.55f-d*.45f)+ripple+.006f*(Mathf.PerlinNoise(12+p.x*8,p.z*9+2)-.5f);
            points[k].y=Mathf.Lerp(-.626f,Mathf.Clamp(height,-.617f,.064f),front);
        }
        Surface=points[points.Length/2].y;
        skin.vertices=points;skin.RecalculateNormals();skin.RecalculateBounds();
        float cap=Mathf.Max(-.61f,mean-dome*.3f);
        solid.center=new Vector3(0,(cap-.62f)/2,0);
        solid.enabled=cap>-.60f;
        solid.size=new Vector3(Mathf.Min(4.8f,8.2f*Mathf.Sqrt(f)),cap+.62f,1);
    }
    void OnDestroy(){if(stream)Destroy(stream);if(skin)Destroy(skin);if(wet)Destroy(wet);if(solid)Destroy(solid.gameObject);}
}
