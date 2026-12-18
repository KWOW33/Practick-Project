using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Modular demonstration props. Each object has a named root and individual moving parts.
// These are editable blockouts pending replacement with the participant's final FBX meshes.
public static class BuildRequirementProps
{
    private const string Base = "Assets/All";
    private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

    private static Material Mat(string name, Color color)
    {
        if (Mats.TryGetValue(name, out var cached)) return cached;
        var path = Base + "/SceneMaterials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
        }
        Mats[name] = material;
        return material;
    }
    private static GameObject Root(string name, Vector3 at, Transform parent)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = at;
        return obj;
    }
    private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj;
    }
    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        => Part(name, PrimitiveType.Cube, parent, pos, size, mat);
    private static void Bar(string name, Transform parent, Vector3 start, Vector3 end, float width, Material mat)
    {
        var obj = Box(name, parent, (start + end) * .5f,
            new Vector3(width, Vector3.Distance(start, end), width), mat);
        obj.transform.localRotation = Quaternion.FromToRotation(Vector3.up, end - start);
    }
    private static void Rack(Transform parent, float width, float height, float depth, Material steel)
    {
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box("Steel rack upright", parent, new Vector3(x * width / 2, height / 2, z * depth / 2),
                    new Vector3(.06f, height, .06f), steel);
        for (int i = 1; i <= 3; i++)
            Box("Rack shelf " + i, parent, new Vector3(0, i * height / 4, 0),
                new Vector3(width + .1f, .06f, depth + .1f), steel);
    }
    private static void Save(string zone, GameObject obj)
    {
        var folder = Base + "/" + zone + "/Prefabs";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Base + "/" + zone, "Prefabs");
        PrefabUtility.SaveAsPrefabAsset(obj, folder + "/" + obj.name + ".prefab");
    }
    private static void Ambient(string name, Vector3 position, Transform zone)
    {
        var root = Root(name, position, zone);
        var sound = root.AddComponent<AudioSource>();
        sound.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Base + "/Sounds/Ambient/" + name + ".wav");
        sound.loop = true;
        sound.playOnAwake = true;
        sound.spatialBlend = 1f;
        sound.minDistance = 2f;
        sound.maxDistance = 14f;
        sound.volume = .3f;
    }
    public static void Build(Dictionary<string, Transform> groups)
    {
        Mats.Clear();
        var concrete = Mat("Req_Concrete", new Color(.63f,.62f,.57f));
        var plywood = Mat("Req_FormworkPlywood", new Color(.52f,.36f,.2f));
        var steel = Mat("Req_Steel", new Color(.27f,.31f,.34f));
        var rebar = Mat("Req_Rebar", new Color(.36f,.30f,.25f));
        var yellow = Mat("Req_SafetyYellow", new Color(.94f,.68f,.08f));
        var blue = Mat("Req_SiteBlue", new Color(.14f,.29f,.48f));
        var red = Mat("Req_Red", new Color(.7f,.08f,.045f));
        var white = Mat("Req_White", new Color(.84f,.83f,.75f));
        var black = Mat("Req_Black", new Color(.09f,.11f,.12f));

        var slab = Root("Monolith_CompleteWorkBay", new Vector3(-28,0,17), groups["Monolith"]);
        // Three storeys, eight columns, a pair of elevator shaft walls, slab edges.
        for (int floor = 0; floor < 3; floor++)
        {
            var y = floor * 3.1f;
            Box("Concrete floor slab " + floor, slab.transform, new Vector3(0,y+.12f,0), new Vector3(10,.24f,8), concrete);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Box("Reinforced concrete column", slab.transform, new Vector3(x*4.25f,y+1.67f,z*3.2f),
                        new Vector3(.46f,3.1f,.46f), concrete);
            Box("Elevator shaft wall A", slab.transform, new Vector3(-1.35f,y+1.65f,.3f),
                new Vector3(.25f,3.1f,2.3f), concrete);
            Box("Elevator shaft wall B", slab.transform, new Vector3(-.45f,y+1.65f,1.4f),
                new Vector3(1.8f,3.1f,.25f), concrete);
        }
        // The incomplete top bay exposes the reinforcement, formwork and edge protection.
        var top = 9.5f;
        for (int i = 0; i < 5; i++)
        {
            var x = -3.6f+i*1.8f;
            Bar("A500C longitudinal reinforcement",slab.transform,new Vector3(x,top,-2.5f),
                new Vector3(x,top,2.5f),.045f,rebar);
        }
        for (int j = 0; j < 5; j++)
            Bar("Cross reinforcement tied to longitudinal bars",slab.transform,
                new Vector3(-3.7f,top,-2.4f+j*1.2f),new Vector3(3.7f,top,-2.4f+j*1.2f),.045f,rebar);
        for (int i = 0; i < 4; i++)
        {
            var z = -3f+i*2f;
            var panel = Root("Steel framed plywood formwork panel",new Vector3(4.7f,6.2f,z),slab.transform);
            Box("Plywood face",panel.transform,Vector3.zero,new Vector3(.12f,2.6f,1.8f),plywood);
            for (int edge = -1; edge <= 1; edge += 2)
                Bar("Panel steel frame",panel.transform,new Vector3(0,-1.3f,edge*.9f),
                    new Vector3(0,1.3f,edge*.9f),.08f,steel);
            Bar("Telescopic support jack",slab.transform,new Vector3(2f+i*.6f,3.25f,z),
                new Vector3(2f+i*.6f,6.15f,z),.08f,steel);
        }
        for (int i=0;i<7;i++)
        {
            var x=-4.8f+i*1.6f;
            Bar("Yellow edge-guard post",slab.transform,new Vector3(x,9.45f,-3.9f),
                new Vector3(x,10.8f,-3.9f),.08f,yellow);
        }
        Box("Continuous protective toe board",slab.transform,new Vector3(0,9.7f,-3.9f),
            new Vector3(10,.28f,.07f),plywood);
        Box("Guard rail",slab.transform,new Vector3(0,10.65f,-3.9f),
            new Vector3(10,.1f,.08f),yellow);
        Save("Monolith",slab);

        var store=Root("Storage_FormworkAndScaffolds",new Vector3(-28,0,-16),groups["Storage"]);
        for(int p=0;p<3;p++)
        {
            var stack=Root("Plywood formwork panel stack "+p,new Vector3(-4+p*3.5f,.2f,-3),store.transform);
            for(int i=0;i<5;i++)
            {
                Box("Plywood sheet",stack.transform,new Vector3(0,i*.11f,0),new Vector3(2.2f,.06f,1.2f),plywood);
                Box("Steel edge",stack.transform,new Vector3(0,i*.11f,.62f),new Vector3(2.2f,.06f,.045f),steel);
            }
        }
        for(int p=0;p<3;p++)
        {
            var bundle=Root("Bundled telescopic props",new Vector3(-4+p*2.3f,.45f,0),store.transform);
            for(int i=0;i<5;i++)
                Bar("Adjustable prop "+i,bundle.transform,new Vector3(-.6f+i*.27f,0,-1),
                    new Vector3(-.6f+i*.27f,0,1),.09f,steel);
        }
        foreach(var name in new[]{"Wedge locks","Tie rods","Wing nuts"})
        {
            var container=Root("Metal container - "+name,new Vector3(-4+System.Array.IndexOf(
                new[]{"Wedge locks","Tie rods","Wing nuts"},name)*2f,0,3f),store.transform);
            Box("Open steel bin",container.transform,new Vector3(0,.4f,0),new Vector3(1.3f,.8f,.85f),blue);
            for(int i=0;i<5;i++)
                Part(name+" piece",PrimitiveType.Cylinder,container.transform,
                    new Vector3(-.4f+i*.2f,.83f,0),new Vector3(.11f,.08f,.11f),steel);
        }
        for(int n=0;n<2;n++)
        {
            var scaffold=Root("Modular frame scaffold with deck and ladder",new Vector3(5+n*3.2f,0,2),store.transform);
            Rack(scaffold.transform,2.4f,3f,1.5f,steel);
            Box("Timber scaffold deck",scaffold.transform,new Vector3(0,2.1f,0),new Vector3(2.4f,.1f,1.5f),plywood);
            for(int i=0;i<5;i++) Box("Ladder rung",scaffold.transform,new Vector3(1.25f,.45f+i*.46f,0),
                new Vector3(.08f,.06f,1f),steel);
        }
        Save("Storage",store);

        var workshop=Root("Workshop_RebarFabrication",new Vector3(-23,0,0),groups["Workshop"]);
        for(int m=0;m<2;m++)
        {
            var machine=Root(m==0?"Powered rebar cutting machine":"Hydraulic rebar bending machine",
                new Vector3(-2+m*3.8f,.55f,0),workshop.transform);
            Box("Steel machine body",machine.transform,Vector3.zero,new Vector3(1.5f,1.1f,.8f),blue);
            Part(m==0?"Guarded cutter disc":"Bending mandrel",PrimitiveType.Cylinder,machine.transform,
                new Vector3(.2f,.62f,0),new Vector3(.55f,.04f,.55f),steel);
            Bar("Operating lever",machine.transform,new Vector3(-.3f,.55f,0),new Vector3(-.8f,1.2f,0),.08f,black);
        }
        for(int i=0;i<3;i++)
        {
            var coil=Root("Steel wire coil",new Vector3(-3+i*.8f,.35f,2.6f),workshop.transform);
            Part("Spool",PrimitiveType.Cylinder,coil.transform,Vector3.zero,new Vector3(.55f,.2f,.55f),rebar);
        }
        var bent=Root("Ready made bent rebar stirrups on rack",new Vector3(3,.0f,2),workshop.transform);
        Rack(bent.transform,1.8f,1.6f,.8f,steel);
        for(int i=0;i<5;i++)
        {
            Bar("Bent reinforcement stirrup",bent.transform,new Vector3(-.65f+i*.3f,1.25f,-.3f),
                new Vector3(-.65f+i*.3f,1.25f,.3f),.04f,rebar);
        }
        Save("Workshop",workshop);

        var lifting=Root("Crane_ConcreteLiftingAndRigging",new Vector3(-4,0,17),groups["Monolith"]);
        var bucket=Root("Concrete placing bucket with lever gate",Vector3.zero,lifting.transform);
        var bucketModel=AssetDatabase.LoadAssetAtPath<GameObject>(Base+
            "/Monolith/Models/ConcreteBucket/ConcreteBucket.fbx");
        if(bucketModel!=null)
        {
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(bucketModel);
            visual.transform.SetParent(bucket.transform,false);
            Transform lever=null;
            foreach(var r in visual.GetComponentsInChildren<Renderer>(true))
            {
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                    slots[i]=r.name.Contains("Shell")?yellow:(r.name.Contains("Interior")?black:steel);
                r.sharedMaterials=slots;
            }
            foreach(var part in visual.GetComponentsInChildren<Transform>(true))
                if(part.name=="GateLever") lever=part;
            var collider=bucket.AddComponent<BoxCollider>();
            collider.center=new Vector3(0,.85f,0);
            collider.size=new Vector3(1.5f,1.7f,1.5f);
            if(lever!=null)
            {
                var action=bucket.AddComponent<DemoSiteAction>();
                action.movingPart=lever;
                action.localRotation=new Vector3(0,0,25f);
                action.toggle=true;
            }
        }
        else
        {
            Part("Tapered steel bucket placeholder",PrimitiveType.Cylinder,bucket.transform,
                new Vector3(0,.9f,0),new Vector3(1.2f,.8f,1.2f),yellow);
            Box("Discharge gate",bucket.transform,new Vector3(0,.07f,0),new Vector3(.65f,.12f,.65f),steel);
            Bar("Gate lever",bucket.transform,new Vector3(.4f,.2f,0),new Vector3(1.2f,.7f,0),.06f,steel);
        }
        var sling=Root("Four-leg wire rope lifting sling",new Vector3(2.5f,1.3f,0),lifting.transform);
        Part("Central lifting ring",PrimitiveType.Cylinder,sling.transform,new Vector3(0,1.1f,0),
            new Vector3(.24f,.04f,.24f),steel);
        for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
        {
            Bar("Wire rope sling leg",sling.transform,new Vector3(0,1.1f,0),
                new Vector3(x*.55f,0,z*.55f),.035f,steel);
            Part("Choker hook",PrimitiveType.Cylinder,sling.transform,new Vector3(x*.55f,-.03f,z*.55f),
                new Vector3(.12f,.05f,.12f),steel);
        }
        Save("Monolith",lifting);

        var lab=Root("Lab_Cabin_TestBenchAndConcretePress",new Vector3(40,0,28),groups["Camp"]);
        Box("Modular cabin floor",lab.transform,new Vector3(0,.08f,0),new Vector3(6,.16f,4),concrete);
        Box("Corrugated cabin roof",lab.transform,new Vector3(0,2.55f,0),new Vector3(6.2f,.18f,4.2f),blue);
        for(int side=-1;side<=1;side+=2)
        {
            Box("Cabin insulated side wall",lab.transform,new Vector3(side*2.95f,1.3f,0),
                new Vector3(.1f,2.5f,4),white);
            Box("Cabin window",lab.transform,new Vector3(side*3.01f,1.5f,0),
                new Vector3(.025f,.7f,1.1f),black);
        }
        Box("Cabin rear wall",lab.transform,new Vector3(0,1.3f,1.95f),new Vector3(6,2.5f,.1f),white);
        Box("Cabin front wall left",lab.transform,new Vector3(-1.8f,1.3f,-1.95f),
            new Vector3(2.4f,2.5f,.1f),white);
        Box("Cabin front wall right",lab.transform,new Vector3(1.8f,1.3f,-1.95f),
            new Vector3(2.4f,2.5f,.1f),white);
        Box("Cabin front lintel",lab.transform,new Vector3(0,2.3f,-1.95f),
            new Vector3(1.2f,.5f,.1f),white);
        for(int side=-1;side<=1;side+=2)
            Box("Door frame",lab.transform,new Vector3(side*.61f,1.04f,-2.03f),
                new Vector3(.065f,2.08f,.08f),steel);
        Box("Door head",lab.transform,new Vector3(0,2.1f,-2.03f),
            new Vector3(1.28f,.08f,.08f),steel);
        Box("Accessible entrance threshold",lab.transform,new Vector3(0,.06f,-2.18f),
            new Vector3(1.25f,.08f,.43f),concrete);
        var bench=Root("Workbench",new Vector3(-1.25f,.8f,.4f),lab.transform);
        Box("Worktop",bench.transform,Vector3.zero,new Vector3(2.8f,.12f,.8f),plywood);
        for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
            Box("Bench leg",bench.transform,new Vector3(i*1.2f,-.38f,j*.3f),
                new Vector3(.08f,.8f,.08f),steel);
        var press=Root("Hydraulic press - 100x100mm concrete cube",new Vector3(1.1f,.9f,.4f),lab.transform);
        for(int i=-1;i<=1;i+=2)
            Bar("Hydraulic press column",press.transform,new Vector3(i*.5f,0,0),
                new Vector3(i*.5f,1.2f,0),.11f,steel);
        Box("Press crosshead",press.transform,new Vector3(0,1.25f,0),new Vector3(1.2f,.15f,.65f),steel);
        var piston=Part("Hydraulic piston",PrimitiveType.Cylinder,press.transform,new Vector3(0,.8f,0),
            new Vector3(.16f,.32f,.16f),steel);
        var pressAction=press.AddComponent<DemoSiteAction>();
        pressAction.movingPart=piston.transform;
        pressAction.localTravel=new Vector3(0,-.19f,0);
        Box("Concrete test cube, 100 mm",press.transform,new Vector3(0,.06f,0),
            new Vector3(.1f,.1f,.1f),concrete);
        Save("Camp",lab);

        var gate=Root("Checkpoint_TruckWeighbridgeAndObjectBoard",new Vector3(1.5f,0,-36),groups["SiteAccess"]);
        Box("Truck platform scale",gate.transform,new Vector3(0,.06f,0),new Vector3(4.2f,.12f,7f),steel);
        for(int i=-1;i<=1;i+=2)
            Box("Scale ramp",gate.transform,new Vector3(0,.04f,i*4f),new Vector3(4.2f,.08f,1f),concrete);
        Save("SiteAccess",gate);

        var instruments=Root("Tools_InspectionAndFixings",new Vector3(-10,0,12),groups["Tools"]);
        var snap=Root("Snap_Fixators_StarAndChair",new Vector3(-3,0,0),instruments.transform);
        var star=Root("Rebar star spacer d12-16mm",new Vector3(0,.5f,0),snap.transform);
        Part("Plastic star body",PrimitiveType.Cylinder,star.transform,Vector3.zero,
            new Vector3(.18f,.025f,.18f),yellow);
        Part("Central rebar clip",PrimitiveType.Cylinder,star.transform,new Vector3(0,.04f,0),
            new Vector3(.075f,.035f,.075f),black);
        var starPoint=Root("SnapPoint_12_to_16mm_rod",Vector3.zero,star.transform);
        var demoRod=Part("Vertical A500C demonstration rod",PrimitiveType.Cylinder,snap.transform,
            new Vector3(.27f,.7f,0),new Vector3(.045f,.7f,.045f),rebar);
        var snapAction=star.AddComponent<DemoSnapSpacer>();
        snapAction.snapPoint=starPoint.transform;
        snapAction.target=demoRod.transform;
        var clip=star.AddComponent<AudioSource>();
        clip.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Base+"/Sounds/SFX/SFX_Plastic_Rebar_Clip_Snap.wav");
        clip.playOnAwake=false;
        var chair=Root("Horizontal rebar chair",new Vector3(.7f,.3f,0),snap.transform);
        Box("Saddle",chair.transform,new Vector3(0,.15f,0),new Vector3(.4f,.08f,.16f),yellow);
        for(int i=-1;i<=1;i+=2) Bar("Plastic chair foot",chair.transform,
            new Vector3(i*.18f,.15f,0),new Vector3(i*.22f,-.2f,0),.04f,yellow);
        Root("SnapPoint_HorizontalRod",new Vector3(0,.23f,0),chair.transform);

        var lockObj=Root("Formwork wedge lock - separate sliding wedge",new Vector3(-1.5f,.45f,0),instruments.transform);
        Box("Cast iron clamping body",lockObj.transform,Vector3.zero,new Vector3(.55f,.35f,.25f),steel);
        var wedge=Box("Wedge_Movable_Downward",lockObj.transform,new Vector3(.23f,.12f,0),
            new Vector3(.13f,.6f,.16f),yellow);
        wedge.AddComponent<DemoMovePart>().localDisplacement=new Vector3(0,-.22f,0);
        var strike=wedge.AddComponent<AudioSource>();
        strike.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Base+"/Sounds/SFX/SFX_Hammer_Metal_Hit.wav");
        strike.playOnAwake=false;
        var hammer=Root("Carpenter hammer - grip pivot",new Vector3(0,.45f,0),instruments.transform);
        Bar("Ribbed fiberglass handle",hammer.transform,Vector3.zero,new Vector3(0,.75f,0),.09f,black);
        Box("Steel hammer head and claw",hammer.transform,new Vector3(0,.75f,0),
            new Vector3(.55f,.15f,.14f),steel);
        Root("GripPivot",Vector3.zero,hammer.transform);
        hammer.AddComponent<DemoPickup>();

        var vibrator=Root("Concrete immersion vibrator",new Vector3(2,0,0),instruments.transform);
        Box("Motor in protective cage",vibrator.transform,new Vector3(0,.5f,0),
            new Vector3(.7f,.7f,.5f),blue);
        Bar("Long flexible drive hose",vibrator.transform,new Vector3(.3f,.4f,0),
            new Vector3(1.4f,.3f,-.7f),.095f,black);
        Part("Steel cylindrical vibrating poker",PrimitiveType.Cylinder,vibrator.transform,
            new Vector3(1.45f,.2f,-.8f),new Vector3(.1f,.3f,.1f),steel);
        var vibratorAction=vibrator.AddComponent<DemoSiteAction>();
        vibratorAction.actionLabel="включить / выключить вибратор";
        vibratorAction.toggle=true;
        vibratorAction.startSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Base+"/Sounds/SFX/SFX_Concrete_Squelch.wav");
        vibratorAction.loopSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Base+"/Sounds/SFX/SFX_Vibrator_Motor_Loop.wav");
        vibrator.AddComponent<DemoPickup>();
        var level=Root("Optical level with adjustable tripod",new Vector3(-3,0,2.2f),instruments.transform);
        level.AddComponent<DemoPickup>().heldScale=.4f;
        for(int i=0;i<3;i++)
        {
            var angle=i*2f*Mathf.PI/3f;
            Bar("Aluminium telescopic tripod leg",level.transform,new Vector3(0,1.25f,0),
                new Vector3(Mathf.Cos(angle)*.6f,0,Mathf.Sin(angle)*.6f),.08f,steel);
        }
        Part("Optical telescope",PrimitiveType.Cylinder,level.transform,new Vector3(0,1.45f,0),
            new Vector3(.12f,.5f,.12f),white).transform.localRotation=Quaternion.Euler(0,0,90);
        Part("Bubble level",PrimitiveType.Sphere,level.transform,new Vector3(0,1.55f,0),
            new Vector3(.13f,.055f,.13f),yellow);
        for(int i=0;i<3;i++)
        {
            var screw=Part("Levelling screw - independent pivot "+i,PrimitiveType.Cylinder,
                level.transform,new Vector3(-.23f+i*.23f,1.25f,.14f),
                new Vector3(.055f,.09f,.055f),steel);
            var adjust=screw.AddComponent<DemoSiteAction>();
            adjust.movingPart=screw.transform;
            adjust.localRotation=new Vector3(0,75f,0);
            adjust.toggle=true;
        }
        var rod=Root("Telescopic geodetic staff 3-5 m",new Vector3(-1.5f,0,2.2f),instruments.transform);
        rod.AddComponent<DemoPickup>().heldScale=.4f;
        Box("Staff body",rod.transform,new Vector3(0,1.7f,0),new Vector3(.13f,3.4f,.045f),white);
        for(int i=0;i<34;i++)
            Box("Centimetre E-grade "+i,rod.transform,new Vector3(0,.08f+i*.1f,-.026f),
                new Vector3(i%5==0?.13f:.07f,.012f,.01f),i%10==0?red:black);
        var schmidt=Root("Mechanical Schmidt rebound hammer",new Vector3(0,.6f,2.2f),instruments.transform);
        Part("Cylindrical body",PrimitiveType.Cylinder,schmidt.transform,Vector3.zero,
            new Vector3(.1f,.34f,.1f),steel);
        var plunger=Part("Spring plunger",PrimitiveType.Cylinder,schmidt.transform,new Vector3(0,-.37f,0),
            new Vector3(.045f,.12f,.045f),black);
        var schmidtAction=schmidt.AddComponent<DemoSiteAction>();
        schmidtAction.actionLabel="измерить прочность склерометром";
        schmidtAction.movingPart=plunger.transform;
        schmidtAction.localTravel=new Vector3(0,.09f,0);
        schmidtAction.startSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Base+"/Sounds/SFX/SFX_Schmidt_Hammer_Click.wav");
        schmidt.AddComponent<DemoPickup>();
        Box("Strength MPa slider",schmidt.transform,new Vector3(.11f,.05f,0),
            new Vector3(.07f,.09f,.09f),yellow);
        var measures=Root("Steel measuring tape and laser distance meter",new Vector3(1.5f,.35f,2.2f),instruments.transform);
        var tape=Root("5 metre steel tape",new Vector3(-.3f,0,0),measures.transform);
        Box("5 metre steel tape case",tape.transform,Vector3.zero,
            new Vector3(.24f,.22f,.12f),yellow);
        tape.AddComponent<DemoPickup>();
        var rangefinder=Root("Laser rangefinder",new Vector3(.3f,0,0),measures.transform);
        Box("Laser rangefinder body",rangefinder.transform,Vector3.zero,
            new Vector3(.18f,.36f,.12f),black);
        Box("Laser emitter",rangefinder.transform,new Vector3(0,.19f,-.07f),
            new Vector3(.07f,.04f,.01f),red);
        rangefinder.AddComponent<DemoPickup>();
        Save("Tools",instruments);

        var infra=Root("Infrastructure_SiteFacilities",new Vector3(32,0,18),groups["Infrastructure"]);
        for(int i=0;i<4;i++)
        {
            var plate=Root("PAG or PDN road plate with joints and steel loops",new Vector3(-12+i*3.8f,.08f,-5),infra.transform);
            Box("Precast concrete slab",plate.transform,Vector3.zero,new Vector3(3.6f,.16f,2.4f),concrete);
            for(int side=-1;side<=1;side+=2)
                Part("Embedded steel lifting loop",PrimitiveType.Cylinder,plate.transform,
                    new Vector3(side*1.45f,.1f,0),new Vector3(.13f,.035f,.13f),steel);
            Box("Bitumen joint",plate.transform,new Vector3(1.82f,.02f,0),
                new Vector3(.035f,.08f,2.4f),black);
        }
        var walkway=Root("Timber pedestrian bridge with handrails",new Vector3(-6,0,0),infra.transform);
        for(int i=0;i<8;i++)
            Box("Planked walkway",walkway.transform,new Vector3(0,.15f,-2+i*.55f),
                new Vector3(1.5f,.12f,.5f),plywood);
        for(int x=-1;x<=1;x+=2)
        {
            for(int z=-1;z<=1;z+=2)
                Bar("Bridge handrail post",walkway.transform,new Vector3(x*.77f,.15f,z*2f),
                    new Vector3(x*.77f,1.2f,z*2f),.07f,steel);
            Bar("Bridge handrail",walkway.transform,new Vector3(x*.77f,1.15f,-2f),
                new Vector3(x*.77f,1.15f,2f),.075f,steel);
        }
        var bin=Root("Construction skip container 8 cubic metres",new Vector3(2,0,0),infra.transform);
        Box("8 m3 skip body",bin.transform,new Vector3(0,.8f,0),new Vector3(3f,1.6f,2f),blue);
        Box("Open top dark interior",bin.transform,new Vector3(0,1.61f,0),
            new Vector3(2.7f,.02f,1.7f),black);
        var shelter=Root("Worker shelter and smoking area",new Vector3(7,0,0),infra.transform);
        for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            Box("Shelter steel support",shelter.transform,new Vector3(x*1.4f,1.15f,z*.9f),
                new Vector3(.09f,2.3f,.09f),steel);
        Box("Corrugated canopy",shelter.transform,new Vector3(0,2.35f,0),
            new Vector3(3.2f,.11f,2.1f),blue);
        Box("Bench",shelter.transform,new Vector3(0,.55f,0),new Vector3(2f,.12f,.45f),plywood);
        Part("Metal ash barrel",PrimitiveType.Cylinder,shelter.transform,
            new Vector3(1,.37f,.5f),new Vector3(.27f,.37f,.27f),steel);
        Save("Infrastructure",infra);

        var office=Root("Camp_SiteOfficeFurniture",new Vector3(23,0,26),groups["Camp"]);
        Box("Supervisor conference table",office.transform,new Vector3(0,.75f,0),
            new Vector3(2.6f,.12f,1.3f),plywood);
        Box("Structural drawing KZh / KR",office.transform,new Vector3(0,.82f,0),
            new Vector3(1.3f,.01f,.9f),white);
        Box("Foreman's desk",office.transform,new Vector3(3,.75f,0),
            new Vector3(1.5f,.12f,.8f),plywood);
        for(int i=0;i<3;i++)
            Box("Work / safety journal",office.transform,new Vector3(2.6f+i*.22f,.84f,0),
                new Vector3(.18f,.035f,.27f),i==0?red:blue);
        var printer=Root("Office laser printer - click to print",new Vector3(3,.88f,.28f),office.transform);
        Box("Printer housing",printer.transform,Vector3.zero,new Vector3(.38f,.19f,.27f),white);
        var output=Box("Printed construction act - two pages",printer.transform,
            new Vector3(0,-.07f,-.18f),new Vector3(.22f,.012f,.26f),white);
        var printerAction=printer.AddComponent<DemoSiteAction>();
        printerAction.movingPart=output.transform;
        printerAction.localTravel=new Vector3(0,0,-.14f);
        printerAction.startSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Base+"/Sounds/SFX/SFX_Printer_Printing.wav");
        var helmets=Root("Helmet rack - white, orange, blue",new Vector3(-3,0,0),office.transform);
        Rack(helmets.transform,1.8f,1.8f,.7f,steel);
        for(int i=0;i<6;i++)
            Part("Construction hardhat",PrimitiveType.Sphere,helmets.transform,
                new Vector3(-.5f+(i%3)*.5f,.48f+(i/3)*.46f,0),
                new Vector3(.3f,.15f,.26f),i%3==0?white:(i%3==1?yellow:blue));
        var harness=Root("Safety harnesses with lanyards and hooks",new Vector3(-3,0,1.4f),office.transform);
        for(int i=0;i<3;i++)
        {
            Bar("Harness strap",harness.transform,new Vector3(i*.32f,1.4f,0),
                new Vector3(i*.32f,.45f,.3f),.035f,black);
            Part("Steel carabiner",PrimitiveType.Cylinder,harness.transform,
                new Vector3(i*.32f,.4f,.3f),new Vector3(.09f,.025f,.09f),steel);
        }
        Save("Camp",office);
        Ambient("AMB_Site_Office_Interior",new Vector3(23,1,26),groups["Camp"]);
        Ambient("AMB_Rebar_Workshop",new Vector3(-23,1,0),groups["Workshop"]);
    }
}
