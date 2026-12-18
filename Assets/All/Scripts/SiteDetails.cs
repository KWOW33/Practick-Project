using System.IO;
using UnityEngine;
[ExecuteAlways,DefaultExecutionOrder(-200)]
public sealed class SiteDetails:MonoBehaviour
{
    public TextAsset source;
    public MeshFilter[] targets;
    public string mapping;
    Mesh[] parts,original;
    public int Assigned {get;private set;}
    public static void Finish(GameObject obj,PrimitiveType shape){
        if(shape!=PrimitiveType.Cube&&shape!=PrimitiveType.Cylinder)return;
        var pool=Object.FindFirstObjectByType<SiteDetails>();
        if(!pool||pool.parts==null)return;
        int id=shape==PrimitiveType.Cylinder?37:1;
        if(obj.name=="Грузовая тележка")id=53;
        if(obj.name=="Крюковая обойма")id=30;
        if(obj.name=="Расширитель")id=28;
        obj.GetComponent<MeshFilter>().sharedMesh=pool.parts[id];
    }
    void OnEnable(){
        if(!source || parts!=null || targets==null || string.IsNullOrEmpty(mapping))return;
        using(var rd=new BinaryReader(new MemoryStream(source.bytes))){
            parts=new Mesh[rd.ReadInt32()];
            for(int j=0;j<parts.Length;j++){
                int n=rd.ReadInt32(),k=rd.ReadInt32();
                var pos=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var indices=new int[k];
                for(int i=0;i<n;i++){
                    pos[i]=new Vector3(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                    normals[i]=new Vector3(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                    uv[i]=new Vector2(rd.ReadSingle(),rd.ReadSingle());
                }
                for(int i=0;i<k;i++)indices[i]=rd.ReadInt32();
                var mesh=new Mesh{name="Деталь "+j,hideFlags=HideFlags.DontSave};
                mesh.vertices=pos;mesh.normals=normals;mesh.uv=uv;mesh.triangles=indices;
                mesh.RecalculateBounds();mesh.RecalculateTangents();mesh.UploadMeshData(true);parts[j]=mesh;
            }
        }
        original=new Mesh[targets.Length];
        var keys=mapping.Split(',');
        Assigned=0;
        if(keys.Length!=targets.Length){Debug.LogError("Число сеток не совпадает с числом объектов",this);return;}
        for(int i=0;i<targets.Length;i++){
            if(!targets[i])continue;
            original[i]=targets[i].sharedMesh;
            targets[i].sharedMesh=parts[int.Parse(keys[i])];Assigned++;
        }
    }
    void OnDisable(){
        if(original!=null)for(int i=0;i<targets.Length&&i<original.Length;i++)
            if(targets[i]&&original[i])targets[i].sharedMesh=original[i];
        if(parts!=null)foreach(var m in parts)if(m){if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);}
        parts=null;original=null;
    }
}
