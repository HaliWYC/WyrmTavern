using System;
using UnityEngine;

namespace WyrmTavern.Characters
{
    [Serializable]
    public struct CharacterIdentity
    {
        [SerializeField, Tooltip("角色在游戏中显示的姓名。")] private string displayName;

        [Header("预留的身份 ID（可留空）")]
        [SerializeField] private string raceId;
        [SerializeField] private string subraceId;
        [SerializeField] private string nationId;
        [SerializeField] private string backgroundId;
        [SerializeField] private string professionId;

        public string DisplayName => displayName;
        public string RaceId => raceId;
        public string SubraceId => subraceId;
        public string NationId => nationId;
        public string BackgroundId => backgroundId;
        public string ProfessionId => professionId;

        public CharacterIdentity(string displayName, string raceId = "", string subraceId = "",
            string nationId = "", string backgroundId = "", string professionId = "")
        {
            this.displayName = displayName;
            this.raceId = raceId;
            this.subraceId = subraceId;
            this.nationId = nationId;
            this.backgroundId = backgroundId;
            this.professionId = professionId;
        }

        // 对应系统接入后用这些 ID 查找身份定义，血脉和职业加成由定义授予的词条提供。
    }
}
