using System.Linq;
using UnityEngine;

namespace LoneSoldier
{
    public sealed partial class Battle
    {
        [System.Serializable]
        sealed class Profile
        {
            public int coins=30, glory, owned, worn;
            public int[] ranks=new int[6];
            public bool actions=true, numbers=true, effects=true, fullScreen;
            public int fps;
        }
        const string SaveKey="LoneSoldier.Profile.v1";
        Profile profile;
        readonly int[] stacks=new int[6];
        static readonly string[] GearNames={"Vanguard helm","Steel cuirass","Iron greaves"};
        static readonly int[] Prices={20,40,30}, Defense={8,16,10};
        static readonly int[] BasePower={25,6,25,15,50,10}, Step={5,2,5,3,10,2};
        static readonly string[] SkillNames={"Iron Skin","Heavy Strike","Berserker","Eagle Eye","Second Wind","Shadow Step"};
        static readonly string[] Units={" Armor"," Damage","% Attack speed","% Crit chance"," HP restored","% Dodge"};
        int Power(int skill,int extra=0)=>BasePower[skill]+Step[skill]*(profile.ranks[skill]+extra);
        string Bonus(int i,int extra=0)=>"+"+Power(i,extra)+Units[i];
        int Price(int i)=>5*(1<<profile.ranks[i]);
        bool Worn(int i)=>(profile.worn & (1<<i))!=0;
        bool Owned(int i)=>(profile.owned & (1<<i))!=0;
        int earnedGlory;
        float baseArmor,baseCrit,baseDodge;
        int preview=-1;
        SkinnedMeshRenderer[] parts;
        Material[] original;
        Material steel,trim;
        GameObject helm;
        Mesh helmetMesh;
        void LoadProfile()
        {
            profile=PlayerPrefs.HasKey(SaveKey)?JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(SaveKey)):new Profile{fullScreen=Screen.fullScreen};
            baseArmor=player.armor; baseCrit=player.criticalChance; baseDodge=player.dodgeChance;
            parts=player.GetComponentsInChildren<SkinnedMeshRenderer>();
            original=parts.Select(r=>r.sharedMaterial).ToArray();
            Material Metal(string name,Color color)
            {
                var mat=new Material(original[0]){name=name};
                mat.SetTexture("_BaseMap",null);
                mat.SetColor("_BaseColor",color);
                mat.SetFloat("_Metallic",.42f);
                mat.SetFloat("_Smoothness",.48f);
                return mat;
            }
            steel=Metal("Forged steel",new Color32(121,148,166,255));
            trim=Metal("Bronze trim",new Color32(217,154,66,255));
            CreateHelm();
            Dress();
            ApplyDisplay();
        }
        void Save()
        {
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
        }
        void Reward()
        {
            int glory=index==enemies.Length ? 12 : 2;
            gold+=10; xp+=20; earnedGlory+=glory;
            profile.coins+=10; profile.glory+=glory;
            Save();
        }
        void Buy(int i)
        {
            if(!Owned(i))
            {
                if(profile.coins<Prices[i]) return;
                profile.coins-=Prices[i];
                profile.owned|=1<<i;
            }
            profile.worn^=1<<i;
            preview=-1;
            Save(); Dress(); Show(Page.Shop);
        }
        void Upgrade(int i)
        {
            if(profile.ranks[i]>=4 || profile.glory<Price(i)) return;
            profile.glory-=Price(i);
            profile.ranks[i]++;
            Save(); Show(Page.Upgrades);
        }
        void Dress()
        {
            bool Visible(int i)=>Worn(i) || preview==i;
            helm.SetActive(Visible(0));
            player.armor=baseArmor;
            for(int i=0;i<3;i++) if(Worn(i)) player.armor+=Defense[i];
            for(int i=0;i<parts.Length;i++)
            {
                var r=parts[i];
                if(r.name.EndsWith("Head_Hood")) r.enabled=!Visible(0);
                bool chest=Visible(1) && (r.name.EndsWith("_Body") || r.name.Contains("Pauldron"));
                bool legs=Visible(2) && r.name.EndsWith("_Boots");
                bool goldTrim=(Visible(1) && r.name.EndsWith("_Belts")) || (Visible(2) && r.name.EndsWith("_KneePads"));
                r.sharedMaterial=goldTrim?trim:chest||legs?steel:original[i];
            }
        }
        void CreateHelm()
        {
            // The baked head uses Z up, Y forward. Work in the same space so animation follows the face.
            var face=player.head.GetComponentsInChildren<MeshFilter>().First(m=>m.name=="SuperHero_Male");
            helm=new GameObject("Vanguard helm",typeof(MeshFilter),typeof(MeshRenderer));
            helm.transform.SetParent(face.transform,false);
            helm.transform.localPosition=new Vector3(0,.012f,1.60f);
            helm.transform.localRotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
            var vertices=new System.Collections.Generic.List<Vector3>();
            var triangles=new[]{new System.Collections.Generic.List<int>(),new System.Collections.Generic.List<int>()};
            void Band(float bottom,float top,float a,float b,int metal,int start=0,int end=32)
            {
                for(int i=start;i<end;i++)
                {
                    Vector3 Ring(int j,float h,float radius)
                    {
                        float angle=j*Mathf.PI/16;
                        return new Vector3(Mathf.Sin(angle)*.12f*radius,h,Mathf.Cos(angle)*.143f*radius);
                    }
                    int k=vertices.Count;
                    vertices.Add(Ring(i,bottom,a)); vertices.Add(Ring(i+1,bottom,a));
                    vertices.Add(Ring(i+1,top,b)); vertices.Add(Ring(i,top,b));
                    triangles[metal].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                }
            }
            Band(.126f,.14f,1.08f,1.05f,1);
            Band(.14f,.19f,1.05f,.85f,0);
            Band(.19f,.225f,.85f,.45f,0);
            Band(.225f,.24f,.45f,0,1);
            Band(-.048f,.127f,1.03f,1.04f,0,4,28);
            Band(-.06f,-.048f,1.05f,1.05f,1,4,28);
            Band(.005f,.127f,1.09f,1.08f,1,-1,1);
            helmetMesh=new Mesh{name="Vanguard"};
            helmetMesh.SetVertices(vertices);
            helmetMesh.subMeshCount=2;
            for(int i=0;i<2;i++) helmetMesh.SetTriangles(triangles[i],i);
            helmetMesh.RecalculateNormals();
            helm.GetComponent<MeshFilter>().sharedMesh=helmetMesh;
            helm.GetComponent<MeshRenderer>().sharedMaterials=new[]{steel,trim};
        }
    }
}
