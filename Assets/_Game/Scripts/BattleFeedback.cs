using UnityEngine;
using UnityEngine.UI;

namespace LoneSoldier
{
    public sealed partial class Battle
    {
        sealed class Notice
        {
            public Text text;
            public Vector3 origin;
            public float start;
            public int lane;
            public Soldier owner;
        }
        readonly Notice[] notices=new Notice[16];
        int cursor;
        RectTransform messages;
        float transitionAt;
        void Flash(Soldier unit,string value,Color tint,int lane)
        {
            if(!messages)
            {
                messages=Node(canvas,"Combat text",0,0,0,0);
                Fill(messages);
            }
            int slot=cursor++%notices.Length;
            var n=notices[slot];
            if(n==null)
            {
                n=notices[slot]=new Notice();
                n.text=Label(messages,"Feedback",0,0,28,Paper);
                var outline=n.text.gameObject.AddComponent<Outline>();
                outline.effectColor=new Color(0,0,0,.88f);
                outline.effectDistance=new Vector2(1.6f,-1.6f);
            }
            foreach(var old in notices)
                if(old!=null && old!=n && old.owner==unit && old.lane==lane)
                    old.text.enabled=false;
            n.text.enabled=true;
            n.owner=unit; n.origin=unit.transform.position+Vector3.up*1.49f;
            n.start=Time.time; n.lane=lane;
            n.text.color=tint; n.text.fontSize=lane==1?39:lane==2?24:26;
            n.text.text=value;
        }
        void MoveNotices()
        {
            if(!messages) return;
            messages.gameObject.SetActive(page==Page.Combat);
            if(page!=Page.Combat) return;
            foreach(var n in notices)
            {
                if(n==null || !n.text.enabled) continue;
                float t=(Time.time-n.start)/.78f;
                if(t>=1){n.text.enabled=false;continue;}
                var pos=view.WorldToViewportPoint(n.owner.Alive?n.owner.transform.position+Vector3.up*1.49f:n.origin);
                var size=canvas.rect.size;
                float x=(pos.x-.5f)*size.x+(n.owner==player?-119:119);
                float y=(pos.y-.5f)*size.y+51*t-n.lane*47;
                n.text.rectTransform.anchoredPosition=new Vector2(Mathf.Clamp(x,-625,625),Mathf.Min(y,263-n.lane*47));
                n.text.rectTransform.localScale=Vector3.one*(1+.16f*Mathf.Exp(-12*t));
                var color=n.text.color;
                color.a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,1,t));
                n.text.color=color;
            }
        }
        void Feedback(Soldier a,Soldier b,bool stab,Soldier.Result result,float damage,float defense,float crit)
        {
            bool blocked=result==Soldier.Result.Block, dodged=result==Soldier.Result.Dodge;
            bool critical=result==Soldier.Result.Critical;
            if(profile.actions)
            {
                Flash(a,(critical?"CRITICAL ":"")+(stab?"STAB":"SLASH"),critical?Gold:Paper,0);
                if(blocked||dodged) Flash(b,blocked?"BLOCK":"DODGE",Jade,1);
            }
            if(profile.numbers && damage>0)
                Flash(b,"-"+Mathf.CeilToInt(damage),critical?Gold:b==player?new Color32(255,138,121,255):Paper,1);
            if(!profile.effects) return;
            if(a==player)
            {
                string effect=stacks[2]>0?"Berserker":"";
                if(damage>0 && stacks[1]>0) effect+=(effect==""?"":" + ")+"Heavy Strike";
                if(critical && stacks[3]>0 && crit>=baseCrit) effect+=(effect==""?"":" + ")+"Eagle Eye";
                if(effect!="") Flash(a,effect,Gold,2);
            }
            else if(dodged && stacks[5]>0 && defense>=baseDodge) Flash(b,"Shadow Step",Jade,2);
            else if(damage>0 && stacks[0]>0) Flash(b,"Iron Skin",Jade,2);
        }
        void Collected()
        {
            int count=0;
            for(int i=0;i<stacks.Length;i++)
            {
                if(stacks[i]==0) continue;
                var badge=Box(screen,-535,-330-count*54,434,47,Ink,"Run skill").transform;
                Diamond(badge,-192,0,12,Gold);
                Label(badge,SkillNames[i]+(stacks[i]>1?"  x"+stacks[i]:""),-89,0,20,Paper);
                Label(badge,i==4?"Used":Bonus(i),102,0,18,i==4?Muted:Jade);
                count++;
            }
        }
    }
}

