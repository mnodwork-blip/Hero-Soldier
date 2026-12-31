using UnityEngine;
using UnityEngine.UI;

namespace LoneSoldier
{
    public sealed partial class Battle
    {
        static readonly int[] Caps={0,60,90,120,144};
        bool settingsFromPause;
        static int defaultSync=-1;
        void ApplyDisplay()
        {
            if(defaultSync<0) defaultSync=QualitySettings.vSyncCount;
            QualitySettings.vSyncCount=profile.fps>0?0:defaultSync;
            Application.targetFrameRate=Caps[profile.fps]==0?-1:Caps[profile.fps];
#if !UNITY_EDITOR
            if(Screen.fullScreen!=profile.fullScreen) Screen.fullScreen=profile.fullScreen;
#endif
        }
        void Store()
        {
            var p=Node(screen,"Armory",-385,0,740,850);
            Label(p,"Armory",0,350,64,Paper,true);
            Label(p,$"{profile.coins}  GOLD     /     {player.armor:0}  ARMOR",0,277,23,Gold);
            Ornament(p,235,645);
            for(int i=0;i<3;i++)
            {
                int slot=i;
                var row=Box(p,0,138-i*161,704,144,Ink,GearNames[i]).transform;
                Box(row,-350,0,4,144,Worn(i)?Jade:preview==i?Gold:Muted);
                Label(row,GearNames[i],-186,23,28,Paper,true);
                Label(row,$"+{Defense[i]} armor",-186,-23,22,Gold);
                Action(row,preview==i?"RESET":"TRY ON",43,0,141,60,()=>{
                    preview=preview==slot?-1:slot;
                    Dress(); Show(Page.Shop);
                }).parent.gameObject.SetActive(!Worn(i));
                bool able=Owned(i)||profile.coins>=Prices[i];
                string caption=Worn(i)?"REMOVE":Owned(i)?"EQUIP":Prices[i]+" GOLD";
                var button=Action(row,caption,231,0,180,60,()=>Buy(slot),able&&!Worn(i));
                button.GetComponent<Button>().interactable=able;
                if(Worn(i)) Label(row,"EQUIPPED",43,0,19,Jade);
            }
            Action(p,"BACK",0,-347,280,65,()=>Show(Page.Title));
            var loadout=Box(screen,385,-330,650,150,Ink,"Worn gear").transform;
            Label(loadout,preview<0?"EQUIPPED":"PREVIEW   /   "+GearNames[preview].ToUpperInvariant(),0,45,22,Gold);
            for(int i=0;i<3;i++)
            {
                float x=(i-1)*208;
                Label(loadout,new[]{"HEAD","BODY","FEET"}[i],x,2,17,Muted);
                Label(loadout,Worn(i)||preview==i?GearNames[i]:new[]{"Hood","Tunic","Boots"}[i],x,-37,22,preview==i?Gold:Paper);
            }
        }
        void SkillTree()
        {
            Label(screen,"Skill upgrades",0,365,58,Paper,true);
            Label(screen,$"{profile.glory}  GLORY     /     Permanent bonuses when you pick a skill",0,298,23,Gold);
            for(int i=0;i<6;i++)
            {
                int slot=i;
                int rank=profile.ranks[i];
                bool max=rank==4;
                var card=Box(screen,(i%3-1)*476,127-i/3*273,450,249,Ink,SkillNames[i]).transform;
                Box(card,0,124,450,2,Gold);
                Label(card,SkillNames[i],0,81,32,Paper,true);
                for(int j=0;j<5;j++) Diamond(card,(j-2)*31,35,12,j<=rank?Gold:Muted*.45f);
                Label(card,Bonus(i)+(max?"":"   >   "+Bonus(i,1)),0,-9,20,Paper);
                bool able=!max && Price(i)<=profile.glory;
                var button=Action(card,max?"MAX LEVEL":"UPGRADE   /   "+Price(i)+" GLORY",0,-76,328,57,()=>Upgrade(slot),able);
                button.GetComponent<Button>().interactable=able;
            }
            Action(screen,"BACK",0,-357,330,64,()=>Show(Page.Title));
        }
        void Settings()
        {
            Label(screen,"Settings",0,345,64,Paper,true);
            Ornament(screen,277,680);
            string[] captions={"Action labels","Damage numbers","Skill effects","Frame rate","Fullscreen"};
            for(int i=0;i<5;i++)
            {
                int k=i;
                var row=Box(screen,0,194-i*100,734,88,Ink,captions[i]).transform;
                Label(row,captions[i],-167,0,27,Paper);
                bool on=i==0?profile.actions:i==1?profile.numbers:i==2?profile.effects:profile.fullScreen;
                string value=i==3?(profile.fps==0?"DEFAULT":Caps[profile.fps]+" FPS"):on?"ON":"OFF";
                Action(row,value,192,0,260,56,()=>{
                    switch(k){
                        case 0:profile.actions=!profile.actions;break;
                        case 1:profile.numbers=!profile.numbers;break;
                        case 2:profile.effects=!profile.effects;break;
                        case 3:profile.fps=(profile.fps+1)%Caps.Length;break;
                        case 4:profile.fullScreen=!profile.fullScreen;break;
                    }
                    Save(); ApplyDisplay(); Show(Page.Settings);
                },i!=3&&on);
            }
#if UNITY_EDITOR
            Label(screen,"Fullscreen applies in the PC build.",0,-280,19,Muted);
#endif
            Action(screen,"BACK",0,-355,300,62,()=>Show(settingsFromPause?Page.Pause:Page.Title));
        }
    }
}


