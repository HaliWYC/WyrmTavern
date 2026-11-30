using UnityEngine;
using WyrmTavern.Characters;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Equipment/Weapon")]
    public sealed class WeaponDefinitionDataSO : EquipmentDefinitionDataSO
    {
        [SerializeField] private WeaponCategory weaponCategory;
        [SerializeField] private string weaponFamily;
        [SerializeField] private WeaponGrip gripModes = WeaponGrip.OneHanded;
        [SerializeField] private ProjectileMode projectileMode;
        [SerializeField, Tooltip("远程武器属于长弓或短弓时选择对应款式。两者使用相同的左手装备格。")] private BowKind bowKind;
        [SerializeField, Min(0)] private int maxCharges;
        [Header("普通物理攻击")]
        [Tooltip("本款武器的普通攻击使用的熟练度。可选剑、矛、匕首、锤、弓，尚无对应专精的款式选 None。")]
        [SerializeField] private SpecializationId normalAttackSpecialization;
        [Tooltip("基础伤害骰颗数。0 表示该款式没有物理普攻。")]
        [SerializeField, Range(0, 100)] private int attackDiceCount;
        [SerializeField, Min(2)] private int attackDieSides = 6;
        [Tooltip("武器本身的固定伤害加值，暴击时只加一次。")]
        [SerializeField] private int attackDamageBonus;
        [Tooltip("直接加在普通攻击命中 d20 上的骰点。")]
        [SerializeField] private int accuracyModifier;

        public override ItemBranch Branch => ItemBranch.Weapon;
        public WeaponCategory WeaponCategory => weaponCategory;
        public string WeaponFamily => weaponFamily;
        public WeaponGrip GripModes => gripModes;
        public ProjectileMode ProjectileMode => weaponCategory == WeaponCategory.Ranged ? projectileMode : ProjectileMode.None;
        public BowKind BowKind => weaponCategory == WeaponCategory.Ranged ? bowKind : BowKind.None;
        public bool IsBow => BowKind == BowKind.Longbow || BowKind == BowKind.Shortbow;
        public int MaxCharges => weaponCategory == WeaponCategory.Magic ? Mathf.Max(0, maxCharges) : 0;
        public SpecializationId NormalAttackSpecialization => SpecializationRules.IsAttackWeapon(normalAttackSpecialization)
            ? normalAttackSpecialization : SpecializationId.None;
        public int AttackDiceCount => attackDiceCount;
        public int AttackDieSides => attackDieSides;
        public int AttackDamageBonus => attackDamageBonus;
        public int AccuracyModifier => accuracyModifier;
        public bool HasNormalAttack => attackDiceCount > 0 && attackDiceCount <= 100 &&
            attackDieSides >= 2 && attackDieSides < int.MaxValue;

        protected override ItemDetails CreateDetails() => new WeaponItemDetails(this);

        // TODO: 招式、射程和弹药系统接入后，再扩展普通攻击以外的动作及消耗。
        // TODO: 法术系统接入后，普通法杖辅助已学法术；储能法杖可消耗自身充能施放封存的法术。
        // 法杖授予的施法机会与角色已学会的法术分别结算。
    }
}
