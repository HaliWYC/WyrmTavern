using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Combat
{
    [DisallowMultipleComponent]
    public sealed class BattleManager : Singleton<BattleManager>
    {
        public const string PassActionId = "pass";
        public const string NormalAttackActionId = "normal-attack";
        public const string BasicAttackActionId = "basic-attack";

        internal static bool IsBuiltInAction(string id) =>
            id == PassActionId || id == NormalAttackActionId || id == BasicAttackActionId;

        [Tooltip("失能时扣的长期健康值。暂用 1 点，可在战斗平衡阶段调整。")]
        [SerializeField, Min(1)] private int knockoutHealthLoss = 1;
        [Tooltip("每层所需伤势进度。0 表示只累计点数，待正式门槛确定后启用换层。")]
        [SerializeField, Min(0)] private int injuryPointsPerLayer;

        private BattleSession session;
        private bool resolving;
        public bool InBattle => session != null && session.Active;
        public string BattleId => session?.Id;
        public string CurrentActorId => session?.ActorId;
        public int TurnNumber => session?.TurnNumber ?? 0;
        public int Round => session?.Round ?? 0;
        public string WinningTeamId => session?.WinningTeamId;
        public BattleAmbushResult? OpeningAmbush => session?.OpeningAmbush;
        public IReadOnlyList<BattleInitiativeRoll> InitiativeOrder => session?.InitiativeOrder ?? Array.Empty<BattleInitiativeRoll>();

        // Delivered after effects, resources and turn order have been committed.
        public event Action<BattleActionResult> ActionResolved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StartPlaySession() => ResetInstance();

        public bool TryBeginBattle(IReadOnlyList<BattleParticipant> roster, out string reason) =>
            TryBeginBattle(roster, null, out reason, new System.Random());

        // Only the authority starts an encounter. A fixed seed lets the editor replay its rolls.
        public bool TryBeginBattle(IReadOnlyList<BattleParticipant> roster, out string reason, int seed) =>
            TryBeginBattle(roster, null, out reason, new System.Random(seed));

        public bool TryBeginBattle(IReadOnlyList<BattleParticipant> roster, BattleAmbush ambush, out string reason) =>
            TryBeginBattle(roster, ambush, out reason, new System.Random());

        public bool TryBeginBattle(IReadOnlyList<BattleParticipant> roster, BattleAmbush ambush, out string reason, int seed) =>
            TryBeginBattle(roster, ambush, out reason, new System.Random(seed));

        private bool TryBeginBattle(IReadOnlyList<BattleParticipant> roster, BattleAmbush? ambush, out string reason, System.Random dice)
        {
            if (InBattle || resolving)
            {
                reason = "当前战斗尚未结束结算。";
                return false;
            }
            resolving = true;
            try
            {
                if (!BattleSession.TryCreate(roster, dice, ambush, Mathf.Max(1, knockoutHealthLoss),
                        Mathf.Max(0, injuryPointsPerLayer), out var next, out reason)) return false;
                session = next;
                if (next.OpeningAmbush is BattleAmbushResult opening) NotifyActionResolved(opening.Attack);
                return true;
            }
            finally { resolving = false; }
        }

        public IReadOnlyList<BattleActiveBuff> GetBuffs(string actorId) =>
            session?.BuffsOf(actorId) ?? Array.Empty<BattleActiveBuff>();

        public BattleOpening? GetOpening(string targetId) => session?.GetOpening(targetId);
        // Snapshot of the most recently completed round in this battle.
        public IReadOnlyList<BattleOpeningCheck> LastOpeningChecks => session?.LastOpeningChecks ?? Array.Empty<BattleOpeningCheck>();

        /// <summary>Used on the authority for a local player or an AI under its control.</summary>
        public BattleActionResult Submit(BattleActionRequest request) => Resolve(null, request);

        /// <summary>The server transport supplies its authenticated connection identity independently of the request.</summary>
        public BattleActionResult SubmitFromController(string authenticatedControllerId, BattleActionRequest request)
        {
            if (string.IsNullOrWhiteSpace(authenticatedControllerId))
                return new BattleActionResult(request, false, "请求缺少有效的控制者。");
            return Resolve(authenticatedControllerId, request);
        }

        private BattleActionResult Resolve(string controllerId, BattleActionRequest request)
        {
            if (!InBattle || resolving)
                return new BattleActionResult(request, false, "当前无法提交战斗行动。");
            resolving = true;
            try
            {
                var result = session.Submit(controllerId, request, Mathf.Max(1, knockoutHealthLoss),
                    Mathf.Max(0, injuryPointsPerLayer));
                if (result.Accepted) NotifyActionResolved(result);
                return result;
            }
            finally { resolving = false; }
        }

        private void NotifyActionResolved(BattleActionResult result)
        {
            var handlers = ActionResolved;
            if (handlers == null) return;
            foreach (Action<BattleActionResult> listener in handlers.GetInvocationList())
            {
                try { listener(result); }
                catch (Exception ex) { Debug.LogException(ex, this); }
            }
        }

        // Trusted encounter lifecycle entry point (e.g. a scripted disengagement).
        public void EndBattle()
        {
            if (!resolving && InBattle) session.Close();
        }

        protected override void OnDestroy()
        {
            session?.Close();
            base.OnDestroy();
        }
    }
}
