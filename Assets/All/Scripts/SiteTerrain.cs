using UnityEngine;

// The original pad retains its authored contact height. Terrain fills in beyond it.
[ExecuteAlways]
public sealed class SiteTerrain : MonoBehaviour
{
    public Material soil;
    TerrainData data;
    TerrainLayer layer;
    GameObject ground;
    Material surface;
    void OnEnable()
    {
        if (!soil || ground || !gameObject.scene.IsValid()) return;
        const int n=257;
        data=new TerrainData {heightmapResolution=n,size=new Vector3(384,32,384),hideFlags=HideFlags.DontSave};
        var h=new float[n,n];
        for(int j=0;j<n;j++) for(int i=0;i<n;i++)
        {
            float x=(i-128)*1.5f,z=(j-128)*1.5f;
            float edge=Mathf.Max(Mathf.Abs(x)-55,Mathf.Abs(z)-45);
            float blend=Mathf.SmoothStep(0,1,Mathf.Clamp01(edge/68));
            float road=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,16,Mathf.Abs(x-1.5f)));
            float ridge=16*Mathf.PerlinNoise(i*.034f,j*.034f)+3*Mathf.PerlinNoise(i*.107f,j*.107f);
            h[j,i]=(Mathf.Abs(x-12.45f)<4.6f && Mathf.Abs(z+6.1f)<2.7f)? .035f : (1.96f+road*blend*ridge)/32;
        }
        data.SetHeights(0,0,h);
        layer=new TerrainLayer {diffuseTexture=soil.mainTexture as Texture2D,tileSize=new Vector2(8,8),hideFlags=HideFlags.DontSave};
        data.terrainLayers=new[]{layer};
        ground=Terrain.CreateTerrainGameObject(data);
        ground.name="Рельеф • 384 м";
        ground.hideFlags=HideFlags.DontSave;
        ground.transform.position=new Vector3(-192,-2,-192);
        var terrain=ground.GetComponent<Terrain>();
        terrain.heightmapPixelError=4;
        var mat=Resources.Load<Material>("SiteTerrainSurface");
        if(mat) terrain.materialTemplate=mat;
        else {
            var shader=Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if(shader) terrain.materialTemplate=surface=new Material(shader){hideFlags=HideFlags.DontSave};
        }
    }
    void Release(Object obj){if(obj){if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}}
    void OnDisable(){Release(ground);Release(layer);Release(data);Release(surface);}
}
