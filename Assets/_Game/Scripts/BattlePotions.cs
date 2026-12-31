using UnityEngine;
using UnityEngine.UI;

namespace LoneSoldier
{
    public sealed partial class Battle
    {
        [Min(1)] public int potionHeal = 50;
        readonly bool[] consumed = new bool[2];
        readonly Button[] potionButtons = new Button[2];
        readonly Text[] potionLabels = new Text[2];
        readonly Image[] bottles = new Image[2];
        readonly RectTransform[] sparks = new RectTransform[12];
        readonly CanvasGroup[] opacity = new CanvasGroup[12];
        Sprite flask, shield;
        Text armorValue, enemyArmor, restored;
        float healStart = -10;
        float lastHeal;

        Sprite Icon(bool armor)
        {
            const int n=96;
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n];
            for(int j=0;j<n;j++)
            for(int i=0;i<n;i++)
            {
                float x=(i-47.5f)/48, y=(j-47.5f)/48, ax=Mathf.Abs(x);
                Color c=Color.clear;
                if(armor)
                {
                    float edge=Mathf.Min(.79f-ax,Mathf.Min(.94f-y-ax*.29f,y+.97f-ax*(.53f+.84f*ax)));
                    if(edge>=0) c=edge<.095f?Gold:x<0?new Color32(100,154,193,255):new Color32(54,99,143,255);
                }
                else
                {
                    float d=x*x+(y+.245f)*(y+.245f);
                    if(d<.487f || (ax<.276f && y>.31f && y<.69f))
                        c=new Color32(215,235,235,255);
                    if(d<.385f || (ax<.19f && y>.28f && y<.72f))
                        c=y>.12f+.04f*Mathf.Sin(x*8)?new Color32(70,89,103,255):
                            d>.29f?new Color32(160,24,50,255):new Color32(235,48,73,255);
                    if(ax<.22f && y>.68f && y<.94f) c=new Color32(183,119,67,255);
                    if(ax<.35f && y>.55f && y<.72f) c=Gold;
                    if((ax<.078f && Mathf.Abs(y+.27f)<.29f) || (ax<.29f && Mathf.Abs(y+.27f)<.078f)) c=Color.white;
                    if((x+.406f)*(x+.406f)+y*y<.009f) c=Paper;
                }
                pixels[j*n+i]=c;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return Sprite.Create(texture,new Rect(0,0,n,n),Center,100,0,SpriteMeshType.FullRect);
        }

        void BuildPotions()
        {
            if(!flask) flask=Icon(false);
            for(int i=0;i<2;i++)
            {
                int slot=i;
                var face=Action(screen,"",334+i*173,-383,159,78,()=>Drink(slot));
                potionButtons[i]=face.GetComponent<Button>();
                var palette=potionButtons[i].colors;
                palette.disabledColor=Ink;
                potionButtons[i].colors=palette;
                bottles[i]=Box(face,-44,0,57,57,Color.white,"Potion");
                bottles[i].sprite=flask;
                Label(face,i==0?"[Q]":"[E]",28,15,21,Gold);
                potionLabels[i]=Label(face,"Heal",28,-14,19,Paper);
            }
            for(int i=0;i<sparks.Length;i++)
            {
                var cross=Node(screen,"Healing",0,0,24,24);
                sparks[i]=cross;
                opacity[i]=cross.gameObject.AddComponent<CanvasGroup>();
                opacity[i].alpha=0;
                var green=new Color32(89,255,151,255);
                Box(cross,0,0,22,7,green);
                Box(cross,0,0,7,22,green);
            }
            restored=Label(screen,"",0,0,36,new Color32(100,255,151,255));
            restored.gameObject.AddComponent<Outline>().effectDistance=new Vector2(2,-2);
            RefreshPotions();
        }

        void Drink(int slot)
        {
            if(page!=Page.Combat || choosing || !Enemy || !player.Alive || consumed[slot] || player.Health>=player.maxHealth) return;
            float before=player.Health;
            player.Heal(potionHeal);
            consumed[slot]=true;
            HealBurst(player.Health-before);
            RefreshPotions();
        }

        void HealBurst(float amount)
        {
            if(amount<=0) return;
            lastHeal=amount;
            healStart=Time.time;
        }

        void RefreshPotions()
        {
            for(int i=0;i<2;i++)
            {
                bool used=consumed[i];
                potionButtons[i].interactable=!used && player.Alive && player.Health<player.maxHealth && Enemy && !choosing;
                bottles[i].color=used?new Color(.33f,.33f,.33f,.7f):Color.white;
                potionLabels[i].text=used?"USED":player.Health>=player.maxHealth?"FULL":"+"+potionHeal+" HP";
                potionLabels[i].color=used?Muted:Paper;
            }
            float time=Time.time-healStart;
            if(time>1.15f && !restored.enabled) return;
            float t=Mathf.Clamp01(time/1.15f);
            life.color=Color.Lerp(new Color32(132,255,146,255),Jade,Mathf.Clamp01(time*1.5f));
            var pos=view.WorldToViewportPoint(player.transform.position+Vector3.up*.95f);
            var center=Vector2.Scale(canvas.rect.size,new Vector2(pos.x-.5f,pos.y-.5f));
            for(int i=0;i<sparks.Length;i++)
            {
                float p=Mathf.Clamp01((t-(i%4)*.07f)/.79f);
                float pulse=Mathf.Sin(p*Mathf.PI);
                opacity[i].alpha=Mathf.Max(0,pulse);
                sparks[i].anchoredPosition=center+new Vector2(Mathf.Sin(2.4f*i+p*.85f)*(72+14*(i%4)), -157+335*p+36*(i%3));
                sparks[i].localScale=Vector3.one*(.42f+pulse*.78f);
            }
            restored.enabled=t<1;
            restored.text="+"+lastHeal.ToString("0.#")+" HP";
            restored.rectTransform.anchoredPosition=center+new Vector2(25,143+60*t);
            restored.color=new Color(.38f,1,.58f,Mathf.Clamp01((1-t)*3));
        }
    }
}
