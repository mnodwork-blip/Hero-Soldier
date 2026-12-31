using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using System.Linq;
using System.IO;

namespace LoneSoldier.Editor
{
    static class EquipmentSetup
    {
        const string Folder="Assets/_Game/Prefabs/";
        


        [MenuItem("Tools/Lone Soldier/Fit swords and shields")]
        static void Install()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            using var log = new StreamWriter("Library/GearReport.txt");
            try
            {
                var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder+"Soldier.controller");
                var graph=controller.layers[0].stateMachine;
                var state=graph.states.Select(s=>s.state).First(s=>s.name.StartsWith("Walk_"));
                var walk=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"Walk_Carry_Loop.anim");
                var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"Idle_Shield_Loop.anim");
                var march=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"Walk_Armed.anim");
                if(!march)
                {
                    march=Object.Instantiate(walk);
                    march.name="Walk_Armed";
                    var upper=AnimationUtility.GetCurveBindings(idle).Where(b=>b.path.Contains("/spine_01")).ToArray();
                    var curves=upper.Select(b=>{
                        var src=AnimationUtility.GetEditorCurve(idle,b);
                        var keys=src.keys;
                        float ratio=walk.length/idle.length;
                        for(int i=0;i<keys.Length;i++){
                            keys[i].time*=ratio;
                            keys[i].inTangent/=ratio;
                            keys[i].outTangent/=ratio;
                        }
                        return new AnimationCurve(keys);
                    }).ToArray();
                    AnimationUtility.SetEditorCurves(march,upper,curves);
                    march.EnsureQuaternionContinuity();
                    AssetDatabase.CreateAsset(march,Folder+"Walk_Armed.anim");
                    log.WriteLine("Upper body curves "+upper.Length);
                }
                // Solve spine rotation in the walking pelvis frame. Keep the leg and hip motion.
                var actor=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Player.prefab"));
                try
                {
                    var rig=actor.GetComponent<Soldier>().animator.gameObject;
                    var spine=rig.transform.Find("Armature/root/pelvis/spine_01");
                    var path=AnimationUtility.CalculateTransformPath(spine,rig.transform);
                    var rotations=Enumerable.Range(0,4).Select(i=>new AnimationCurve()).ToArray();
                    Quaternion last=Quaternion.identity;
                    for(int frame=0;frame<=60;frame++)
                    {
                        float t=frame/60f;
                        idle.SampleAnimation(rig,t*idle.length);
                        Quaternion upright=spine.rotation;
                        walk.SampleAnimation(rig,t*walk.length);
                        float swing=Mathf.Sin(4*Mathf.PI*t);
                        Quaternion q=Quaternion.Inverse(spine.parent.rotation)*Quaternion.Euler(5,swing*5,0)*upright;
                        float sign=Quaternion.Dot(last,q)<0?-1:1;
                        for(int j=0;j<4;j++){q[j]*=sign;rotations[j].AddKey(t*walk.length,q[j]);}
                        last=q;
                    }
                    var bindings="xyzw".Select(c=>EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+c)).ToArray();
                    AnimationUtility.SetEditorCurves(march,bindings,rotations);
                    march.EnsureQuaternionContinuity();
                    EditorUtility.SetDirty(march);
                    log.WriteLine("Spine corrected");
                }
                finally{Object.DestroyImmediate(actor);}
                state.name="Walk_Armed";
                state.motion=march;
                EditorUtility.SetDirty(state);
                foreach(string role in new[]{"Player","Enemy"})
                {
                    string file=Folder+role+".prefab";
                    using var scope=new PrefabUtility.EditPrefabContentsScope(file);
                    var unit=scope.prefabContentsRoot.GetComponent<Soldier>();
                    void Gear(string name,Transform hand,Vector3 pos,Quaternion rot,float scale)
                    {
                        var existing=hand.Find(name);
                        if(existing){existing.localRotation=rot;return;}
                        var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free Medivial Weapons/Prefabs/"+name+".prefab");
                        var item=(GameObject)PrefabUtility.InstantiatePrefab(asset,hand);
                        item.name=name;
                        item.transform.localPosition=pos;
                        item.transform.localRotation=rot;
                        item.transform.localScale=Vector3.one*scale;
                        log.WriteLine(name+" "+item.GetComponentInChildren<Renderer>().sharedMaterial.shader.name);
                    }
                    Gear("Sword",unit.rightHand,new Vector3(.032f,.106f,.008f),Quaternion.Euler(90,0,0)*Quaternion.Euler(0,55,0),.36f);
                    bool blue=role=="Player";
                    Gear(blue?"Round_Shield":"Hearter_Shield",unit.leftHand,new Vector3(.09f,.105f,blue?.015f:-.045f),
                        Quaternion.LookRotation(Vector3.right,Vector3.forward),blue?.335f:.39f);

                    // Keep the visible face, remove the lower rear neck hidden inside the hood.
                    var face=unit.head.GetComponentsInChildren<MeshFilter>().First(m=>m.name=="SuperHero_Male");
                    var fixedHead=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"HoodFace.asset");
                    if(!fixedHead)
                    {
                        fixedHead=Object.Instantiate(AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"SuperHero_Male.asset"));
                        var v=fixedHead.vertices;
                        var t=fixedHead.triangles;
                        var keep=new System.Collections.Generic.List<int>();
                        for(int i=0;i<t.Length;i+=3)
                        {
                            var p=(v[t[i]]+v[t[i+1]]+v[t[i+2]])/3;
                            var local=unit.transform.InverseTransformPoint(face.transform.TransformPoint(p));
                            if(local.z < .002f && local.y < 1.625f) continue;
                            if(local.y < 1.555f) continue;
                            keep.AddRange(new[]{t[i],t[i+1],t[i+2]});
                        }
                        log.WriteLine("Head indices "+t.Length+" -> "+keep.Count);
                        fixedHead.triangles=keep.ToArray();
                        AssetDatabase.CreateAsset(fixedHead,Folder+"HoodFace.asset");
                    }
                    face.sharedMesh=fixedHead;
                }
                AssetDatabase.SaveAssets();

            }
            catch(System.Exception e){log.WriteLine(e); Debug.LogException(e);}
        }
    }
}



