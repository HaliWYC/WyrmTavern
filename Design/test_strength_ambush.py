"""渡口酒馆的力量与伏击试算。直接用 Python 3 运行，使用标准库精确枚举。"""

from collections import Counter
from fractions import Fraction
from itertools import product


def steps(value, baseline, interval):
    difference = value - baseline
    return (1 if difference >= 0 else -1) * (abs(difference) // interval)


def strength_bonuses(strength):
    ordinary = min(5, steps(strength, 10, 2))
    exceptional = min(5, max(0, strength - 30) // 4)
    return ordinary + exceptional, min(5, steps(strength, 10, 4))


def initiative_probability(attacker, defender, sides=6):
    # 同分者独立加掷，双方对称，最终各有一半机会。
    outcomes = [a + attacker - d - defender
                for a, d in product(range(1, sides + 1), repeat=2)]
    return Fraction(2 * sum(delta > 0 for delta in outcomes) + outcomes.count(0),
                    2 * len(outcomes))


def dice_sum(count):
    outcomes = Counter(map(sum, product(range(1, 7), repeat=count)))
    return {damage: Fraction(n, 6 ** count) for damage, n in outcomes.items()}


NORMAL, CRITICAL = dice_sum(2), dice_sum(4)


def attack_distribution(bonus, protection, hit, critical):
    result = Counter({0: 1 - hit})
    for dice, chance in [(NORMAL, hit * (1 - critical)), (CRITICAL, hit * critical)]:
        for roll, probability in dice.items():
            result[max(0, roll + bonus - protection)] += probability * chance
    assert sum(result.values()) == 1
    return result


def knockout_probability(first, second, hp):
    return sum(p1 * p2 for a, p1 in first.items() for b, p2 in second.items()
               if a + b >= hp)


def attacks_to_knockout(hp, attack):
    # E(h) = 1 + p(0)E(h) + sum[p(d)E(max(0,h-d))]。
    if attack[0] == 1:
        return float("inf")
    counts = [0]
    for remaining in range(1, hp + 1):
        future = sum(p * counts[max(0, remaining - damage)]
                     for damage, p in attack.items() if damage > 0)
        counts.append((1 + future) / (1 - attack[0]))
    return counts[hp]


def attacks_with_breakable_armor(hp, protected_hit, exposed_attack, hit, hits_to_break):
    # 命中后才消耗本组试验的耐久；击毁当次仍使用完好的胸甲。
    expected = [attacks_to_knockout(remaining, exposed_attack) for remaining in range(hp + 1)]
    for _ in range(hits_to_break):
        expected = [0] + [
            1 / hit + sum(p * expected[max(0, remaining - damage)]
                          for damage, p in protected_hit.items())
            for remaining in range(1, hp + 1)
        ]
    return expected[hp]


def battle(strength, constitution=10, armor=0, shield=0, enemy_initiative=0,
           sides=6, hit=Fraction(3, 4), critical=Fraction(3, 20)):
    bonus, initiative = strength_bonuses(strength)
    first = initiative_probability(initiative, enemy_initiative, sides)
    hp = 30 + 2 * (constitution - 10)
    protection = armor + shield + steps(constitution, 10, 4)
    normal = attack_distribution(bonus, protection, 1, 0)
    mixed = attack_distribution(bonus, protection, hit, critical)
    no_attack = {0: 1}
    one_ko = knockout_probability(mixed, no_attack, hp)
    two_ko = knockout_probability(mixed, mixed, hp)
    return (first, knockout_probability(normal, normal, hp),
            first * two_ko + (1 - first) * one_ko)


def show(label, **settings):
    print(label)
    for strength in (20, 30, 40, 50):
        row = battle(strength, **settings)
        print(f"{strength:2}", *(f"{float(p):.4%}" for p in row), sep="  ")


if __name__ == "__main__":
    for score, expected in {6: (-2, -1), 10: (0, 0), 19: (4, 2), 20: (5, 2),
                            22: (5, 3), 29: (5, 4), 30: (5, 5), 33: (5, 5),
                            34: (6, 5), 38: (7, 5), 40: (7, 5), 42: (8, 5),
                            46: (9, 5), 49: (9, 5), 50: (10, 5), 54: (10, 5)}.items():
        assert strength_bonuses(score) == expected
    assert initiative_probability(5, 0) == Fraction(71, 72)
    assert initiative_probability(5, 5) == Fraction(1, 2)
    assert battle(20)[1] == Fraction(70, 1296)
    assert battle(50)[1] == Fraction(1170, 1296)
    assert battle(50, constitution=30)[2] == 0
    print("各列为力量、赢先攻、两击均普通命中时倒地、成功伏击后目标首次行动前倒地")
    show("10体魄 / 无甲")
    show("10体魄 / 躯干皮甲3", armor=3)
    show("10体魄 / 躯干皮甲3 + 盾2", armor=3, shield=2)
    show("10体魄 / 躯干重甲6（试算）", armor=6)
    for con in (14, 20, 30):
        show(f"{con}体魄 / 无甲", constitution=con)
    show("10体魄 / 无甲 / 对手先攻+2", enemy_initiative=2)
    show("10体魄 / 无甲 / 对手先攻+5", enemy_initiative=5)
    show("10体魄 / 无甲 / 对照1d8先攻", sides=8)
    show("10体魄 / 无甲 / 对照85%命中", hit=Fraction(17, 20))
    assert attacks_to_knockout(2, Counter({0: Fraction(1, 2), 1: Fraction(1, 2)})) == 4
    print("镜像角色，同部位持续攻击；力量、体魄、装备减伤、伏击倒地率、平均攻击次数")
    for strength, con in [(20, 14), (20, 20), (30, 30)]:
        bonus, initiative = strength_bonuses(strength)
        for gear in (0, 3, 8):
            hp = 30 + 2 * (con - 10)
            protection = gear + steps(con, 10, 4)
            hits = attack_distribution(bonus, protection, Fraction(3, 4), Fraction(3, 20))
            risk = battle(strength, con, armor=gear, enemy_initiative=initiative)[2]
            turns = attacks_to_knockout(hp, hits)
            print(f"{strength:2}  {con:2}  {gear:2}  {float(risk):.5%}  {float(turns):.2f}")
    print("30力对30体魄重甲持盾，若手部无护甲，瞄手命中率55%，盾仍抵2")
    hand_hits = attack_distribution(5, 5 + 2, Fraction(11, 20), Fraction(3, 20))
    print(f"瞄手平均攻击次数 {float(attacks_to_knockout(70, hand_hits)):.2f}")
    print("相同目标瞄胸，每次命中都穿过盾抵达胸甲，测试胸甲在第三次命中后损毁")
    hit, crit = Fraction(3, 4), Fraction(3, 20)
    intact = attack_distribution(5, 5 + 2 + 6, 1, crit)
    broken = attack_distribution(5, 5 + 2, hit, crit)
    count = attacks_with_breakable_armor(70, intact, broken, hit, 3)
    print(f"瞄胸且第三击破甲的平均攻击次数 {float(count):.2f}")
