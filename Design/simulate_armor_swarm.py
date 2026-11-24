"""重甲持盾的持续围攻试算。用 Python 3 直接运行，或用 --runs / --seed / --rounds 调整样本。"""

import argparse
import random
from collections import Counter
from dataclasses import dataclass


ENEMY_COUNT = 5
ENEMY_HP = 24
EQUIPMENT_DURABILITY = 100
TORSO = 0
BODY_PARTS = 4


@dataclass(frozen=True)
class Scenario:
    label: str
    defender_stat: int = 30
    attacker_stat: int = 20
    physical: int = 8
    magic: int = 0
    direct_magic_bonus: int = 0
    counters: str = "all_hits"  # disabled / damaging_hits 是仅供比较的两组对照
    weak_points: bool = True
    armor_break_bonus: bool = True
    body_phys_resist: int = 6


SCENARIOS = (
    Scenario("体意20 / 敌20", defender_stat=20),
    Scenario("体意30 / 敌20"),
    Scenario("体意20 / 敌30", defender_stat=20, attacker_stat=30),
    Scenario("体意30 / 敌30", attacker_stat=30),
    Scenario("体意30 / 敌20 / 关闭反击", counters="disabled"),
    Scenario("体意30 / 敌30 / 关闭反击", attacker_stat=30, counters="disabled"),
    Scenario("体意30 / 敌30 / 仅扣血可反击", attacker_stat=30, counters="damaging_hits"),
    Scenario("体意30 / 敌19 / 4物", attacker_stat=19, physical=4),
    Scenario("体意30 / 敌20 / 8物1魔 / 法反0", magic=1),
    Scenario("体意30 / 敌20 / 8物1魔 / 法反3", magic=1, direct_magic_bonus=3),
    Scenario("体意30 / 敌30 / 10物", attacker_stat=30, physical=10),
    Scenario("体意30 / 敌30 / 10物 / 关闭破甲加成", attacker_stat=30, physical=10,
             armor_break_bonus=False),
    Scenario("体意30 / 敌30 / 10物 / 关闭弱点", attacker_stat=30, physical=10,
             weak_points=False),
    Scenario("体意30 / 敌30 / 10物 / 关闭反击", attacker_stat=30, physical=10,
             counters="disabled"),
    Scenario("体意30 / 敌30 / 12物", attacker_stat=30, physical=12),
    Scenario("体意30 / 敌30 / 12物 / 关闭弱点", attacker_stat=30,
             physical=12, weak_points=False),
)


def random_rounds(rng, rounds, enemy_count=ENEMY_COUNT):
    """各组共用同一次试验的投掷，使用轮次与出手者索引，不因减员而错位。"""
    result = []
    for _ in range(rounds):
        attacks = [(rng.random(), rng.random(), rng.random(), rng.randint(1, 8))
                   for _ in range(enemy_count)]
        result.append((attacks, rng.random(), rng.randrange(BODY_PARTS)))
    return result


def effective_resistance(base, durability, wear_model):
    if not base or not durability:
        return 0
    if wear_model == "flat" or durability * 2 > EQUIPMENT_DURABILITY:
        return base
    if durability * 4 > EQUIPMENT_DURABILITY:
        return max(1, base * 3 // 4)
    return max(1, base // 2)


def apply_layer(physical, magic, phys_resist, magic_resist, durability, wear_percent,
                wear_model="staged-base"):
    if durability == 0:
        return physical, magic, 0
    # 这一击的阻挡与磨损都使用受击前的档位，扣耐久后的属性供下一击使用。
    current_phys = effective_resistance(phys_resist, durability, wear_model)
    current_magic = effective_resistance(magic_resist, durability, wear_model)
    blocked_phys = min(physical, current_phys)
    blocked_magic = min(magic, current_magic)
    if not (blocked_phys or blocked_magic):
        return physical, magic, durability
    wear = 1
    # 盾不属于可瞄准部位，只付一次基础磨损。护甲的磨损项另外乘破甲倍率。
    if wear_percent:
        wear_terms = 0
        if blocked_phys:
            wear_terms += physical // (phys_resist if wear_model == "staged-base" else current_phys)
        if blocked_magic:
            wear_terms += magic // (magic_resist if wear_model == "staged-base" else current_magic)
        wear += wear_percent * wear_terms // 100
    return physical - blocked_phys, magic - blocked_magic, max(0, durability - wear)


def fight(scenario, tape, wear_model="staged-base", targeting="torso", shield_rule="global",
          enemy_count=ENEMY_COUNT):
    # 敌方力智同档，破甲共用倍率。用整数百分数保留逐击向下取整。
    attacker_steps = max(0, min(10, scenario.attacker_stat - 20))
    defender_steps = max(0, min(10, scenario.defender_stat - 20))
    wear_percent = 100 + (attacker_steps * (attacker_steps + 10) if scenario.armor_break_bonus else 0)
    weak_chance = (15 + 2 * attacker_steps) / 100 if scenario.attacker_stat >= 20 else 0
    counter_chance = (10 + 1.5 * defender_steps) / 100 if scenario.defender_stat >= 20 else 0
    self_resist = (scenario.defender_stat - 10) // 4
    starting_hp = 30 + 2 * (scenario.defender_stat - 10)
    hp = starting_hp
    shield = EQUIPMENT_DURABILITY
    shield_wear_percent = 0 if shield_rule == "global" else wear_percent
    armor = [EQUIPMENT_DURABILITY] * BODY_PARTS
    enemies = [ENEMY_HP] * enemy_count
    weak_part = None
    stats = Counter()
    for round_number, (attacks, weak_roll, next_weak_part) in enumerate(tape, start=1):
        last_damager = None
        for i, (hit_roll, physical_roll, magic_roll, weapon_die) in enumerate(attacks):
            if enemies[i] == 0:
                continue
            aimed = weak_part is not None
            part = TORSO
            if aimed:
                part = weak_part
            elif targeting == "spread":
                part = (i + round_number - 1) % BODY_PARTS
            weak_part = None  # 无论打中与否，主动出手消耗原有破绽
            if hit_roll >= (0.60 if aimed else 0.75):
                continue
            physical, magic, shield = apply_layer(
                scenario.physical, scenario.magic, 2, 0, shield, shield_wear_percent, wear_model)
            if not aimed:
                physical, magic, armor[part] = apply_layer(
                    physical, magic, scenario.body_phys_resist, 2, armor[part], wear_percent, wear_model)
            damage = min(hp, max(0, physical - self_resist) + max(0, magic - self_resist))
            if damage:
                last_damager = i
                if not stats["first_hp_loss_round"]:
                    stats["first_hp_loss_round"] = round_number
            # 10点一层/伤势后果尚未定；此处只跟踪进度，不反过来改变行动。
            if aimed:
                stats["weak_hits"] += 1
                wound_pct = 150 + 5 * attacker_steps
                stats["injury"] += damage * wound_pct // 100
            else:
                stats["injury"] += damage
            hp -= damage
            if hp == 0:
                break  # 本测试假设倒地的角色没有临终反击
            if scenario.counters == "disabled" or (not damage and scenario.counters == "damaging_hits"):
                continue
            physical_counter = scenario.physical > 0 and physical_roll < counter_chance
            magic_counter = scenario.magic > 0 and magic_roll < counter_chance
            if not (physical_counter or magic_counter):
                continue
            stats["counters"] += 1
            stats["blocked_counters"] += int(damage == 0)
            # 敌各部位均无甲、同防护，四个随机部位的伤害分布相同。
            retaliation = weapon_die + 3 - 1 if physical_counter else 0
            if magic_counter:
                retaliation += scenario.direct_magic_bonus
            enemies[i] = max(0, enemies[i] - retaliation)
        if shield == 0 and not stats["shield_break_round"]:
            stats["shield_break_round"] = round_number
        if hp == 0 or not any(enemies):
            break
        if (last_damager is not None and enemies[last_damager] > 0 and scenario.weak_points
                and weak_roll < weak_chance):
            weak_part = next_weak_part
    stats.update(hp_lost=starting_hp - hp, hp_remaining=hp, survived=int(hp > 0),
                 victory=int(not any(enemies)), perfect_win=int(hp == starting_hp and not any(enemies)),
                 returned_hp=ENEMY_HP * enemy_count - sum(enemies), enemies_down=enemies.count(0),
                 lost_hp=int(hp < starting_hp), shield_remaining=shield,
                 shield_broken=int(shield == 0), torso_broken=int(armor[TORSO] == 0),
                 torso_remaining=armor[TORSO], total_armor_remaining=sum(armor))
    return stats


def conditional_round(total_rounds, count):
    return f"{total_rounds/count:.2f}" if count else "—"


def run(runs, seed, rounds, scenarios, wear_model="staged-base", targeting="torso", shield_rule="global",
        enemy_count=ENEMY_COUNT):
    rng = random.Random(seed)
    totals = [Counter() for _ in scenarios]
    for _ in range(runs):
        tape = random_rounds(rng, rounds, enemy_count)
        for total, scenario in zip(totals, scenarios):
            total.update(fight(scenario, tape, wear_model, targeting, shield_rule, enemy_count))
    print(f"每组 {runs} 场，种子 {seed}，{enemy_count} 名近敌，上限 {rounds} 轮，磨损 {wear_model}，盾 {shield_rule}，选部位 {targeting}。")
    print("场景 | 生存% | 失血 | 有效反伤 | 敌倒地 | 反击次 | 其中零伤触发 | "
          "盾毁% | 毁盾平均轮* | 胸甲毁% | 命中破绽次 | 坦克伤势进度 | 全歼% | 全程零失血全歼% | "
          "曾失血% | 首次失血平均轮* | 剩余盾耐久 | 剩余胸甲耐久 | 平均剩余生命")
    for s, t in zip(scenarios, totals):
        print(f"{s.label} | {100*t['survived']/runs:.2f} | {t['hp_lost']/runs:.2f} | "
              f"{t['returned_hp']/runs:.2f} | {t['enemies_down']/runs:.2f} | "
              f"{t['counters']/runs:.2f} | {t['blocked_counters']/runs:.2f} | "
              f"{100*t['shield_broken']/runs:.2f} | "
              f"{conditional_round(t['shield_break_round'], t['shield_broken'])} | "
              f"{100*t['torso_broken']/runs:.2f} | {t['weak_hits']/runs:.2f} | "
              f"{t['injury']/runs:.2f} | {100*t['victory']/runs:.2f} | "
              f"{100*t['perfect_win']/runs:.2f} | {100*t['lost_hp']/runs:.2f} | "
              f"{conditional_round(t['first_hp_loss_round'], t['lost_hp'])} | "
              f"{t['shield_remaining']/runs:.2f} | {t['torso_remaining']/runs:.2f} | {t['hp_remaining']/runs:.2f}")
    print("* 毁盾和首次失血的平均轮次分别只计发生过该事件的战斗，无事件记 —。")


def sanity_checks():
    for durability, expected in [(100, 6), (51, 6), (50, 4), (26, 4), (25, 3), (1, 3), (0, 0)]:
        assert effective_resistance(6, durability, "staged") == expected
    assert effective_resistance(1, 25, "staged") == 1
    assert apply_layer(0, 8, 2, 0, 50, 0) == (0, 8, 50)
    assert apply_layer(8, 1, 2, 0, 5, 100, "flat") == (6, 1, 0)
    assert apply_layer(6, 1, 6, 2, 100, 300) == (0, 0, 96)
    assert apply_layer(8, 0, 2, 0, 51, 100, "staged") == (6, 0, 46)
    assert apply_layer(8, 0, 2, 0, 46, 100, "staged") == (7, 0, 37)
    assert apply_layer(8, 0, 2, 0, 46, 100, "staged-base") == (7, 0, 41)
    assert apply_layer(8, 12, 2, 4, 100, 0) == (6, 8, 99)
    assert apply_layer(8, 0, 2, 0, 51, 0) == (6, 0, 50)
    assert apply_layer(8, 0, 2, 0, 50, 0) == (7, 0, 49)
    assert conditional_round(0, 0) == "—"

    # 两个部位被完全挡下，仍可反击；开启反击本身不消耗任何护具耐久。
    hit = (0.0, 0.0, 0.0, 8)
    miss = (1.0, 0.0, 0.0, 8)
    evaded = fight(Scenario("闪避"), [([miss], 1.0, TORSO)])
    assert evaded["shield_remaining"] == 100 and evaded["total_armor_remaining"] == 400
    assert evaded["counters"] == 0
    tape = [([hit, hit], 1.0, TORSO)]
    counter = fight(Scenario("反击"), tape, targeting="spread")
    control = fight(Scenario("无反击", counters="disabled"), tape, targeting="spread")
    assert counter["blocked_counters"] == 2 and counter["returned_hp"] > 0 and counter["injury"] == 0
    for result in [counter, control]:
        assert result["lost_hp"] == 0 and result["first_hp_loss_round"] == 0
        assert result["shield_remaining"] == 98 and result["torso_remaining"] == 98
        assert result["total_armor_remaining"] == 396
    assert fight(Scenario("旧盾"), tape, targeting="spread", shield_rule="legacy")["shield_remaining"] == 90

    # 五次主动命中同一共享盾，五击打胸或轮换部位都从满耐久 100 降至 95。
    focus = fight(Scenario("集中"), [([hit] * 5, 1.0, TORSO)])
    spread = fight(Scenario("分打"), [([hit] * 5, 1.0, TORSO)], targeting="spread")
    strong = fight(Scenario("高破甲", attacker_stat=30), [([hit] * 5, 1.0, TORSO)])
    assert focus["shield_remaining"] == spread["shield_remaining"] == strong["shield_remaining"] == 95
    assert (focus["torso_remaining"], spread["torso_remaining"], strong["torso_remaining"]) == (90, 96, 80)
    assert fight(Scenario("低阶", defender_stat=15), tape)["counters"] == 0

    # 第一击令持盾者失血并暴露足部，第二击穿过足甲，盾仍承受这一击的磨损。
    weak = fight(Scenario("弱点", physical=14), [([hit], 0.0, 3), ([hit], 1.0, 0)])
    assert weak["weak_hits"] == 1 and weak["first_hp_loss_round"] == 1
    assert weak["shield_remaining"] == 98 and weak["total_armor_remaining"] == 397


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--runs", type=int, default=5000)
    parser.add_argument("--rounds", type=int, default=10)
    parser.add_argument("--seed", type=int, default=20261123)
    parser.add_argument("--enemies", type=int, default=ENEMY_COUNT, help="每轮可出手的初始近敌人数")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--case", action="append", choices=[s.label for s in SCENARIOS],
                      help="早先试算的场景全名，可重复指定")
    mode.add_argument("--stage-matrix", action="store_true", help="依次运行每档盾手对每档敌人")
    parser.add_argument("--defender-stats", type=int, nargs="+", help="阶段矩阵各档盾手的体魄与意志")
    parser.add_argument("--attacker-stats", type=int, nargs="+", help="各档敌人的力量、智力、感知与灵巧")
    parser.add_argument("--enemy-damage", type=int, nargs="+", help="每档敌人每击固定物理伤害")
    parser.add_argument("--armor-resists", type=int, nargs="+", help="各档盾手部位甲的物抗，默认都为 6")
    parser.add_argument("--shield-rule", choices=["global", "legacy"], default="global",
                        help="global 代表盾每次实际抵挡仅掉 1 点耐久；legacy 复现旧盾公式")
    parser.add_argument("--wear-model", choices=["staged", "staged-base", "flat"], default="staged-base",
                        help="按耐久分档，staged 用当前抗性计算磨损，staged-base 用基础抗性，flat 仅在损毁时降防")
    parser.add_argument("--targeting", choices=["torso", "spread"], default="torso",
                        help="普通攻击集中躯干，或按攻击者与轮次轮换四个部位")
    args = parser.parse_args()
    if min(args.runs, args.rounds, args.enemies) <= 0:
        parser.error("样本数、轮数与敌人数须大于零")
    if args.stage_matrix:
        defenders = args.defender_stats or [15, 20, 30]
        attackers = args.attacker_stats or [15, 20, 30]
        enemy_damage = args.enemy_damage or [6, 8, 10]
        armor_resists = args.armor_resists or [6] * len(defenders)
        if len(attackers) != len(enemy_damage) or len(defenders) != len(armor_resists):
            parser.error("各档敌人须对应一个固定伤害，各档盾手须对应一个部位护甲物抗")
        if min(defenders + attackers) < 10 or max(defenders + attackers) > 30:
            parser.error("阶段矩阵接受 10 至 30 点属性")
        if min(enemy_damage + armor_resists) < 0:
            parser.error("伤害与护甲物抗须大于或等于零")
        scenarios = [Scenario(f"体意{d}(甲{armor}) / 敌{a} / {damage}物",
                              defender_stat=d, attacker_stat=a, physical=damage, body_phys_resist=armor)
                     for d, armor in zip(defenders, armor_resists)
                     for a, damage in zip(attackers, enemy_damage)]
    else:
        if any((args.defender_stats, args.attacker_stats, args.enemy_damage, args.armor_resists)):
            parser.error("自选属性、固定伤害与部位护甲需要启用 --stage-matrix")
        scenarios = [s for s in SCENARIOS if not args.case or s.label in args.case]
    sanity_checks()
    run(args.runs, args.seed, args.rounds, scenarios, args.wear_model, args.targeting,
        args.shield_rule, args.enemies)
