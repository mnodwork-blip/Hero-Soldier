using UnityEngine;

namespace LoneSoldier
{
    public sealed partial class Battle : MonoBehaviour
    {
        public Soldier player;
        public Soldier[] enemies;
        public Camera view;
        public float speed = 2.4f, reach = 1.35f;
        int index, gold, xp;
        bool walking, choosing;
        const int Threshold = 40;
        readonly int[] options = {0,1,2,3,4,5};
        void OfferSkills()
        {
            choosing = true;
            for(int i=0;i<3;i++)
            {
                int pick = Random.Range(i,options.Length);
                (options[i],options[pick]) = (options[pick],options[i]);
            }
        }

        void Pick(int skill)
        {
            stacks[skill]++;
            int amount=Power(skill);
            float before=player.Health;
            switch(skill)
            {
                case 0: player.armor += amount; break;
                case 1: player.damage += amount; break;
                case 2: player.attackInterval = Mathf.Max(.1f,player.attackInterval/(1+amount*.01f)); break;
                case 3: player.criticalChance = Mathf.Min(1,player.criticalChance+amount*.01f); break;
                case 4: player.Heal(amount); HealBurst(player.Health-before); break;
                case 5: player.dodgeChance = Mathf.Min(1-player.blockChance,player.dodgeChance+amount*.01f); break;
            }
            if(profile.effects) Flash(player,SkillNames[skill]+"   "+(skill==4?"+"+(player.Health-before).ToString("0")+" HP":Bonus(skill)),Jade,2);
            choosing = false;
        }

        readonly Swing hero = new Swing(), rival = new Swing();
        Soldier Enemy => index < enemies.Length ? enemies[index] : null;

        sealed class Swing
        {
            float next, contact;
            bool pending, stab;
            public void Reset(float delay)
            {
                next = Time.time + delay;
                pending = false;
            }
            public void Tick(Soldier a, Soldier b, Battle game)
            {
                if (!a.Alive || !b.Alive) return;
                if (pending && Time.time >= contact)
                {
                    pending = false;
                    var result = a.Strike(b, stab, out float amount,out float defense,out float crit);
                    game.Feedback(a,b,stab,result,amount,defense,crit);
                    if(!b.Alive) game.transitionAt=Time.time+.72f;
                    if (!b.Alive) b.gameObject.SetActive(false);
                    else if (result == Soldier.Result.Block) Play(b,"Sword_Block");
                    else if (result == Soldier.Result.Critical) Play(b,"Hit_Knockback");
                }
                if (Time.time < next || !b.Alive) return;
                stab = Random.value < a.stabChance;
                string attack = Random.value < .5f ? "Sword_Regular_A" : "Sword_Regular_B";
                Play(a,attack);
                a.animator.speed = Mathf.Max(1f, .6f/a.attackInterval);
                contact = Time.time + (attack.EndsWith("A") ? .24f : .29f)/a.animator.speed;
                pending = true;
                next = Time.time + a.attackInterval;
            }
        }

        static void Play(Soldier s, string state)
        {
            s.animator.speed = 1;
            s.animator.CrossFadeInFixedTime("Base Layer." + state,.065f,0,0);
        }

        void Update()
        {
            if (MenuInput() || Time.time<transitionAt || choosing || !player.Alive || !Enemy) return;
            Vector3 stop = Enemy.transform.position - Vector3.forward*reach;
            if ((player.transform.position-stop).sqrMagnitude > .0001f)
            {
                if (!walking)
                {
                    Play(player,"Walk_Armed");
                    player.animator.speed = speed / 1.45f;
                }
                walking = true;
                player.transform.position = Vector3.MoveTowards(player.transform.position,stop,speed*Time.deltaTime);
                return;
            }
            if (walking)
            {
                walking = false;
                Play(player,"Idle_Shield_Loop");
                hero.Reset(.15f);
                rival.Reset(.35f);
            }
            hero.Tick(player,Enemy,this);
            rival.Tick(Enemy,player,this);
            if (!Enemy.Alive)
            {
                index++;
                Reward();
                if (Enemy && xp % Threshold == 0) OfferSkills();
                Play(player,"Idle_Shield_Loop");
            }
        }

    }
}
