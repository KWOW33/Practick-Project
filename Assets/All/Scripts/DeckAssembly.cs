using UnityEngine;
using System.IO;
using System.Collections.Generic;

[ExecuteAlways]
public sealed class DeckAssembly : MonoBehaviour
{
    public Material[] finishes;
    readonly List<Mesh> built=new List<Mesh>();
    readonly List<GameObject> objects=new List<GameObject>();
    void OnEnable(){
        if(finishes==null||built.Count!=0)return;
        foreach(var mat in finishes){
            if(!mat)continue;
            var asset=Resources.Load<TextAsset>("Deck"+mat.name);
            if(!asset)continue;
            using(var reader=new BinaryReader(new MemoryStream(asset.bytes))){
                int n=-reader.ReadInt32(),count=reader.ReadInt32();
                var pos=new Vector3[n];var normal=new Vector3[n];var uv=new Vector2[n];
                var indices=new int[count];
                for(int i=0;i<n;i++){
                    pos[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    normal[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                }
                for(int i=0;i<count;i++)indices[i]=reader.ReadInt32();
                var mesh=new Mesh{name="Захватка / "+mat.name,hideFlags=HideFlags.DontSave,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.vertices=pos;mesh.normals=normal;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateBounds();mesh.UploadMeshData(true);
                built.Add(mesh);
                var obj=new GameObject(mat.name);
                obj.transform.SetParent(transform,false);obj.hideFlags=HideFlags.HideAndDontSave;
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
                objects.Add(obj);
            }
        }
        var cage=Resources.Load<GameObject>("Cage");
        if(!cage)return;
        foreach(float x in new[]{-4f,4f})foreach(float z in new[]{-2.09f,1.56f}){
            var obj=Instantiate(cage,transform,false);
            obj.hideFlags=HideFlags.HideAndDontSave;
            var r=obj.GetComponentInChildren<Renderer>();
            if(r){
                r.sharedMaterial=finishes[2];
                obj.transform.localScale*=3.55f/Mathf.Max(.0001f,r.bounds.size.y);
                var at=transform.TransformPoint(x,z<0?3.045f:3.22f,z);
                obj.transform.position+=at-new Vector3(r.bounds.center.x,r.bounds.min.y,r.bounds.center.z);
            }
            objects.Add(obj);
        }
    }
    void Release(Object o){if(o){if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}}
    void OnDisable(){
        foreach(var o in objects)Release(o);
        foreach(var m in built)Release(m);
        objects.Clear();built.Clear();
    }
}
