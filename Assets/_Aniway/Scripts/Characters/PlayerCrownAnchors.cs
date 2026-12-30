using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    // 머리 위치는 오른쪽을 보는 각 프레임의 왼쪽 위에서 잰 픽셀입니다.
    // 배열은 시트의 배치 순서가 아닌 스프라이트 이름 끝의 프레임 번호 순입니다.
    internal static class PlayerCrownAnchors
    {
        private static readonly Dictionary<string, Vector2Int[]> Frames = new()
        {
            ["Roadrunner_Idle"] = new Vector2Int[] { new(49, 15), new(49, 15), new(49, 15), new(49, 14), new(49, 14), new(49, 14), new(49, 14), new(49, 15), new(49, 15), new(51, 15), new(51, 15), new(51, 14), new(51, 14), new(49, 14), new(49, 14), new(49, 15) },
            ["Roadrunner_Walk"] = new Vector2Int[] { new(54, 20), new(53, 18), new(52, 19), new(53, 20), new(54, 20), new(53, 18), new(52, 19), new(53, 20) },
            ["Roadrunner_Attack"] = new Vector2Int[] { new(39, 14), new(65, 23), new(62, 22), new(54, 17), new(49, 15), new(49, 15) },
            ["Roadrunner_MoveAttack"] = new Vector2Int[] { new(44, 17), new(62, 21), new(60, 23), new(54, 20), new(54, 20), new(53, 18), new(52, 19), new(53, 20) },
            ["Roadrunner_Dash"] = new Vector2Int[] { new(54, 25), new(58, 28), new(58, 30), new(58, 28), new(58, 30), new(52, 19) },
            ["Roadrunner_Skill"] = new Vector2Int[] { new(53, 23), new(48, 16), new(53, 18), new(57, 17), new(61, 23), new(55, 19), new(51, 20), new(51, 29), new(45, 18), new(40, 14), new(44, 14), new(52, 18), new(40, 13), new(56, 23), new(35, 16), new(60, 22) },
            ["Roadrunner_Hurt"] = new Vector2Int[] { new(32, 20), new(49, 22), new(57, 30), new(59, 41), new(59, 44) },
            ["Roadrunner_AttackFinisher"] = new Vector2Int[] { new(40, 14), new(61, 21), new(62, 23), new(56, 18), new(50, 15), new(49, 15) },
            ["RoadrunnerFinisher_MoveAttack"] = new Vector2Int[] { new(44, 15), new(58, 19), new(58, 22), new(53, 20), new(54, 20), new(53, 18), new(52, 19), new(53, 20) },
            ["Roadrunner_Farewell"] = new Vector2Int[] { new(51, 20), new(42, 13), new(47, 15), new(49, 16), new(62, 25), new(65, 28), new(52, 20), new(51, 26), new(51, 30), new(38, 15), new(51, 18), new(46, 14), new(53, 19), new(57, 24) },

            ["Fox_Idle"] = new Vector2Int[] { new(50, 15), new(50, 15), new(50, 15), new(50, 14), new(50, 14), new(50, 14), new(50, 15), new(50, 15), new(50, 15), new(50, 15), new(50, 15), new(50, 14), new(50, 14), new(50, 14), new(50, 15), new(50, 15) },
            ["Fox_Walk"] = new Vector2Int[] { new(52, 18), new(51, 18), new(49, 18), new(48, 18), new(50, 18), new(52, 18), new(54, 19), new(54, 19) },
            ["Fox_Attack"] = new Vector2Int[] { new(45, 16), new(57, 18), new(60, 22), new(58, 21), new(53, 18), new(51, 16) },
            ["Fox_MoveAttack"] = new Vector2Int[] { new(51, 16), new(53, 18), new(54, 20), new(48, 18), new(49, 18), new(51, 18), new(54, 19), new(54, 19) },
            ["Fox_Dash"] = new Vector2Int[] { new(52, 19), new(59, 22), new(60, 24), new(55, 23), new(60, 22), new(54, 20) },
            ["Fox_Skill"] = new Vector2Int[] { new(52, 22), new(49, 15), new(60, 15), new(63, 18), new(68, 23), new(62, 25), new(54, 22), new(55, 34), new(54, 20), new(37, 15), new(42, 14), new(59, 23), new(39, 16), new(62, 23) },
            ["Fox_Hurt"] = new Vector2Int[] { new(40, 18), new(50, 22), new(54, 32), new(58, 37), new(57, 39) },
            ["Fox_Farewell"] = new Vector2Int[] { new(51, 19), new(48, 24), new(48, 23), new(48, 24), new(45, 15), new(38, 15), new(54, 22), new(54, 28), new(54, 28), new(39, 15), new(54, 20), new(48, 15), new(54, 20), new(58, 31) },

            ["Cobra_Idle"] = new Vector2Int[] { new(44, 14), new(45, 14), new(45, 14), new(45, 13), new(46, 13), new(45, 13), new(45, 13), new(45, 14), new(44, 14), new(43, 14), new(43, 14), new(43, 13), new(42, 13), new(43, 13), new(43, 13), new(43, 14) },
            ["Cobra_Walk"] = new Vector2Int[] { new(51, 13), new(51, 14), new(51, 14), new(51, 13), new(50, 13), new(50, 13), new(49, 13), new(48, 14), new(48, 14), new(48, 13), new(49, 13), new(50, 13) },
            ["Cobra_Attack"] = new Vector2Int[] { new(34, 15), new(56, 17), new(53, 16), new(48, 15), new(45, 14), new(44, 14) },
            ["Cobra_MoveAttack"] = new Vector2Int[] { new(39, 16), new(60, 17), new(57, 16), new(51, 15), new(50, 13), new(50, 13), new(49, 13), new(48, 14), new(48, 14), new(48, 13), new(49, 13), new(50, 13) },
            ["Cobra_Dash"] = new Vector2Int[] { new(50, 20), new(61, 43), new(61, 42), new(61, 43), new(61, 44), new(52, 15) },
            ["Cobra_Skill"] = new Vector2Int[] { new(48, 20), new(50, 24), new(60, 40), new(61, 45), new(60, 20), new(49, 16), new(46, 20), new(46, 28), new(61, 44), new(61, 43), new(61, 42), new(61, 43), new(46, 15), new(32, 16), new(40, 10), new(50, 18), new(32, 16), new(56, 17) },
            ["Cobra_Hurt"] = new Vector2Int[] { new(29, 16), new(45, 18), new(55, 23), new(60, 45), new(59, 47) },
            ["Cobra_Farewell"] = new Vector2Int[] { new(42, 11), new(40, 9), new(35, 11), new(49, 10), new(56, 21), new(60, 26), new(46, 17), new(47, 23), new(46, 29), new(33, 15), new(46, 16), new(41, 12), new(49, 16), new(55, 22) },

            ["Turtle_Idle"] = new Vector2Int[] { new(52, 24), new(52, 24), new(53, 24), new(53, 23), new(53, 23), new(53, 23), new(53, 23), new(52, 24), new(52, 24), new(52, 24), new(53, 24), new(53, 23), new(53, 23), new(53, 23), new(53, 23), new(52, 24) },
            ["Turtle_Walk"] = new Vector2Int[] { new(55, 27), new(56, 25), new(56, 25), new(56, 27), new(56, 28), new(57, 27), new(57, 25), new(55, 26) },
            ["Turtle_Attack"] = new Vector2Int[] { new(44, 26), new(61, 30), new(59, 29), new(53, 25), new(51, 24), new(52, 24) },
            ["Turtle_MoveAttack"] = new Vector2Int[] { new(48, 26), new(61, 27), new(60, 28), new(55, 27), new(56, 28), new(57, 27), new(57, 25), new(55, 26) },
            ["Turtle_Dash"] = new Vector2Int[] { new(47, 33), new(40, 38), new(38, 37), new(40, 38), new(39, 37), new(48, 31) },
            ["Turtle_Skill"] = new Vector2Int[] { new(51, 32), new(53, 21), new(57, 24), new(60, 28), new(60, 32), new(55, 32), new(47, 31), new(36, 38), new(35, 38), new(37, 37), new(40, 38), new(39, 36), new(41, 38), new(52, 27), new(44, 22), new(46, 18), new(60, 34), new(44, 26), new(61, 30) },
            ["Turtle_Hurt"] = new Vector2Int[] { new(40, 24), new(51, 31), new(57, 39), new(59, 42), new(59, 43) },
            ["Turtle_Farewell"] = new Vector2Int[] { new(49, 21), new(46, 19), new(56, 27), new(59, 32), new(45, 20), new(43, 20), new(55, 29), new(47, 31), new(36, 38), new(46, 21), new(54, 27), new(50, 22), new(55, 28), new(59, 33) },

            ["Platypus_Idle"] = new Vector2Int[] { new(50, 34), new(50, 34), new(50, 34), new(50, 33), new(50, 33), new(50, 33), new(50, 33), new(50, 34), new(50, 34), new(50, 34), new(50, 34), new(50, 33), new(50, 33), new(50, 33), new(50, 33), new(50, 34) },
            ["Platypus_Walk"] = new Vector2Int[] { new(52, 36), new(52, 34), new(52, 33), new(52, 35), new(53, 36), new(53, 35), new(53, 34), new(52, 35) },
            ["Platypus_Attack"] = new Vector2Int[] { new(42, 32), new(58, 38), new(56, 38), new(50, 33), new(49, 34), new(50, 34) },
            ["Platypus_MoveAttack"] = new Vector2Int[] { new(45, 33), new(57, 36), new(56, 36), new(50, 34), new(53, 36), new(53, 35), new(53, 34), new(52, 35) },
            ["Platypus_Dash"] = new Vector2Int[] { new(53, 39), new(57, 42), new(56, 41), new(57, 42), new(57, 42), new(53, 36) },
            ["Platypus_Skill"] = new Vector2Int[] { new(51, 39), new(51, 31), new(55, 33), new(57, 35), new(58, 39), new(54, 39), new(52, 37), new(51, 40), new(51, 36), new(42, 32), new(55, 42), new(56, 43), new(56, 43), new(42, 32), new(58, 38) },
            ["Platypus_Hurt"] = new Vector2Int[] { new(41, 32), new(50, 38), new(54, 42), new(55, 44), new(55, 43) },
            ["Platypus_Farewell"] = new Vector2Int[] { new(51, 35), new(52, 36), new(48, 32), new(49, 33), new(42, 32), new(41, 32), new(52, 38), new(54, 42), new(55, 43), new(42, 32), new(52, 37), new(47, 32), new(52, 37), new(54, 41) },

            ["Rhino_Idle"] = new Vector2Int[] { new(49, 24), new(49, 24), new(49, 24), new(49, 23), new(49, 23), new(49, 23), new(49, 23), new(49, 24), new(49, 24), new(49, 24), new(49, 24), new(49, 23), new(49, 23), new(49, 23), new(49, 23), new(49, 24) },
            ["Rhino_Walk"] = new Vector2Int[] { new(52, 28), new(52, 26), new(52, 25), new(52, 27), new(52, 29), new(52, 27), new(52, 26), new(52, 27) },
            ["Rhino_Attack"] = new Vector2Int[] { new(55, 37), new(50, 20), new(46, 18), new(49, 23), new(51, 26), new(49, 24) },
            ["Rhino_MoveAttack"] = new Vector2Int[] { new(57, 34), new(49, 21), new(46, 20), new(49, 24), new(52, 29), new(52, 27), new(52, 26), new(52, 27) },
            ["Rhino_Dash"] = new Vector2Int[] { new(54, 33), new(58, 31), new(59, 31), new(59, 33), new(58, 32), new(52, 25) },
            ["Rhino_Skill"] = new Vector2Int[] { new(52, 33), new(50, 21), new(55, 24), new(58, 28), new(59, 33), new(54, 32), new(53, 31), new(55, 37), new(54, 32), new(54, 35), new(58, 32), new(57, 32), new(57, 33), new(57, 32), new(58, 31), new(59, 31), new(59, 33), new(59, 33), new(52, 29), new(41, 22), new(41, 16), new(58, 34), new(42, 24), new(58, 29) },
            ["Rhino_Hurt"] = new Vector2Int[] { new(38, 22), new(49, 30), new(55, 38), new(55, 38), new(55, 37) },
            ["Rhino_Farewell"] = new Vector2Int[] { new(53, 31), new(58, 38), new(56, 36), new(58, 38), new(42, 21), new(39, 21), new(53, 31), new(55, 37), new(54, 37), new(41, 22), new(52, 29), new(47, 22), new(53, 30), new(56, 36) },
        };

        internal static bool TryGetPosition(Sprite sprite, out Vector2 position)
        {
            position = default;
            if (sprite == null) return false;
            string name = sprite.name;
            int split = name.LastIndexOf('_');
            if (split < 0 || !int.TryParse(name.Substring(split + 1), out int frame) ||
                !Frames.TryGetValue(name.Substring(0, split), out var poses) ||
                frame < 0 || frame >= poses.Length) return false;

            Vector2Int head = poses[frame];
            Vector2 pixelPosition = new Vector2(head.x, sprite.rect.height - head.y);
            position = (pixelPosition - sprite.pivot) / sprite.pixelsPerUnit;
            return true;
        }

        // 동물 원본 스프라이트의 48px/m를 기준으로 잡은 기본 왕관의 실제 너비입니다.
        internal static float WorldWidth(string animalId) => (animalId switch
        {
            "Roadrunner" => 15f,
            "Fox" => 19f,
            "Cobra" => 18f,
            "Turtle" => 17f,
            "Platypus" => 16f,
            "Rhino" => 19f,
            _ => 0f,
        }) / 48f;
    }
}
