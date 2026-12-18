using UnityEngine;

// Two closed chains in the vehicle frame. The underside runs opposite to travel.
public sealed class PaverTracks:MonoBehaviour
{
    const int Count=54;
    const float Span=2.92f,Radius=.553f,Arc=Mathf.PI*Radius,Length=2*(Span+Arc);
    readonly Vector3[] vertices=new Vector3[Count*2*3*24];
    readonly int[] indices=new int[Count*2*3*36];
    readonly Vector3[] corners=new Vector3[8];
    static readonly int[] faces={0,4,6,2,1,3,7,5,0,1,5,4,2,6,7,3,0,2,3,1,4,5,7,6};
    Mesh belt;
    MeshRenderer shoeRenderer;
    int offset;
    public void Prepare(){
        var obj=new GameObject("Ходовая • башмаки и грунтозацепы");
        obj.transform.SetParent(transform,false);
        belt=new Mesh{name="Гусеничные цепи"};belt.MarkDynamic();
        obj.AddComponent<MeshFilter>().sharedMesh=belt;
        shoeRenderer=obj.AddComponent<MeshRenderer>();shoeRenderer.sharedMaterial=SiteDirector.Paint(new Color(.145f,.137f,.124f));
        for(int i=0,k=0;i<vertices.Length;i+=4){
            indices[k++]=i;indices[k++]=i+1;indices[k++]=i+2;
            indices[k++]=i;indices[k++]=i+2;indices[k++]=i+3;
        }
        Pose(0);belt.triangles=indices;belt.RecalculateNormals();
        belt.bounds=new Bounds(new Vector3(0,.6f,0),new Vector3(3.5f,1.3f,4.4f));
    }
    void Block(Vector3 p,Vector3 across,Vector3 normal,Vector3 tangent){
        for(int i=0;i<8;i++)corners[i]=p+((i&1)==0?-across:across)+((i&2)==0?-normal:normal)+((i&4)==0?-tangent:tangent);
        for(int i=0;i<24;i++)vertices[offset++]=corners[faces[i]];
    }
    public void Pose(float distance){
        if(!shoeRenderer.isVisible&&distance>0&&distance<14.99f)return;
        offset=0;
        for(int i=0;i<Count;i++){
            float s=(distance+i*Length/Count)%Length;
            float a,z;
            if(s<Span){a=0;z=s-Span/2;}
            else if(s<Span+Arc){a=(s-Span)/Radius;z=Span/2;}
            else if(s<2*Span+Arc){a=Mathf.PI;z=Span/2-(s-Span-Arc);}
            else{a=Mathf.PI+(s-2*Span-Arc)/Radius;z=-Span/2;}
            var inward=new Vector3(0,Mathf.Cos(a),-Mathf.Sin(a));
            var along=new Vector3(0,Mathf.Sin(a),Mathf.Cos(a));
            for(int sign=-1;sign<=1;sign+=2){
                var p=new Vector3(sign*1.387f,.598f,z-.025f)-inward*Radius;
                Block(p,Vector3.right*.229f,inward*.024f,along*.078f);
                Block(p-inward*.033f,Vector3.right*.225f,inward*.011f,along*.019f);
                Block(p+Vector3.right*(.235f*sign),Vector3.right*.013f,inward*.022f,along*.046f);
            }
        }
        belt.vertices=vertices;belt.RecalculateNormals();
    }
    void OnDestroy(){if(belt)Destroy(belt);}
}
