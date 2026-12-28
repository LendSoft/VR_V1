using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

public static class FirstAidSceneBuilder
{
    const string IntroPath="Assets/Scenes/Intro.unity", HubPath="Assets/Scenes/Hub.unity", PackPath="Assets/Scenes/PackAssembly.unity";
    static Material warm,teal,blue,red,graphite,green,lampGlow; static TMP_FontAsset font; static GameObject vignettePrefab;

    [MenuItem("Tools/First Aid/Build Scenes")]
    public static void BuildAll()
    {
        warm=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/WarmWhite.mat");
        teal=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ClinicTeal.mat");
        blue=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/SoftBlue.mat");
        red=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FirstAidRed.mat");
        graphite=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Graphite.mat");
        green=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/SuccessGreen.mat");
        lampGlow=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/LightPanelGlow.mat");
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        vignettePrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/TunnelingVignette/TunnelingVignette.prefab");
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(IntroPath)==null){if(!AssetDatabase.CopyAsset(HubPath,IntroPath)){Debug.LogError("Не удалось создать Intro из Hub.");return;}AssetDatabase.Refresh();}
        var intro=SceneManager.GetSceneByPath(IntroPath); if(!intro.IsValid())intro=EditorSceneManager.OpenScene(IntroPath,OpenSceneMode.Additive);
        var hub=SceneManager.GetSceneByPath(HubPath); if(!hub.IsValid())hub=EditorSceneManager.OpenScene(HubPath,OpenSceneMode.Additive);
        var pack=SceneManager.GetSceneByPath(PackPath); if(!pack.IsValid())pack=EditorSceneManager.OpenScene(PackPath,OpenSceneMode.Additive);
        BuildIntro(intro); BuildHub(hub); BuildPack(pack); EditorSceneManager.SetActiveScene(intro);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(IntroPath,true),new EditorBuildSettingsScene(HubPath,true),new EditorBuildSettingsScene(PackPath,true)};
        EditorSceneManager.SaveScene(intro); EditorSceneManager.SaveScene(hub); EditorSceneManager.SaveScene(pack);
        // Keep only the start scene loaded in the Editor. Each scene contains its own XR rig;
        // additive authoring scenes create duplicate interactors and exhaust XRI's registry.
        EditorSceneManager.CloseScene(pack,true); EditorSceneManager.CloseScene(hub,true); EditorSceneManager.SetActiveScene(intro);
        PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneWindows64,true);
        Debug.Log("VR аптечка: три сцены собраны и сохранены; в редакторе открыта только Intro.");
    }
    static void ClearGenerated(Scene scene)
    {
        foreach(var go in scene.GetRootGameObjects()) if(go.name.StartsWith("FA_")) Object.DestroyImmediate(go);
    }
    static GameObject New(string name,Scene scene)
    {
        var go=new GameObject(name); SceneManager.MoveGameObjectToScene(go,scene); return go;
    }
    static GameObject RoomBox(string name,Vector3 position,Vector3 size,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.position=position; go.transform.localScale=size;
        if(go.scene!=SceneManager.GetActiveScene()) SceneManager.MoveGameObjectToScene(go,SceneManager.GetActiveScene());
        var r=go.GetComponent<Renderer>(); if(r&&material)r.sharedMaterial=material; go.isStatic=true; return go;
    }
    static void RoomShell(string prefix)
    {
        RoomBox(prefix+"_Floor",new Vector3(0,-.05f,0),new Vector3(12,.1f,12),warm).AddComponent<TeleportationArea>();
        RoomBox(prefix+"_BackWall",new Vector3(0,1.5f,5.5f),new Vector3(12,3,.2f),warm);
        RoomBox(prefix+"_RearWall",new Vector3(0,1.5f,-5.5f),new Vector3(12,3,.2f),warm);
        RoomBox(prefix+"_LeftWall",new Vector3(-5.5f,1.5f,0),new Vector3(.2f,3,11),warm);
        RoomBox(prefix+"_RightWall",new Vector3(5.5f,1.5f,0),new Vector3(.2f,3,11),warm);
        RoomBox(prefix+"_Ceiling",new Vector3(0,3.05f,0),new Vector3(11,.16f,11),warm);
        RoomBox(prefix+"_CeilingTrim",new Vector3(0,2.88f,0),new Vector3(10.8f,.055f,10.8f),teal);
    }
    static void AddFixture(string prefix,Vector3 p,float intensity,float range)
    {
        var housing=RoomBox(prefix+"_LightHousing",new Vector3(p.x,2.91f,p.z),new Vector3(1.05f,.06f,.34f),graphite);
        housing.isStatic=true;
        var diffuser=RoomBox(prefix+"_LightDiffuser",new Vector3(p.x,2.87f,p.z),new Vector3(.88f,.025f,.23f),warm); if(lampGlow) diffuser.GetComponent<Renderer>().sharedMaterial=lampGlow;
        diffuser.isStatic=true;
        var lamp=New(prefix+"_PointLamp",SceneManager.GetActiveScene()); lamp.transform.position=new Vector3(p.x,2.78f,p.z);
        var light=lamp.AddComponent<Light>(); light.type=LightType.Point; light.color=new Color(1f,.88f,.70f); light.intensity=intensity; light.range=range; light.shadows=LightShadows.None;
    }

    static void AddMedicalDecor(string prefix,bool addTrolley)
    {
        // Wall-mounted medicine cabinet on the left wall, kept outside the walking path.
        var cabinet=RoomBox(prefix+"_MedicineCabinet",new Vector3(-5.18f,1.92f,-1.35f),new Vector3(.55f,1.12f,1.75f),teal);
        var door=RoomBox(prefix+"_CabinetDoor",new Vector3(-4.89f,1.92f,-1.35f),new Vector3(.035f,.88f,1.48f),warm);
        RoomBox(prefix+"_CabinetShelfTop",new Vector3(-4.87f,2.38f,-1.35f),new Vector3(.05f,.035f,1.52f),graphite);
        RoomBox(prefix+"_CabinetShelfBottom",new Vector3(-4.87f,1.45f,-1.35f),new Vector3(.05f,.035f,1.52f),graphite);
        RoomBox(prefix+"_CabinetCrossPlate",new Vector3(-4.86f,2.02f,-1.35f),new Vector3(.025f,.38f,.34f),warm);
        RoomBox(prefix+"_CabinetCrossV",new Vector3(-4.84f,2.02f,-1.35f),new Vector3(.02f,.27f,.08f),red);
        RoomBox(prefix+"_CabinetCrossH",new Vector3(-4.84f,2.02f,-1.35f),new Vector3(.02f,.08f,.27f),red);
        RoomBox(prefix+"_CabinetHandle",new Vector3(-4.84f,1.86f,-.79f),new Vector3(.045f,.16f,.045f),graphite);
        LabelWorld(door.transform,"МЕДИЦИНА",new Vector3(.021f,-.31f,0),Quaternion.Euler(0,90,0),.00055f,15,graphite.color);

        // A first-aid instruction board and a red cross sign on the front wall.
        var poster=RoomBox(prefix+"_FirstAidPoster",new Vector3(2.65f,1.92f,5.34f),new Vector3(1.45f,1.05f,.07f),warm);
        
        RoomBox(prefix+"_PosterLineA",new Vector3(2.65f,2.10f,5.285f),new Vector3(.92f,.025f,.025f),blue);
        RoomBox(prefix+"_PosterLineB",new Vector3(2.65f,1.98f,5.285f),new Vector3(1.08f,.025f,.025f),blue);
        RoomBox(prefix+"_PosterLineC",new Vector3(2.65f,1.86f,5.285f),new Vector3(.82f,.025f,.025f),blue);
        RoomBox(prefix+"_PosterLineD",new Vector3(2.65f,1.74f,5.285f),new Vector3(.98f,.025f,.025f),blue);
        RoomBox(prefix+"_WallCrossV",new Vector3(1.48f,2.15f,5.285f),new Vector3(.10f,.40f,.035f),red);
        RoomBox(prefix+"_WallCrossH",new Vector3(1.48f,2.15f,5.285f),new Vector3(.34f,.10f,.035f),red);
        LabelWorld(poster.transform,"ПЕРВАЯ ПОМОЩЬ",new Vector3(0,.36f,-.045f),Quaternion.Euler(0,180,0),.0007f,17,graphite.color);

        if(addTrolley)
        {
            // Rear supply counter adds visible clinical equipment without narrowing the central route.
            var counter=New(prefix+"_ClinicSupplyCounter",SceneManager.GetActiveScene());
            counter.transform.position=new Vector3(0,0,4.72f);
            counter.isStatic=true;
            DecoBox(counter.transform,"CounterTop",new Vector3(0,.92f,0),new Vector3(3.65f,.10f,.72f),teal);
            DecoBox(counter.transform,"CounterCabinetLeft",new Vector3(-1.12f,.46f,0),new Vector3(1.38f,.82f,.62f),warm);
            DecoBox(counter.transform,"CounterCabinetRight",new Vector3(1.12f,.46f,0),new Vector3(1.38f,.82f,.62f),warm);
            DecoBox(counter.transform,"CounterDrawerLeft",new Vector3(-1.12f,.67f,-.322f),new Vector3(1.18f,.22f,.035f),blue);
            DecoBox(counter.transform,"CounterDrawerRight",new Vector3(1.12f,.67f,-.322f),new Vector3(1.18f,.22f,.035f),blue);
            DecoBox(counter.transform,"DrawerHandleLeft",new Vector3(-1.12f,.67f,-.35f),new Vector3(.28f,.035f,.025f),graphite);
            DecoBox(counter.transform,"DrawerHandleRight",new Vector3(1.12f,.67f,-.35f),new Vector3(.28f,.035f,.025f),graphite);
            AddSupplyBottle(counter.transform,"CounterSanitizer",new Vector3(-1.25f,1.14f,-.10f),blue);
            AddSupplyBottle(counter.transform,"CounterAntiseptic",new Vector3(-.84f,1.14f,-.10f),green);
            AddSupplyBottle(counter.transform,"CounterSaline",new Vector3(-.43f,1.14f,-.10f),warm);
            DecoBox(counter.transform,"GloveBox",new Vector3(.48f,1.10f,-.08f),new Vector3(.56f,.30f,.42f),green);
            DecoBox(counter.transform,"GauzeBox",new Vector3(1.20f,1.10f,-.08f),new Vector3(.62f,.30f,.42f),warm);
            LabelWorld(counter.transform,"ПЕРЧАТКИ",new Vector3(.48f,1.255f,-.08f),Quaternion.Euler(-90,0,0),.00042f,11,graphite.color);
            LabelWorld(counter.transform,"МАРЛЯ",new Vector3(1.20f,1.255f,-.08f),Quaternion.Euler(-90,0,0),.00042f,11,graphite.color);
        }

        // Small clinical supply trolley with sanitizer, gauze and a sharps container.
        if(addTrolley)
        {
            var cart=New(prefix+"_SupplyTrolley",SceneManager.GetActiveScene());
            cart.transform.position=new Vector3(4.15f,0,-.65f);
            cart.isStatic=true;
            DecoBox(cart.transform,"CartUpperTray",new Vector3(0,.92f,0),new Vector3(1.18f,.065f,.78f),warm);
            DecoBox(cart.transform,"CartLowerTray",new Vector3(0,.38f,0),new Vector3(1.18f,.065f,.78f),teal);
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
            {
                DecoBox(cart.transform,"CartPost"+x+z,new Vector3(x*.53f,.64f,z*.34f),new Vector3(.055f,.56f,.055f),graphite);
                DecoCylinder(cart.transform,"CartWheel"+x+z,new Vector3(x*.53f,.11f,z*.34f),new Vector3(.12f,.07f,.12f),graphite,Quaternion.Euler(90,0,0));
            }
            AddSupplyBottle(cart.transform,"SanitizerBottle",new Vector3(-.34f,1.02f,-.12f),blue);
            AddSupplyBottle(cart.transform,"AntisepticBottle",new Vector3(0,1.02f,-.12f),green);
            AddSupplyBottle(cart.transform,"SalineBottle",new Vector3(.34f,1.02f,-.12f),warm);
            DecoBox(cart.transform,"GauzePack",new Vector3(-.29f,.51f,.12f),new Vector3(.34f,.16f,.25f),warm);
            DecoBox(cart.transform,"SharpsContainer",new Vector3(.34f,.54f,.12f),new Vector3(.26f,.24f,.27f),red);
            DecoBox(cart.transform,"SharpsContainerLid",new Vector3(.34f,.67f,.12f),new Vector3(.28f,.035f,.29f),graphite);
            DecoBox(cart.transform,"BandagePack",new Vector3(.20f,.51f,.12f),new Vector3(.42f,.16f,.25f),blue);
        }
    }

    static void AddSupplyBottle(Transform parent,string name,Vector3 position,Material body)
    {
        var bottle=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bottle.name=name;
        bottle.transform.SetParent(parent,false);
        bottle.transform.localPosition=position;
        bottle.transform.localScale=new Vector3(.105f,.15f,.105f);
        var collider=bottle.GetComponent<Collider>(); if(collider)Object.DestroyImmediate(collider);
        var renderer=bottle.GetComponent<Renderer>(); if(renderer)renderer.sharedMaterial=body;
        DecoCylinder(parent,name+"_Cap",position+new Vector3(0,.16f,0),new Vector3(.058f,.045f,.058f),graphite,Quaternion.identity);
        DecoBox(parent,name+"_Label",position+new Vector3(0,.015f,-.054f),new Vector3(.075f,.10f,.009f),warm);
    }

    static void AddDirectional(string name,Color color,float intensity)
    {
        var go=New(name,SceneManager.GetActiveScene()); go.transform.rotation=Quaternion.Euler(48,-28,0);
        var l=go.AddComponent<Light>();l.type=LightType.Directional;l.color=color;l.intensity=intensity;l.shadows=LightShadows.Soft;
    }

    static void BuildIntro(Scene scene)
    {
        EditorSceneManager.SetActiveScene(scene); ClearGenerated(scene);
        RoomShell("FA_Intro");
        AddMedicalDecor("FA_Intro",true);
        AddDirectional("FA_Intro_DirectionalLight",new Color(.84f,.92f,1f),.75f);
        AddFixture("FA_Intro_CeilingFixtureA",new Vector3(-2,0,1.7f),1.25f,7);
        AddFixture("FA_Intro_CeilingFixtureB",new Vector3(2,0,1.7f),1.25f,7);
        RoomBox("FA_Intro_DisplayTable",new Vector3(0,.74f,3.30f),new Vector3(3.35f,.12f,1.35f),teal);
        for(int i=0;i<4;i++){float x=(i%2==0?-1.35f:1.35f),z=i<2?2.85f:3.75f;RoomBox("FA_Intro_DisplayLeg"+i,new Vector3(x,.37f,z),new Vector3(.14f,.74f,.14f),graphite);}
        New("FA_Intro_Progress",scene).AddComponent<ProgressManager>();
        var manager=New("FA_Intro_State",scene);var actions=manager.AddComponent<SceneUIController>();manager.AddComponent<AudioFeedback>();
        CreateMedicalItem("bandage","БИНТ",new Vector3(-.98f,.90f,3.30f));
        CreateMedicalItem("gauze","МАРЛЯ",new Vector3(-.34f,.90f,3.30f));
        CreateMedicalItem("gloves","ПЕРЧАТКИ",new Vector3(.34f,.90f,3.30f));
        CreateMedicalItem("thermometer","ТЕРМОМЕТР",new Vector3(.98f,.90f,3.30f));
        var cv=Canvas3D("FA_Intro_Board",new Vector3(0,1.66f,1.82f),Quaternion.identity,.00135f);
        Panel(cv,Vector2.zero,new Vector2(980,650),new Color(.035f,.12f,.15f,.96f));
        Label(cv,"ТРЕНАЖЁР АПТЕЧКИ",new Vector2(0,245),new Vector2(900,80),48,Color.white,FontStyles.Bold);
        Label(cv,"Учебная комплектация аптечки первой помощи",new Vector2(0,180),new Vector2(880,52),27,new Color(.67f,.9f,.92f));
        Label(cv,"Осмотрите медицинские предметы в комнате. В следующей комнате откройте крышку аптечки, возьмите бинт, марлю, перчатки и термометр и разложите их по подходящим подписанным ячейкам.",new Vector2(0,65),new Vector2(850,170),24,Color.white);
        ButtonUI(cv,"ВОЙТИ В КАБИНЕТ",new Vector2(0,-242),new Vector2(440,68),()=>actions.ReturnToMenu());
        AddVignette(scene);
    }

    static void BuildHub(Scene scene)
    {
        EditorSceneManager.SetActiveScene(scene); ClearGenerated(scene);
        RoomShell("FA_Hub"); AddMedicalDecor("FA_Hub",false); RoomBox("FA_Hub_Accent",new Vector3(0,2.45f,5.36f),new Vector3(4.5f,.12f,.08f),teal);
        AddFixture("FA_Hub_FixtureA",new Vector3(-2,0,1.6f),1.25f,7); AddFixture("FA_Hub_FixtureB",new Vector3(2,0,1.6f),1.25f,7);
        RoomBox("FA_Hub_DeskTop",new Vector3(0,.72f,2.85f),new Vector3(2.8f,.12f,1.1f),teal);
        RoomBox("FA_Hub_DeskLegL",new Vector3(-1.15f,.36f,2.85f),new Vector3(.14f,.72f,.14f),graphite);
        RoomBox("FA_Hub_DeskLegR",new Vector3(1.15f,.36f,2.85f),new Vector3(.14f,.72f,.14f),graphite);
        New("FA_Hub_Progress",scene).AddComponent<ProgressManager>();
        var manager=New("FA_Hub_State",scene); var actions=manager.AddComponent<SceneUIController>(); manager.AddComponent<AudioFeedback>();
        var cv=Canvas3D("FA_Hub_Menu",new Vector3(0,1.62f,2),Quaternion.identity,.0016f);
        Panel(cv,Vector2.zero,new Vector2(900,600),new Color(.035f,.12f,.15f,.94f));
        Label(cv,"ВИРТУАЛЬНАЯ АПТЕЧКА",new Vector2(0,205),new Vector2(820,95),52,Color.white,FontStyles.Bold);
        Label(cv,"Тренажёр комплектации аптечки первой помощи",new Vector2(0,130),new Vector2(820,58),27,new Color(.67f,.9f,.92f));
        Label(cv,"Возьмите 4 предмета и разложите их по подходящим местам.\nПрогресс сохранится при возврате в меню.",new Vector2(0,52),new Vector2(800,86),24,Color.white);
        Label(cv,"Инструктор: откройте крышку и аккуратно соберите комплект.",new Vector2(0,-12),new Vector2(800,42),18,new Color(.72f,.9f,.9f));
        ButtonUI(cv,"НАЧАТЬ ТРЕНИРОВКУ",new Vector2(0,-75),new Vector2(430,72),()=>actions.StartTraining());
        ButtonUI(cv,"СБРОСИТЬ ПРОГРЕСС",new Vector2(0,-164),new Vector2(430,62),()=>actions.ResetProgress());
        ButtonUI(cv,"ВЫЙТИ ИЗ ИГРЫ",new Vector2(0,-242),new Vector2(430,62),()=>actions.QuitGame());
        AddVignette(scene);
    }
    static void BuildPack(Scene scene)
    {
        EditorSceneManager.SetActiveScene(scene); ClearGenerated(scene);
        RoomShell("FA_Pack"); AddMedicalDecor("FA_Pack",true); RoomBox("FA_Pack_Accent",new Vector3(0,2.45f,5.36f),new Vector3(4.5f,.12f,.08f),teal);
        AddDirectional("FA_Pack_DirectionalLight",new Color(.84f,.92f,1f),.8f);
        AddFixture("FA_Pack_CeilingFixtureA",new Vector3(-2,0,1.65f),1.5f,8);
        AddFixture("FA_Pack_CeilingFixtureB",new Vector3(2,0,1.65f),1.5f,8);
        AddFixture("FA_Pack_CeilingFixtureC",new Vector3(0,0,4.2f),1.15f,7);
        RoomBox("FA_Pack_TableTop",new Vector3(0,.74f,2.72f),new Vector3(3.2f,.12f,1.85f),teal);
        for(int i=0;i<4;i++){float x=(i%2==0?-1:1)*1.35f,z=i<2?2.02f:3.42f;RoomBox("FA_Pack_TableLeg"+i,new Vector3(x,.37f,z),new Vector3(.15f,.74f,.15f),graphite);}
        New("FA_Pack_Progress",scene).AddComponent<ProgressManager>();
        var manager=New("FA_Pack_State",scene);manager.AddComponent<SceneUIController>();manager.AddComponent<AudioFeedback>();
        AddVignette(scene);
        CreateCase();
        CreatePackUI();
        CreatePackingContents();
        CreatePackNavigationButtons();
    }

    static void CreatePackNavigationButtons()
    {
        var cv=Canvas3D("FA_Pack_Navigation",new Vector3(.93f,1.58f,2.50f),Quaternion.identity,.0012f);
        Panel(cv,Vector2.zero,new Vector2(420,250),new Color(.035f,.12f,.15f,.94f));
        ButtonUI(cv,"РЕСТАРТ",new Vector2(0,55),new Vector2(360,64),()=>{var c=Object.FindAnyObjectByType<SceneUIController>();if(c)c.RestartTraining();});
        ButtonUI(cv,"В ГЛАВНОЕ МЕНЮ",new Vector2(0,-35),new Vector2(360,64),()=>{var c=Object.FindAnyObjectByType<SceneUIController>();if(c)c.ReturnToMenu();});
    }

    static void CreateCase()
    {
        var scene=SceneManager.GetActiveScene();
        var baseObject=BeveledBox("FA_Kit_Base",null,new Vector3(0,.86f,2.82f),new Vector3(1.52f,.18f,.94f),.07f,red,true);
        var baseBody=baseObject.AddComponent<Rigidbody>();baseBody.isKinematic=true;baseBody.useGravity=false;
        DecoBox(baseObject.transform,"FoamInterior",new Vector3(0,.096f,0),new Vector3(1.37f,.018f,.80f),graphite);
        DecoBox(baseObject.transform,"FrontSeam",new Vector3(0,.03f,-.476f),new Vector3(1.35f,.035f,.018f),blue);
        DecoBox(baseObject.transform,"LeftLatch",new Vector3(-.55f,.015f,-.49f),new Vector3(.18f,.12f,.07f),warm);
        DecoBox(baseObject.transform,"RightLatch",new Vector3(.55f,.015f,-.49f),new Vector3(.18f,.12f,.07f),warm);
        DecoCylinder(baseObject.transform,"HandleGrip",new Vector3(0,-.005f,-.56f),new Vector3(.24f,.07f,.07f),graphite,Quaternion.Euler(0,0,90));
        DecoBox(baseObject.transform,"HandleMountL",new Vector3(-.2f,-.005f,-.51f),new Vector3(.06f,.11f,.06f),warm);
        DecoBox(baseObject.transform,"HandleMountR",new Vector3(.2f,-.005f,-.51f),new Vector3(.06f,.11f,.06f),warm);

        var lid=BeveledBox("FA_Kit_Hinged_Lid",null,new Vector3(0,.999f,2.82f),new Vector3(1.52f,.12f,.94f),.065f,red,true);
        var lidBody=lid.AddComponent<Rigidbody>();lidBody.mass=.8f;lidBody.useGravity=true;
        var hinge=lid.AddComponent<HingeJoint>();hinge.connectedBody=baseBody;hinge.axis=Vector3.right;
        Vector3 hingePoint=new Vector3(0,.93f,3.29f);hinge.anchor=lid.transform.InverseTransformPoint(hingePoint);hinge.connectedAnchor=baseObject.transform.InverseTransformPoint(hingePoint);
        hinge.useLimits=true;var limits=hinge.limits;limits.min=0;limits.max=112;hinge.limits=limits;
        var grab=lid.AddComponent<XRGrabInteractable>();grab.throwOnDetach=false;
        DecoBox(lid.transform,"MedicalBadge",new Vector3(0,.064f,-.02f),new Vector3(.40f,.018f,.30f),warm);
        DecoBox(lid.transform,"CrossVertical",new Vector3(0,.077f,-.02f),new Vector3(.075f,.018f,.23f),red);
        DecoBox(lid.transform,"CrossHorizontal",new Vector3(0,.078f,-.02f),new Vector3(.25f,.018f,.075f),red);
        LabelWorld(lid.transform,"АПТЕЧКА",new Vector3(0,.073f,.25f),Quaternion.Euler(-90,0,0),.0010f,20,Color.white);
        DecoBox(baseObject.transform,"SideRidgeL",new Vector3(-.73f,.02f,0),new Vector3(.035f,.05f,.78f),graphite);
        DecoBox(baseObject.transform,"SideRidgeR",new Vector3(.73f,.02f,0),new Vector3(.035f,.05f,.78f),graphite);
    }

    static void CreatePackingContents()
    {
        string[] ids={"bandage","gauze","gloves","thermometer"};
        string[] labels={"БИНТ","МАРЛЯ","ПЕРЧАТКИ","ТЕРМОМЕТР"};
        Vector3[] positions={new Vector3(-.98f,.90f,1.98f),new Vector3(-.34f,.90f,1.98f),new Vector3(.34f,.90f,1.98f),new Vector3(.98f,.90f,1.98f)};
        for(int i=0;i<4;i++)
        {
            float x=-.48f+i*.32f;
            var slot=BeveledBox("FA_Slot_"+ids[i],null,new Vector3(x,.962f,2.79f),new Vector3(.285f,.06f,.31f),.025f,i%2==0?blue:teal,true);
            slot.GetComponent<Collider>().isTrigger=true;
            var ps=slot.AddComponent<PackingSlot>();ps.requiredItemId=ids[i];ps.controller=Object.FindAnyObjectByType<PackingController>();
            LabelWorld(slot.transform,labels[i],new Vector3(0,.036f,0),Quaternion.Euler(-90,0,0),.00075f,14,Color.white);
            CreateMedicalItem(ids[i],labels[i],positions[i]);
        }
    }

    static void CreateMedicalItem(string id,string label,Vector3 position)
    {
        var root=new GameObject("FA_Item_"+id);root.transform.position=position;
        var rb=root.AddComponent<Rigidbody>();rb.mass=.22f;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        Collider collider;
        switch(id)
        {
            case "bandage": var roll=root.AddComponent<CapsuleCollider>();roll.direction=0;roll.radius=.065f;roll.height=.21f;collider=roll;break;
            case "gauze": var pouch=root.AddComponent<BoxCollider>();pouch.size=new Vector3(.24f,.11f,.18f);collider=pouch;break;
            case "gloves": var pair=root.AddComponent<BoxCollider>();pair.size=new Vector3(.28f,.07f,.17f);collider=pair;break;
            default: var thermo=root.AddComponent<BoxCollider>();thermo.size=new Vector3(.075f,.23f,.075f);collider=thermo;break;
        }
        var interactable=root.AddComponent<XRGrabInteractable>();interactable.throwOnDetach=false;interactable.movementType=XRGrabInteractable.MovementType.Kinematic;interactable.colliders.Add(collider);
        var item=root.AddComponent<KitItem>();item.itemId=id;
        if(id=="bandage")
        {
            DecoCylinder(root.transform,"BandageRoll",Vector3.zero,new Vector3(.07f,.075f,.07f),warm,Quaternion.Euler(0,0,90));
            DecoCylinder(root.transform,"InnerCardboard",Vector3.zero,new Vector3(.024f,.078f,.024f),graphite,Quaternion.Euler(0,0,90));
            DecoCylinder(root.transform,"PaperWrap1",new Vector3(-.047f,0,0),new Vector3(.071f,.007f,.071f),blue,Quaternion.Euler(0,0,90));
            DecoCylinder(root.transform,"PaperWrap2",new Vector3(.047f,0,0),new Vector3(.071f,.007f,.071f),blue,Quaternion.Euler(0,0,90));
            DecoBox(root.transform,"BandageSeal",new Vector3(0,.070f,0),new Vector3(.09f,.008f,.034f),red);
        }
        else if(id=="gauze")
        {
            BeveledBox("SterilePouch",root.transform,Vector3.zero,new Vector3(.24f,.105f,.18f),.025f,warm,false);
            DecoBox(root.transform,"PouchBlueBand",new Vector3(0,.056f,0),new Vector3(.22f,.008f,.045f),blue);
            DecoBox(root.transform,"PouchSeal",new Vector3(0,.045f,.084f),new Vector3(.22f,.028f,.012f),graphite);
            DecoBox(root.transform,"GauzeCrossV",new Vector3(0,.061f,-.025f),new Vector3(.022f,.008f,.07f),red);
            DecoBox(root.transform,"GauzeCrossH",new Vector3(0,.062f,-.025f),new Vector3(.07f,.008f,.022f),red);
            LabelWorld(root.transform,"STERILE\n7.5 cm",new Vector3(0,.061f,.035f),Quaternion.Euler(-90,0,0),.00042f,12,graphite.color);
        }
        else if(id=="gloves")
        {
            CreateGloveVisual(root.transform,-.075f,green);CreateGloveVisual(root.transform,.075f,blue);
            LabelWorld(root.transform,"NITRILE",new Vector3(0,.041f,-.065f),Quaternion.Euler(-90,0,0),.00042f,11,graphite.color);
        }
        else
        {
            BeveledBox("ThermometerBody",root.transform,Vector3.zero,new Vector3(.07f,.22f,.065f),.024f,warm,false);
            DecoBox(root.transform,"ThermometerScreen",new Vector3(0,.018f,-.034f),new Vector3(.046f,.050f,.008f),blue);
            DecoBox(root.transform,"ThermometerButton",new Vector3(0,-.055f,-.034f),new Vector3(.028f,.018f,.008f),red);
            DecoCylinder(root.transform,"MetalProbe",new Vector3(0,.12f,0),new Vector3(.018f,.065f,.018f),graphite,Quaternion.identity);
            LabelWorld(root.transform,"37.0",new Vector3(0,.019f,-.040f),Quaternion.identity,.00038f,9,Color.white);
            LabelWorld(root.transform,"°C",new Vector3(0,.12f,.041f),Quaternion.Euler(-90,0,0),.00038f,12,graphite.color);
        }
        LabelWorld(root.transform,label,new Vector3(0,.075f,0),Quaternion.Euler(-90,0,0),.00055f,13,graphite.color);
    }
    static void CreateGloveVisual(Transform parent,float x,Material material)
    {
        DecoCapsule(parent,"GlovePalm",new Vector3(x,0,0),new Vector3(.055f,.018f,.075f),material,Quaternion.identity);
        for(int i=0;i<4;i++)
        {
            float fx=x-.036f+i*.024f;
            DecoCapsule(parent,"GloveFinger"+i,new Vector3(fx,.003f,.072f),new Vector3(.010f,.012f,.045f),material,Quaternion.identity);
        }
        DecoCapsule(parent,"GloveThumb",new Vector3(x-.064f,.003f,.018f),new Vector3(.012f,.012f,.035f),material,Quaternion.Euler(0,0,-38));
        DecoBox(parent,"GloveCuff",new Vector3(x,0,-.066f),new Vector3(.09f,.025f,.018f),warm);
    }

    static GameObject BeveledBox(string name,Transform parent,Vector3 position,Vector3 size,float bevel,Material mat,bool collider)
    {
        var go=new GameObject(name);if(parent!=null){go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localRotation=Quaternion.identity;go.transform.localScale=Vector3.one;}else go.transform.position=position;
        var mesh=new Mesh();mesh.name=name+" beveled mesh";
        float w=size.x,h=size.y,d=size.z,c=Mathf.Clamp(bevel,.002f,Mathf.Min(w,h,d)*.2f);
        var verts=new Vector3[34];var points=new Vector2[]{new Vector2(-w/2+c,-d/2),new Vector2(w/2-c,-d/2),new Vector2(w/2,-d/2+c),new Vector2(w/2,d/2-c),new Vector2(w/2-c,d/2),new Vector2(-w/2+c,d/2),new Vector2(-w/2,d/2-c),new Vector2(-w/2,-d/2+c)};
        for(int i=0;i<8;i++){verts[i]=new Vector3(points[i].x,h/2,points[i].y);verts[i+8]=new Vector3(points[i].x,h/2-c,points[i].y);verts[i+16]=new Vector3(points[i].x,-h/2+c,points[i].y);verts[i+24]=new Vector3(points[i].x,-h/2,points[i].y);}
        verts[32]=new Vector3(0,h/2,0);verts[33]=new Vector3(0,-h/2,0);
        var tris=new System.Collections.Generic.List<int>();
        for(int ring=0;ring<3;ring++)for(int i=0;i<8;i++){int a=ring*8+i,b=ring*8+(i+1)%8,c1=(ring+1)*8+i,d1=(ring+1)*8+(i+1)%8;tris.Add(a);tris.Add(b);tris.Add(c1);tris.Add(b);tris.Add(d1);tris.Add(c1);}
        for(int i=0;i<8;i++){tris.Add(32);tris.Add((i+1)%8);tris.Add(i);tris.Add(33);tris.Add(24+i);tris.Add(24+(i+1)%8);}
        mesh.vertices=verts;mesh.triangles=tris.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
        var filter=go.AddComponent<MeshFilter>();filter.sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
        if(collider)go.AddComponent<BoxCollider>();
        return go;
    }
    static void DecoBox(Transform parent,string name,Vector3 localPos,Vector3 size,Material mat)
    {
        var go=BeveledBox(name,parent,localPos,size,Mathf.Min(size.x,size.y,size.z)*.18f,mat,false);
    }
    static void DecoCylinder(Transform parent,string name,Vector3 localPos,Vector3 scale,Material mat,Quaternion rotation)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=localPos;go.transform.localRotation=rotation;go.transform.localScale=scale;
        var c=go.GetComponent<Collider>();if(c)Object.DestroyImmediate(c);var r=go.GetComponent<Renderer>();if(r&&mat)r.sharedMaterial=mat;
    }
    static void DecoCapsule(Transform parent,string name,Vector3 localPos,Vector3 scale,Material mat,Quaternion rotation)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Capsule);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=localPos;go.transform.localRotation=rotation;go.transform.localScale=scale;
        var c=go.GetComponent<Collider>();if(c)Object.DestroyImmediate(c);var r=go.GetComponent<Renderer>();if(r&&mat)r.sharedMaterial=mat;
    }
    static void CreatePackUI()
    {
        var hud=Canvas3D("FA_Pack_HUD",new Vector3(1.72f,1.58f,2.50f),Quaternion.identity,.0012f);
        Panel(hud,Vector2.zero,new Vector2(520,510),new Color(.035f,.12f,.15f,.94f));
        var checklist=Label(hud,"",new Vector2(0,75),new Vector2(480,365),31,Color.white);
        Label(hud,"Перетащите предмет в ячейку с такой же подписью.",new Vector2(0,-190),new Vector2(460,80),19,new Color(.7f,.9f,.9f));
        var finish=ButtonUI(hud,"ГОТОВО — В МЕНЮ",new Vector2(0,-248),new Vector2(380,58),()=>{var m=Object.FindAnyObjectByType<SceneUIController>();if(m)m.ReturnToMenu();});finish.gameObject.SetActive(false);
        var pc=New("FA_Pack_Controller",SceneManager.GetActiveScene()).AddComponent<PackingController>();pc.checklist=checklist;pc.finishButton=finish.gameObject;
        var instructions=Canvas3D("FA_Pack_Instructions",new Vector3(-1.76f,1.54f,2.48f),Quaternion.identity,.00103f);
        Panel(instructions,Vector2.zero,new Vector2(440,450),new Color(.035f,.12f,.15f,.92f));
        Label(instructions,"ИНСТРУКТОР\n\n1. Захватите аптечку за ручку и откройте крышку.\n\n2. Возьмите бинт, пакет марли, перчатки и термометр.\n\n3. Поместите предметы в подписанные ячейки.\n\n",Vector2.zero,new Vector2(405,430),20,Color.white);
    }

    static void AddVignette(Scene scene)
    {
        Transform rig=null;foreach(var root in scene.GetRootGameObjects())if(root.name=="XR Origin (XR Rig)")rig=root.transform;if(rig==null)return;
        var cam=rig.Find("Camera Offset/Main Camera");var move=rig.Find("Locomotion/Move");if(cam==null||move==null)return;
        for(int i=cam.childCount-1;i>=0;i--){var child=cam.GetChild(i);if(child.name=="TunnelingVignette")Object.DestroyImmediate(child.gameObject);}
        foreach(string hand in new[]{"Left Controller","Right Controller"})
        {
            var near=rig.Find("Camera Offset/"+hand+"/Near-Far Interactor");if(near!=null){var interactor=near.GetComponent<NearFarInteractor>();if(interactor!=null){interactor.enableUIInteraction=true;interactor.farAttachMode=UnityEngine.XR.Interaction.Toolkit.Attachment.InteractorFarAttachMode.Far;}}
            var rayRoot=rig.Find("Camera Offset/"+hand+"/Teleport Interactor");if(rayRoot!=null){var ray=rayRoot.GetComponent<XRRayInteractor>();if(ray!=null)ray.enableUIInteraction=true;}
        }
        var fly=move.GetComponent<DynamicMoveProvider>();if(fly!=null)fly.enableFly=false;
        if(vignettePrefab==null)return;
        var go=(GameObject)PrefabUtility.InstantiatePrefab(vignettePrefab,scene);go.name="TunnelingVignette";go.transform.SetParent(cam,false);
        var so=new SerializedObject(go.GetComponent<TunnelingVignetteController>());var p=so.FindProperty("m_LocomotionVignetteProviders");p.arraySize=1;var el=p.GetArrayElementAtIndex(0);
        el.FindPropertyRelative("m_LocomotionProvider").objectReferenceValue=fly;el.FindPropertyRelative("m_Enabled").boolValue=true;el.FindPropertyRelative("m_OverrideDefaultParameters").boolValue=false;so.ApplyModifiedPropertiesWithoutUndo();
    }
    static Canvas Canvas3D(string name,Vector3 pos,Quaternion rot,float scale)
    {
        var go=New(name,SceneManager.GetActiveScene());var canvas=go.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        var rt=(RectTransform)go.transform;rt.sizeDelta=new Vector2(900,600);rt.position=pos;rt.rotation=rot;rt.localScale=Vector3.one*scale;
        go.AddComponent<CanvasScaler>();go.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();return canvas;
    }
    static void Panel(Canvas canvas,Vector2 pos,Vector2 size,Color color)
    {
        var go=new GameObject("Panel",typeof(RectTransform),typeof(Image));go.transform.SetParent(canvas.transform,false);var rt=(RectTransform)go.transform;rt.anchoredPosition=pos;rt.sizeDelta=size;go.GetComponent<Image>().color=color;
    }
    static TMP_Text Label(Canvas canvas,string text,Vector2 pos,Vector2 size,float fontSize,Color color,FontStyles style=FontStyles.Normal)
    {
        var go=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(canvas.transform,false);var rt=(RectTransform)go.transform;rt.anchoredPosition=pos;rt.sizeDelta=size;
        var t=go.GetComponent<TextMeshProUGUI>();t.text=text;t.font=font;t.fontSize=fontSize;t.color=color;t.alignment=TextAlignmentOptions.Center;t.fontStyle=style;t.textWrappingMode=TextWrappingModes.Normal;return t;
    }
    static Button ButtonUI(Canvas canvas,string text,Vector2 pos,Vector2 size,System.Action click)
    {
        var go=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(canvas.transform,false);var rt=(RectTransform)go.transform;rt.anchoredPosition=pos;rt.sizeDelta=size;
        var image=go.GetComponent<Image>();image.color=new Color(.08f,.45f,.48f,1);var button=go.GetComponent<Button>();button.targetGraphic=image;
        var label=Label(canvas,text,pos,size,25,Color.white,FontStyles.Bold);label.transform.SetParent(go.transform,false);((RectTransform)label.transform).anchoredPosition=Vector2.zero;return button;
    }
    static void LabelWorld(Transform parent,string text,Vector3 pos,Quaternion rotation,float scale,float size,Color color)
    {
        var go=new GameObject("Label",typeof(RectTransform),typeof(TextMeshPro));go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localRotation=rotation;go.transform.localScale=Vector3.one*scale;
        var tmp=go.GetComponent<TextMeshPro>();tmp.text=text;tmp.font=font;tmp.fontSize=size;tmp.color=color;tmp.alignment=TextAlignmentOptions.Center;tmp.textWrappingMode=TextWrappingModes.Normal;
    }
}