"""破甲、弱点与反击的对照试算。用 Python 3 运行，仅使用标准库。"""

from collections import defaultdict
from fractions import Fraction as F
from math import ceil, comb


def armor_bonus(score):
    n = max(0, min(10, score - 20))
    return F(n * (n + 10), 200)


def wear(incoming, resistance, strength, intelligence):
    components = [damage // resist for damage, resist in zip(incoming, resistance)
                  if damage > 0 and resist > 0]
    if not components:
        return 0
    if min(strength, intelligence) > 20:
        multiplier = 1 + armor_bonus(strength) + armor_bonus(intelligence)
        return 1 + int(sum(components) * multiplier)
    points = 1
    for damage, resist, score in zip(incoming, resistance, (strength, intelligence)):
        if damage > 0 and resist > 0:
            points += int((damage // resist) * (1 + armor_bonus(score)))
    return points


def chance_above_base(score, base, step):
    return base + max(0, min(10, score - 20)) * step


def weak_point(perception, dexterity):
    """一次合格轮末，其后第一人使用标记。参照行为是75%命中普通攻击。"""
    if max(perception, dexterity) < 20:
        return 0, 0, 0, 0
    chance = chance_above_base(perception, F(15, 100), F(2, 100))
    wound_bonus = chance_above_base(dexterity, F(1, 2), F(5, 100))
    ordinary_hit, aimed_hit = F(3, 4), F(3, 5)
    normal_damage = max(0, 12 - 2 - 6 - 2)
    bypass_damage = max(0, 12 - 2 - 2)
    aimed_wound = int(bypass_damage * (1 + wound_bonus))
    ordinary_mean = ordinary_hit * normal_damage
    gain_hp = chance * (aimed_hit * bypass_damage - ordinary_mean)
    gain_wound = chance * (aimed_hit * aimed_wound - ordinary_mean)
    return chance * aimed_hit, aimed_wound, gain_hp, gain_wound


def counter_group(size, constitution, will, mixed=False, direct_magic=0, blocked_scale=1,
                  target_phys_defense=1):
    """单轮、装甲完好、全部零实伤。每名攻击者存活并各出手一次。"""
    hit = F(3, 4)
    if max(constitution, will) >= 20:
        physical = chance_above_base(constitution, F(1, 10), F(15, 1000)) * blocked_scale
        magical = chance_above_base(will, F(1, 10), F(15, 1000)) * blocked_scale if mixed else 0
    else:
        physical = magical = 0
    action = hit * (1 - (1 - physical) * (1 - magical))
    at_least_one = 1 - (1 - action) ** size
    at_least_two = sum(comb(size, k) * action**k * (1-action)**(size-k)
                       for k in range(2, size + 1))
    # 四个部位使用相同的总物防，魔防0。随机选部位不改变本例伤害分布。
    physical_damage = sum(F(max(0, roll + 3 - target_phys_defense), 8)
                          for roll in range(1, 9))
    damage = size * hit * (physical * physical_damage + magical * direct_magic)
    return size * action, at_least_one, at_least_two, damage


def wound_before_knockout(score, wound_percent, rounds=5):
    """一名24血围攻者在阵亡前曾跨过任一部位10点伤势的概率。

    四个部位等防且等概率，用排序后的进度合并等价状态。只记录阈值，不施加减益。
    """
    hit_counter = 0.75 * float(chance_above_base(score, F(1, 10), F(15, 1000)))
    active = {(24, (0, 0, 0, 0)): 1.0}
    crossed = 0.0
    for _ in range(rounds):
        next_active = defaultdict(float)
        for (hp, parts), probability in active.items():
            next_active[(hp, parts)] += probability * (1 - hit_counter)
            for damage in range(3, 11):
                if damage >= hp:
                    continue
                for index in range(4):
                    branch = probability * hit_counter / 32
                    after = list(parts)
                    after[index] += damage * wound_percent // 100
                    if after[index] >= 10:
                        crossed += branch
                    else:
                        next_active[(hp-damage, tuple(sorted(after)))] += branch
        active = next_active
    return crossed


def show_row(label, values):
    print(f"{label:18}", "  ".join(f"{float(value):.4f}" for value in values))


if __name__ == "__main__":
    assert wear((0, 4), (2, 0), 30, 30) == 0
    assert wear((2, 0), (5, 4), 30, 30) == 1
    assert wear((10, 16), (5, 4), 30, 30) == 19
    assert weak_point(19, 19)[0] == 0
    assert counter_group(5, 30, 30)[3] == F(195, 32)
    assert counter_group(5, 30, 30, mixed=True)[3] == counter_group(5, 30, 30)[3]
    assert counter_group(5, 30, 30, mixed=True, direct_magic=3)[3] == F(285, 32)

    print("历史破甲对照（旧盾参与破甲，抗性恒定）：盾每击损耗、完整盾碎裂所需命中；有盾时胸甲每击损耗；无盾混伤样本磨损/所需命中")
    for strength, intelligence in [(19, 19), (20, 20), (30, 20), (20, 30), (30, 30)]:
        shield = wear((8, 0), (2, 0), strength, intelligence)
        chest = wear((6, 0), (6, 2), strength, intelligence)
        mixed_chest = wear((10, 16), (5, 4), strength, intelligence)
        print(strength, intelligence, shield, ceil(100/shield), chest,
              mixed_chest, ceil(100/mixed_chest))

    print("弱点：转化为命中的概率、该次伤势、每次合格轮末相对普通打法新增生命伤害/伤势")
    for perception, dexterity in [(19, 19), (20, 20), (30, 20), (20, 30), (30, 30)]:
        show_row(f"{perception}/{dexterity}", weak_point(perception, dexterity))

    print("围攻：回击动作数、至少一次概率、至少两次概率、敌方掉血")
    for n in (1, 3, 5):
        for score in (20, 30):
            for mixed, magic in [(False, 0), (True, 0), (True, 3)]:
                show_row(f"{n}敌 {score} 混{int(mixed)} 法强{magic}",
                         counter_group(n, score, score, mixed, magic))
    show_row("仅试算全挡概率减半", counter_group(5, 30, 30, True, 3, F(1, 2)))
    show_row("围攻者各部位总物防6", counter_group(5, 30, 30, target_phys_defense=6))
    # 同一把剑主动攻击无甲目标，75%命中，15%暴击，力量的+5仅用于主动出手。
    active_damage = F(3, 4) * (F(9, 2) + 3 + 5 - 1 + F(15, 100)*F(9, 2))
    show_row("主动挥剑一次期望伤害", [active_damage])
    # 极弱敌人的固定4点与1d4可暴击并不相同：后者能穿过裸身物防5。
    penetrating = [max(0, a+b-5) for a in range(1, 5) for b in range(1, 5)]
    one_hurts = F(3, 4) * F(15, 100) * F(sum(v > 0 for v in penetrating), 16)
    expected_loss = 5 * F(3, 4) * F(15, 100) * F(sum(penetrating), 16)
    show_row("五把可暴击1d4对裸身物防5：失血概率/期望失血", [1-(1-one_hurts)**5, expected_loss])
    print("反击伤势备选：5轮内有敌人在存活时跨过一次单部位10点，单敌与五敌至少一人概率")
    for score in (20, 30):
        for wound_percent in (0, 50, 100):
            one = wound_before_knockout(score, wound_percent)
            show_row(f"{score}点 计伤{wound_percent}%", [one, 1-(1-one)**5])
    assert wound_before_knockout(30, 0) == 0
