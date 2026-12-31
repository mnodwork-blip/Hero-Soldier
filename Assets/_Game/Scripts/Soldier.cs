using UnityEngine;

namespace LoneSoldier
{
    [DisallowMultipleComponent]
    public sealed class Soldier : MonoBehaviour
    {
        public Animator animator;
        public Transform head, rightHand, leftHand;
        [Min(1)] public float maxHealth = 150;
        [Min(0)] public float armor = 30, damage = 20;
        [Min(.1f)] public float attackInterval = .8f;
        [Range(0, 1)] public float criticalChance = .2f, blockChance = .15f,
            dodgeChance = .1f, stabChance = .25f, armorPenetration = .1f;
        [Min(1)] public float criticalMultiplier = 2, stabMultiplier = 1.5f;
        public float Health { get; private set; }
        public bool Alive => Health > 0;

        void OnEnable() => Health = maxHealth;

        public void Heal(float amount) => Health = Mathf.Min(maxHealth, Health + Mathf.Max(0, amount));

        public enum Result { Miss, Dodge, Block, Hit, Critical }

        public Result Strike(Soldier target, bool stab, out float dealt, out float defense, out float crit)
        {
            dealt = 0; defense = crit = 1;
            if (!Alive || !target || !target.Alive || target == this) return Result.Miss;
            defense = Random.value;
            if (defense < target.dodgeChance) return Result.Dodge;
            if (defense < target.dodgeChance + target.blockChance) return Result.Block;

            crit = Random.value;
            bool critical = crit < criticalChance;
            float effectiveArmor = target.armor * (1 - armorPenetration) * (stab ? .5f : 1);
            float raw = damage * (stab ? stabMultiplier : 1) * (critical ? criticalMultiplier : 1);
            dealt = Mathf.Min(target.Health, raw * 100 / (100 + effectiveArmor));
            target.Health -= dealt;
            return critical ? Result.Critical : Result.Hit;
        }
    }
}

