using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoneSoldier.Editor
{
    static class RangerSetup
    {
        const string Folder = "Assets/_Game/Prefabs/";
        const string Controller = Folder + "Soldier.controller";
        static string PathOf(string guid) => AssetDatabase.GUIDToAssetPath(guid);

        const string SceneFile = "Assets/Scenes/Battle.unity";
        [MenuItem("Tools/Lone Soldier/Create missing battle assets")]
        static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            BuildAssets();
            if(!System.IO.File.Exists(SceneFile)) CreateScene();
        }
        static void BuildAssets()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(PathOf("53e4c096defb3134fa6fd91e46f65070"));
            var clips = AssetDatabase.LoadAllAssetsAtPath(PathOf("1986678103645324ba7b10acad643e4e"))
                .OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            var states = new[] {"Idle_Shield_Loop","Sword_Regular_A","Sword_Regular_B","Sword_Block",
                "Hit_Knockback","Sword_Heavy_Combo","Sword_Dash","Shield_OneShot","Walk_Carry_Loop"};
            var motions = states.Select(s => clips.First(c => c.name.EndsWith(s, StringComparison.Ordinal))).ToArray();
            var paths = model.GetComponentsInChildren<Transform>(true)
                .Select(t => AnimationUtility.CalculateTransformPath(t, model.transform)).ToArray();
            if (!AnimationUtility.GetCurveBindings(motions[1]).Any(b => b.path.EndsWith("hand_r") && paths.Contains(b.path)))
                throw new InvalidOperationException("Check Ranger and UAL2 hand_r animation paths");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(Controller);
                var graph = controller.layers[0].stateMachine;
                for(int i=0;i<states.Length;i++)
                {
                    var state = graph.AddState(states[i], new Vector3(330 + i%2*270, 40 + i/2*75, 0));
                    var motion = motions[i];
                    if(states[i].EndsWith("_Loop"))
                    {
                        motion = Object.Instantiate(motion);
                        motion.name = states[i];
                        var settings = AnimationUtility.GetAnimationClipSettings(motion);
                        settings.loopTime = true;
                        AnimationUtility.SetAnimationClipSettings(motion, settings);
                        AssetDatabase.CreateAsset(motion, Folder+states[i]+".anim");
                    }
                    state.motion = motion;
                    if(i==0) graph.defaultState = state;
                    else if(!states[i].EndsWith("_Loop"))
                    {
                        var back = state.AddTransition(graph.defaultState);
                        back.hasExitTime = true;
                        back.exitTime = .95f;
                        back.duration = .08f;
                    }
                }
            }
            Create("Player", "73b61bbda3a14bb47a66a68870a34d2e", model, controller);
            Create("Enemy", "63c5213f8d155724bb817b7d7b6cb0da", model, controller);
            AssetDatabase.SaveAssets();
        }

        static void Create(string role, string texture, GameObject model, AnimatorController controller)
        {
            var file = Folder + role + ".prefab";
            if(System.IO.File.Exists(file)) return;
            var root = new GameObject(role);
            try
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                var matPath = Folder + role + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if(!material)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PathOf(texture)));
                    material.SetFloat("_Smoothness", .22f);
                    AssetDatabase.CreateAsset(material, matPath);
                }
                foreach(var mesh in body.GetComponentsInChildren<SkinnedMeshRenderer>())
                    mesh.sharedMaterial = material;
                var unit = root.AddComponent<Soldier>();
                var bones = body.GetComponentsInChildren<Transform>(true);
                unit.head = bones.First(t=>t.name=="Head");
                unit.leftHand = bones.First(t=>t.name=="hand_l");
                unit.rightHand = bones.First(t=>t.name=="hand_r");
                if (!body.TryGetComponent(out unit.animator)) unit.animator = body.AddComponent<Animator>();
                unit.animator.runtimeAnimatorController = controller;
                unit.animator.applyRootMotion = false;
                if(role=="Enemy")
                {
                    unit.maxHealth=100; unit.armor=15; unit.damage=15; unit.attackInterval=1.2f;
                    unit.criticalChance=.1f; unit.blockChance=.2f; unit.dodgeChance=.05f;
                    unit.stabChance=.15f; unit.armorPenetration=0; unit.criticalMultiplier=1.5f;
                }
                AddFace(unit.head);
                body.transform.localRotation = Quaternion.Euler(0,180,0);
                if(!PrefabUtility.SaveAsPrefabAsset(root, file)) throw new Exception(file);
            }
            finally { Object.DestroyImmediate(root); }
        }


        static Material Surface(string key,Color color,string guid=null)
        {
            string path = Folder+key+".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",.15f);
            if(guid!=null) mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(PathOf(guid)));
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        static void AddFace(Transform head)
        {
            var source = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PathOf("8f02f0f531e0f4f4593d4393b8169436")));
            try
            {
                foreach(var r in source.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    bool skin = r.name=="SuperHero_Male";
                    string path = Folder+r.name+".asset";
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(!mesh)
                    {
                        mesh = new Mesh {name = skin ? "Ranger Head" : r.name};
                        r.BakeMesh(mesh);
                        if(skin)
                        {
                            var vertices = mesh.vertices;
                            var indices = mesh.triangles;
                            var keep = new System.Collections.Generic.List<int>();
                            bool Face(int n)
                            {
                                var v = r.transform.TransformPoint(vertices[n]);
                                return v.y > 1.505f && Mathf.Abs(v.x)<.133f;
                            }
                            for(int i=0;i<indices.Length;i+=3)
                                if(Face(indices[i]) && Face(indices[i+1]) && Face(indices[i+2]))
                                    keep.AddRange(new[]{indices[i],indices[i+1],indices[i+2]});
                            if(keep.Count<30) throw new Exception("Head extraction failed");
                            var used = keep.Distinct().ToArray();
                            var ids = used.Select((n,i)=>(n,i)).ToDictionary(p=>p.n,p=>p.i);
                            var normals=mesh.normals;
                            var uv=mesh.uv;
                            mesh.Clear();
                            mesh.vertices=used.Select(n=>vertices[n]).ToArray();
                            mesh.normals=used.Select(n=>normals[n]).ToArray();
                            mesh.uv=used.Select(n=>uv[n]).ToArray();
                            mesh.triangles=keep.Select(n=>ids[n]).ToArray();
                            mesh.RecalculateBounds();
                        }
                        AssetDatabase.CreateAsset(mesh,path);
                    }
                    var part = new GameObject(mesh.name);
                    part.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);
                    part.transform.localScale = r.transform.lossyScale;
                    part.transform.SetParent(head,true);
                    part.transform.localPosition *= .9f;
                    part.transform.localScale *= .9f;
                    part.AddComponent<MeshFilter>().sharedMesh=mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterial=skin
                        ? Surface("Skin",Color.white,"2b4575305fd14f842828b1cf9ea11099")
                        : r.name=="Eyes" ? Surface("Eyes",Color.white,"183c98e9e4986a74f8670c8208ddca8d")
                        : Surface("Brows",new Color(.12f,.07f,.04f));
                }
            }
            finally { Object.DestroyImmediate(source); }
        }

        static void CreateScene()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                GameObject Make(string name)
                {
                    var go=new GameObject(name);
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
                    return go;
                }
                Soldier Spawn(string role,float z,float angle)
                {
                    var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+role+".prefab"),scene);
                    go.transform.SetPositionAndRotation(Vector3.forward*z,Quaternion.Euler(0,angle,0));
                    return go.GetComponent<Soldier>();
                }
                var battle=Make("Duel").AddComponent<Battle>();
                battle.player=Spawn("Player",0,0);
                battle.enemies=Enumerable.Range(0,5).Select(i=>Spawn("Enemy",4+i*4,180)).ToArray();
                var cam=Make("Main Camera").AddComponent<Camera>();
                cam.tag="MainCamera";
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.57f,.67f,.72f);
                cam.fieldOfView=39;
                cam.transform.position=new Vector3(3.7f,1.97f,-.9f);
                cam.transform.LookAt(new Vector3(0,.92f,.7f));
                battle.view=cam;
                var sun=Make("Sun").AddComponent<Light>();
                sun.type=LightType.Directional;
                sun.intensity=1.6f;
                sun.color=new Color(1,.91f,.76f);
                sun.shadows=LightShadows.Soft;
                sun.transform.rotation=Quaternion.Euler(46,-55,0);
                void Ground(string name,Vector3 pos, Vector3 size,Color color)
                {
                    var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
                    go.name=name;
                    go.transform.position=pos;
                    go.transform.localScale=size;
                    go.GetComponent<Renderer>().sharedMaterial=Surface(name,color);
                }
                Ground("Field",new Vector3(0,-.11f,10),new Vector3(120,.2f,110),new Color(.32f,.39f,.27f));
                Ground("Road",new Vector3(0,-.1f,10),new Vector3(3.6f,.2f,80),new Color(.52f,.43f,.32f));
                if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,SceneFile)) throw new Exception(SceneFile);
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true); }
        }
    }
}


