using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace LoneSoldier
{
    public sealed partial class Battle
    {
        enum Page { Title, Guide, Combat, Skills, Pause, Results, Shop, Upgrades, Settings }
        Page page;
        RectTransform canvas, screen;
        Font titleFont, bodyFont;
        Texture2D shade;
        Sprite fade;
        static bool replay;

        Image life, foeLife, progress;
        Text hp, foeHp, stats, stage, level;
        static readonly Color Ink = new Color32(13,22,29,247), Gold = new Color32(235,190,111,255),
            Paper = new Color32(251,241,217,255), Muted = new Color32(176,196,197,255),
            Jade = new Color32(62,193,157,255), Red = new Color32(229,88,62,255);
        static readonly Vector2 Center = new Vector2(.5f,.5f);

        Color sky;
        Light portrait;
        Renderer[] terrain;
        int lastEscape=-10;

        void Start()
        {
            LoadProfile();
            sky=view.backgroundColor;
            terrain=System.Array.ConvertAll(new[]{"Road","Field"},name=>GameObject.Find(name)?.GetComponent<Renderer>());
            portrait=new GameObject("Portrait light").AddComponent<Light>();
            portrait.transform.position=player.transform.position+new Vector3(.7f,2.05f,1.4f);
            portrait.type=LightType.Point;
            portrait.range=3.7f;
            portrait.intensity=3.5f;
            portrait.color=new Color(1,.85f,.68f);
            bodyFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleFont=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","Liberation Serif","Arial"},64);
            if(!titleFont) titleFont=bodyFont;
            var go=new GameObject("Lone Soldier UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas=(RectTransform)go.transform;
            go.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            if(!EventSystem.current)
                new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            shade=new Texture2D(256,1,TextureFormat.RGBA32,false);
            shade.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<256;i++) shade.SetPixel(i,0,new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(58,202,i))));
            shade.Apply();
            fade=Sprite.Create(shade,new Rect(0,0,256,1),Center);
            Show(replay ? Page.Combat : Page.Title);
            replay=false;
        }

        void OnDestroy()
        {
            Time.timeScale=1;
            Destroy(steel); Destroy(trim); Destroy(helmetMesh);
            if(titleFont && titleFont!=bodyFont) Destroy(titleFont);
            if(flask){Destroy(flask.texture);Destroy(flask);}
            if(shield){Destroy(shield.texture);Destroy(shield);}
            if(fade) Destroy(fade);
            if(shade) Destroy(shade);
        }

        RectTransform Node(Transform parent,string id,float x,float y,float w,float h)
        {
            var rt=(RectTransform)new GameObject(id,typeof(RectTransform)).transform;
            rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=rt.pivot=Center;
            rt.sizeDelta=new Vector2(w,h);
            rt.anchoredPosition=new Vector2(x,y);
            return rt;
        }
        void Fill(RectTransform rt)
        {
            rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
            rt.offsetMin=rt.offsetMax=Vector2.zero;
        }
        Image Box(Transform p,float x,float y,float w,float h,Color color,string id="Rule")
        {
            var image=Node(p,id,x,y,w,h).gameObject.AddComponent<Image>();
            image.color=color;
            image.raycastTarget=false;
            return image;
        }
        Text Label(Transform p,string value,float x,float y,int size,Color color,bool serif=false,float w=660)
        {
            var t=Node(p,value,x,y,w,size*1.65f).gameObject.AddComponent<Text>();
            t.font=serif?titleFont:bodyFont;
            t.fontSize=size; t.color=color;
            t.raycastTarget=false; t.alignment=TextAnchor.MiddleCenter;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;
            t.verticalOverflow=VerticalWrapMode.Overflow;
            t.text=value;
            return t;
        }
        void Diamond(Transform p,float x,float y,float d,Color color)
        {
            Box(p,x,y,d,d,color,"Diamond").rectTransform.localRotation=Quaternion.Euler(0,0,45);
        }
        void Ornament(Transform p,float y,float w)
        {
            foreach(int sign in new[]{-1,1})
            {
                Box(p,sign*(w/4+15),y,w/2-30,1.6f,Gold);
                Diamond(p,sign*21,y,5,Gold);
            }
            Diamond(p,0,y,13,Gold);
            Diamond(p,0,y,7,Ink);
        }
        RectTransform Action(Transform p,string text,float x,float y,float w,float h,System.Action click,bool primary=false)
        {
            var frame=Box(p,x,y,w,h,Gold,text);
            var face=Box(frame.transform,0,0,w-3,h-3,Color.white,"Surface");
            face.raycastTarget=true;
            var b=face.gameObject.AddComponent<Button>();
            b.targetGraphic=face;
            var colors=b.colors;
            colors.normalColor=primary?Gold:Ink;
            colors.highlightedColor=primary?Paper:new Color32(61,78,82,255);
            colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=new Color32(160,131,81,255);
            colors.fadeDuration=.09f;
            b.colors=colors;
            b.onClick.AddListener(()=>click());
            if(text.Length>0) Label(face.transform,text,0,0,23,primary?Ink:Paper,false,w-8);
            return face.rectTransform;
        }
        void Reload(bool run)
        {
            replay=run;
            Time.timeScale=1;
            SceneManager.LoadScene(gameObject.scene.path);
        }
        void Escape()
        {
            if(Time.frameCount-lastEscape<3) return;
            lastEscape=Time.frameCount;
            if(page==Page.Settings) Show(settingsFromPause?Page.Pause:Page.Title);
            else if(page==Page.Shop || page==Page.Upgrades || page==Page.Guide) Show(Page.Title);
            else if(page==Page.Pause) Show(Page.Combat);
            else if(page==Page.Combat && !choosing && player.Alive && Enemy) Show(Page.Pause);
        }

#if UNITY_EDITOR
        // The Editor may route simulated key events through Game view instead of a device.
        void OnGUI()
        {
            var e=Event.current;
            if(e.type!=EventType.KeyDown) return;
            if(e.keyCode==KeyCode.Escape) Escape();
            else if(e.keyCode==KeyCode.Q) Drink(0);
            else if(e.keyCode==KeyCode.E) Drink(1);
            else if(page==Page.Skills && (int)e.keyCode>=(int)KeyCode.Alpha1 && (int)e.keyCode<=(int)KeyCode.Alpha3)
                Choose((int)e.keyCode-(int)KeyCode.Alpha1);
        }
#endif
        bool MenuInput()
        {
            var kb=Keyboard.current;
            if(kb!=null && kb.escapeKey.wasPressedThisFrame)
            {
                Escape();
                return true;
            }
            if(page==Page.Combat && kb!=null)
            {
                if(kb.qKey.wasPressedThisFrame) Drink(0);
                if(kb.eKey.wasPressedThisFrame) Drink(1);
            }
            if(page==Page.Skills && kb!=null)
            {
                if(kb.digit1Key.wasPressedThisFrame) Choose(0);
                else if(kb.digit2Key.wasPressedThisFrame) Choose(1);
                else if(kb.digit3Key.wasPressedThisFrame) Choose(2);
            }
            return page!=Page.Combat;
        }
        void Choose(int i)
        {
            if(!choosing) return;
            Pick(options[i]);
            Show(Page.Combat);
        }
        void Show(Page next)
        {
            if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
            if(page==Page.Shop && next!=Page.Shop){preview=-1;Dress();}
            if(next==Page.Settings && page!=next) settingsFromPause=page==Page.Pause;
            page=next;
            Time.timeScale=page==Page.Pause || (page==Page.Settings && settingsFromPause)?0:1;
            screen=Node(canvas,page.ToString(),0,0,0,0);
            Fill(screen);
            bool title=page==Page.Title || page==Page.Guide || page==Page.Shop;
            foreach(var r in terrain) if(r) r.enabled=!title;
            portrait.enabled=title;
            view.backgroundColor=title?new Color32(48,70,77,255):sky;
            if(page==Page.Combat){BuildHud();return;}
            bool intro=page==Page.Title || page==Page.Guide || page==Page.Shop;
            var dim=Box(screen,0,0,0,0,intro?new Color32(8,17,23,255):new Color32(7,14,21,212),"Backdrop");
            Fill(dim.rectTransform);
            if(intro) dim.sprite=fade;
            if(page==Page.Shop){Store();return;}
            if(page==Page.Upgrades){SkillTree();return;}
            if(page==Page.Settings){Settings();return;}
            var panel=Node(screen,"Content",intro?-405:0,0,680,800);
            if(page==Page.Title)
            {
                Ornament(panel,283,380);
                Label(panel,"L  O  N  E",0,199,68,Gold,true);
                Label(panel,"SOLDIER",0,102,117,Paper,true);
                Ornament(panel,13,470);
                Action(panel,"BEGIN RUN",0,-52,492,64,()=>Show(Page.Combat),true);
                Action(panel,"SHOP",-127,-133,238,60,()=>Show(Page.Shop));
                Action(panel,"SKILLS",127,-133,238,60,()=>Show(Page.Upgrades));
                Action(panel,"SETTINGS",-127,-207,238,60,()=>Show(Page.Settings));
                Action(panel,"HOW TO PLAY",127,-207,238,60,()=>Show(Page.Guide));
                Action(panel,"QUIT",0,-281,492,56,Quit);
                Label(panel,$"{profile.coins} GOLD       /       {profile.glory} GLORY",0,-353,21,Gold);
            }
            else if(page==Page.Guide)
            {
                Label(panel,"How to play",0,230,62,Paper,true);
                Ornament(panel,165,440);
                string[] guide={"Your soldier moves and fights automatically.","Defeat all five enemies to win.","Each kill earns 10 gold, 20 XP and 2 Glory.","Pick a skill every 40 XP. Win for 10 extra Glory.","Use 1, 2 or 3 to choose. Press Esc to pause.",$"Q and E each restore up to {potionHeal} HP once per run."};
                for(int i=0;i<guide.Length;i++) Label(panel,guide[i],0,96-i*52,24,Paper);
                Action(panel,"BACK",0,-230,350,65,()=>Show(Page.Title),true);
            }
            else if(page==Page.Skills)
            {
                Label(panel,"L E V E L   "+(1+xp/Threshold),0,260,24,Gold);
                Label(panel,"Choose a skill",0,185,64,Paper,true);
                Ornament(panel,114,480);
                for(int i=0;i<3;i++)
                {
                    int choice=i;
                    var card=Action(panel,"",(i-1)*410,-65,380,252,()=>Choose(choice));
                    int skill=options[i];
                    Diamond(card,0,68,39,Gold);
                    Label(card,(i+1).ToString(),0,68,26,Ink,true);
                    Label(card,SkillNames[skill].ToUpperInvariant(),0,0,29,Paper,true);
                    Box(card,0,-35,65,2,Gold);
                    Label(card,Bonus(skill),0,-75,24,Gold);
                }
                Label(panel,"Select a card or press 1, 2 or 3",0,-257,23,Muted);
            }
            else
            {
                bool paused=page==Page.Pause;
                Label(panel,paused?"Paused":player.Alive?"Victory":"Defeat",0,186,94,Paper,true);
                Ornament(panel,100,460);
                Label(panel,$"{index} / {enemies.Length}  KILLS       {gold}  GOLD       {xp}  XP       {earnedGlory}  GLORY",0,35,24,Gold);
                Action(panel,paused?"RESUME":"PLAY AGAIN",0,-70,390,70,()=>{if(paused) Show(Page.Combat);else Reload(true);},true);
                if(paused) Action(panel,"SETTINGS",0,-160,390,66,()=>Show(Page.Settings));
                Action(panel,"MAIN MENU",0,paused?-245:-160,390,66,()=>Reload(false));
            }
        }
        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        Image Meter(Transform p,float y,float w,float h,Color tint)
        {
            Box(p,0,y,w,h,new Color32(55,64,68,255),"Track");
            var bar=Box(p,0,y,w,h,tint,"Fill");
            bar.rectTransform.pivot=new Vector2(0,.5f);
            bar.rectTransform.anchoredPosition=new Vector2(-w/2,y);
            return bar;
        }
        void BuildHud()
        {
            if(!shield) shield=Icon(true);
            void Fighter(bool enemy,out Image bar,out Text values)
            {
                var side=Box(screen,enemy?502:-502,359,508,110,Ink,"Health").transform;
                var accent=enemy?Red:Jade;
                Box(side,0,54,508,2,Gold);
                Label(side,enemy?"ENEMY":"RANGER",-159,19,24,Paper,true);
                values=Label(side,"Health",7,19,21,Paper);
                var track=Node(side,"Health track",-77,-21,312,16);
                bar=Meter(track,0,312,16,accent);
                for(int i=1;i<10;i++)Box(track,-156+i*31.2f,0,2,16,Ink);
                Box(side,98,0,2,75,Gold);
                Box(side,135,0,57,64,Color.white,"Shield").sprite=shield;
                Label(side,"ARMOR",203,18,17,Gold);
                var armor=Label(side,"Armor value",203,-14,30,Paper);
                if(enemy) enemyArmor=armor; else armorValue=armor;
            }
            Fighter(false,out life,out hp);
            Fighter(true,out foeLife,out foeHp);
            var center=Box(screen,0,359,456,110,Ink,"Encounter").transform;
            stage=Label(center,"Encounter",0,17,25,Gold,true);
            stats=Label(center,"Loot",0,-22,19,Paper);
            var bottom=Box(screen,0,-383,460,78,Ink,"Experience").transform;
            level=Label(bottom,"Level",0,11,21,Paper);
            progress=Meter(bottom,-18,416,8,Gold);
            Action(screen,"PAUSE",679,-383,154,78,()=>Show(Page.Pause));
            BuildPotions();
            Collected();
        }
        void LateUpdate()
        {
            MoveNotices();
            if(page==Page.Title || page==Page.Guide || page==Page.Shop)
            {
                bool shop=page==Page.Shop;
                var target=player.transform.position+Vector3.up*(shop?.73f:1.14f);
                var dir=shop?new Vector3(1.8f,.35f,3.07f):new Vector3(1.18f,.14f,1.85f);
                var right=Vector3.Cross(Vector3.up,-dir.normalized);
                view.transform.position=target+dir-right*(shop?1.05f:.62f);
                view.transform.rotation=Quaternion.LookRotation(-dir);
                return;
            }
            Vector3 focus=player.transform.position+new Vector3(0,.92f,.7f);
            view.transform.position=focus+new Vector3(3.9f,1.05f,-1.6f);
            view.transform.LookAt(focus);
            if(page!=Page.Combat) return;
            RefreshPotions();
            if(Time.time<transitionAt)
            {
                var last=enemies[Mathf.Clamp(index-(player.Alive?1:0),0,enemies.Length-1)];
                Health(player,life,hp);
                Health(last,foeLife,foeHp);
                stats.text=$"{gold} GOLD      {index} KILLS";
                return;
            }
            if(!Enemy || !player.Alive){Show(Page.Results);return;}
            if(choosing){Show(Page.Skills);return;}
            void Health(Soldier s,Image bar,Text text)
            {
                bar.rectTransform.localScale=new Vector3(s.Health/s.maxHealth,1,1);
                text.text=$"{Mathf.CeilToInt(s.Health)} / {s.maxHealth:0} HP";
                (s==player?armorValue:enemyArmor).text=s.armor.ToString("0");
            }
            Health(player,life,hp);
            Health(Enemy,foeLife,foeHp);
            stage.text=$"DUEL   {index+1}   /   {enemies.Length}";
            stats.text=$"{gold} GOLD      {index} KILLS";
            level.text=$"LEVEL {1+xp/Threshold}        {xp%Threshold} / {Threshold} XP";
            progress.rectTransform.localScale=new Vector3((xp%Threshold)/(float)Threshold,1,1);

        }
    }
}



