using UnityEngine;
using WyrmTavern.Characters;

namespace WyrmTavern.UI
{
    // Outlines are authored in the 192×320 front-view body's pixel space, from its top left.
    internal static class CharacterInjuryLayout
    {
        private static readonly Vector2[] Head = { new(80, 14), new(87, 8), new(97, 7), new(105, 8), new(111, 14),
            new(114, 23), new(113, 30), new(106, 40), new(101, 44), new(92, 44), new(85, 40), new(79, 32), new(78, 24) };
        private static readonly Vector2[] Chest = { new(73, 65), new(84, 61), new(91, 65), new(96, 66),
            new(102, 65), new(108, 61), new(120, 65), new(122, 81), new(119, 101), new(118, 121),
            new(111, 119), new(103, 112), new(96, 109), new(88, 112), new(81, 119), new(73, 121), new(71, 100), new(69, 81) };
        private static readonly Vector2[] Abdomen = { new(75, 124), new(85, 120), new(92, 115), new(96, 114),
            new(101, 116), new(110, 122), new(117, 124), new(119, 137), new(121, 151), new(111, 156),
            new(96, 164), new(81, 156), new(71, 151), new(73, 136) };
        private static readonly Vector2[] Hand = { new(55, 159), new(63, 160), new(65, 168), new(66, 177),
            new(65, 183), new(63, 184), new(60, 182), new(56, 177), new(55, 171) };
        private static readonly Vector2[] Foot = { new(82, 296), new(92, 296), new(92, 304), new(93, 309),
            new(91, 312), new(80, 312), new(78, 310), new(80, 306) };
        // A tail is optional anatomy, shown behind the pelvis only for characters with a tail record.
        private static readonly Vector2[] Tail = { new(117, 166), new(123, 182), new(134, 199), new(146, 205),
            new(155, 201), new(163, 190), new(162, 198), new(157, 207), new(148, 213), new(136, 213),
            new(127, 208), new(119, 198), new(115, 187) };
        private static readonly Vector2[][] Heads = { Head };
        private static readonly Vector2[][] Torsos = { Chest, Abdomen };
        private static readonly Vector2[][] Hands = { Hand, Mirror(Hand) };
        private static readonly Vector2[][] Feet = { Foot, Mirror(Foot) };
        private static readonly Vector2[][] Tails = { Tail };

        internal static Vector2[][] Shapes(BodyPart part) => part switch
        {
            BodyPart.Head => Heads, BodyPart.Torso => Torsos, BodyPart.Hands => Hands,
            BodyPart.Feet => Feet, BodyPart.Tail => Tails, _ => throw new System.ArgumentOutOfRangeException(nameof(part))
        };

        internal static Rect Readout(BodyPart part) => part switch
        {
            BodyPart.Head => new Rect(13, 121, 145, 62), BodyPart.Torso => new Rect(384, 121, 145, 62),
            BodyPart.Hands => new Rect(13, 284, 145, 62), BodyPart.Feet => new Rect(384, 284, 145, 62),
            BodyPart.Tail => new Rect(384, 395, 145, 62), _ => throw new System.ArgumentOutOfRangeException(nameof(part))
        };

        private static Vector2[] Mirror(Vector2[] points)
        {
            var mirrored = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
                mirrored[points.Length - 1 - i] = new Vector2(192 - points[i].x, points[i].y);
            return mirrored;
        }
    }
}
