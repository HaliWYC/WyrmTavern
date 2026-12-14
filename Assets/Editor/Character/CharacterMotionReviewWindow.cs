using System;
using UnityEditor;
using UnityEngine;
using WyrmTavern.Character.Appearance;

namespace WyrmTavern.Character.Editor
{
    public sealed class CharacterMotionReviewWindow : EditorWindow
    {
        private static readonly string[] MotionNames = { "待机", "步行", "奔跑", "出手", "受击", "倒地", "闪避", "跳跃", "格挡" };
        private static readonly string[] GaitNames = { "待机", "步行", "奔跑" };
        private static readonly string[] FacingNames = { "正面", "朝左", "背面", "朝右" };
        private const string AppearanceFolder = "Assets/GameData/Character/Appearance/";
        [SerializeField] private bool baseGaitsOnly;
        [SerializeField] private CharacterAppearanceDataSO source;
        [SerializeField] private CharacterLocomotion motion = CharacterLocomotion.Run;
        private CharacterAppearance appearance;
        private double began;
        private bool playing = true;
        private int frame;

        [MenuItem("Tools/Wyrm Tavern/Characters/四向动作预览")]
        private static void Open()
        {
            var window = GetWindow<CharacterMotionReviewWindow>();
            window.titleContent = new GUIContent("四向动作预览");
            if (!window.baseGaitsOnly) return;
            window.baseGaitsOnly = false;
            window.source = LoadAppearance("HunterAppearance");
            window.Reload();
        }

        [MenuItem("Tools/Wyrm Tavern/Characters/底模步态预览")]
        private static void OpenBaseGaits()
        {
            var window = GetWindow<CharacterMotionReviewWindow>();
            window.titleContent = new GUIContent("底模步态预览");
            window.baseGaitsOnly = true;
            window.motion = CharacterLocomotion.Run;
            window.playing = true;
            window.source = LoadAppearance("BaseHumanAppearance");
            window.Reload();
        }

        private static CharacterAppearanceDataSO LoadAppearance(string name) =>
            AssetDatabase.LoadAssetAtPath<CharacterAppearanceDataSO>(AppearanceFolder + name + ".asset");

        private void OnEnable()
        {
            if (!source)
                source = LoadAppearance(baseGaitsOnly ? "BaseHumanAppearance" : "HunterAppearance");
            if ((int)motion < 0 || (int)motion >= (baseGaitsOnly ? GaitNames : MotionNames).Length)
                motion = CharacterLocomotion.Run;
            Reload();
        }

        private void OnProjectChange() => Reload();

        private void Reload()
        {
            appearance = source ? source.CreateAppearance() : null;
            began = EditorApplication.timeSinceStartup;
            frame = 0;
            Repaint();
        }

        private void Update()
        {
            if (playing && appearance != null) Repaint();
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            if (!baseGaitsOnly)
                source = (CharacterAppearanceDataSO)EditorGUILayout.ObjectField("外观", source, typeof(CharacterAppearanceDataSO), false);
            motion = (CharacterLocomotion)EditorGUILayout.Popup("动作", (int)motion, baseGaitsOnly ? GaitNames : MotionNames);
            if (EditorGUI.EndChangeCheck()) Reload();
            var clip = appearance?.BodySheet(motion);
            if (clip == null || clip.Duration <= 0f || !appearance.HasWholeMotion(motion)) return;

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(playing ? "暂停" : "播放", GUILayout.Width(70)))
            {
                playing = !playing;
                if (playing) began = EditorApplication.timeSinceStartup - (frame > 0 ? clip.EndOfFrame(frame - 1) : 0f);
            }
            if (playing)
                frame = clip.FrameAt((float)((EditorApplication.timeSinceStartup - began) % clip.Duration));
            EditorGUI.BeginChangeCheck();
            frame = EditorGUILayout.IntSlider(frame + 1, 1, clip.Count) - 1;
            if (EditorGUI.EndChangeCheck()) playing = false;
            EditorGUILayout.EndHorizontal();

            Rect canvas = GUILayoutUtility.GetRect(0, 10000, 120, 10000,
                GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            EditorGUI.DrawRect(canvas, new Color(.15f, .14f, .13f));
            float width = canvas.width / 4;
            float scale = Mathf.Min(width / 720, (canvas.height - 34) / 700);
            for (int i = 0; i < FacingNames.Length; i++)
            {
                float center = canvas.x + width * (i + .5f);
                GUI.Label(new Rect(center - 45, canvas.y + 5, 90, 20), FacingNames[i], EditorStyles.centeredGreyMiniLabel);
                var foot = new Vector2(center, canvas.center.y + 230 * scale + 12);
                var facing = (CharacterIdleFacing)i;
                foreach (CharacterLookPart slot in Enum.GetValues(typeof(CharacterLookPart)))
                {
                    var sprite = appearance.Frame(slot, facing, frame, motion);
                    if (!sprite) continue;
                    var part = appearance.GetRenderPart(slot);
                    var anchor = part.FootFor(motion) - appearance.OffsetFor(slot, facing, frame, motion);
                    Rect region = sprite.rect;
                    var texture = sprite.texture;
                    float layerScale = scale * part.ArtworkScale;
                    var area = new Rect(foot.x - anchor.x * layerScale, foot.y - (region.height - anchor.y) * layerScale,
                        region.width * layerScale, region.height * layerScale);
                    var uv = new Rect(region.x / texture.width, region.y / texture.height,
                        region.width / texture.width, region.height / texture.height);
                    GUI.DrawTextureWithTexCoords(area, texture, uv, true);
                }
            }
        }
    }
}
