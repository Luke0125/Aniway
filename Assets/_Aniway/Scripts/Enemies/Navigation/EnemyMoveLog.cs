using UnityEngine;

namespace AniWay
{
    /// <summary>벽 문제의 기록. 끼임과 끼임 구조는 늘 Console에 적는다. 막힌 탄과 벽 박힘은 시험 코스에서만 적고, 시험 화면이 수를 보여 준다.
    /// 전투 방에서 생긴 일은 그 방의 기록(RoomFightRecord)에도 장애물마다 센다.</summary>
    public static class EnemyMoveLog
    {
        /// <summary>적과 벽 사이에 생기는 일.</summary>
        public enum Kind { Stuck, Rescued, BlockedShot, ChargeWallHit }

        const float BodyReach = 0.8f;   // 몸 가운데에서 이 거리(m) 안의 장애물에 걸린 것으로 친다
        const float ShotReach = 0.1f;   // 탄은 부딪힌 점으로 본다

        /// <summary>시험 코스에서만 켠다: 막힌 탄과 벽 박힘도 Console에 적는다.</summary>
        public static bool Verbose;

        public static int StuckCount { get; private set; }
        public static int RescueCount { get; private set; }
        public static int BlockedShotCount { get; private set; }
        public static int ChargeWallHitCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Verbose = false;
            StuckCount = RescueCount = BlockedShotCount = ChargeWallHitCount = 0;
        }

        public static void Stuck(string enemy, Vector2 position, float seconds, float fieldOnlySeconds)
        {
            StuckCount++;
            RoomLayouts.Note(Kind.Stuck, position, BodyReach);
            Debug.Log($"[끼임] {enemy} {position} — {seconds:0.#}초 동안 벽에 닿은 채 못 움직여서 {fieldOnlySeconds:0.#}초 동안 거리 지도만 따라간다{RoomLayouts.Describe(position)}");
        }

        public static void Rescued(string enemy, Vector2 from, Vector2 to, bool moved)
        {
            RescueCount++;
            RoomLayouts.Note(Kind.Rescued, from, BodyReach);
            if (moved) Debug.Log($"[끼임 구조] {enemy} {from} → {to} — 오래 못 움직여서 가까운 빈칸으로 옮겼다{RoomLayouts.Describe(from)}");
            else Debug.LogWarning($"[끼임 구조] {enemy} {from} — 오래 못 움직이는데 가까이에 옮길 칸이 없다(맵의 틈을 확인){RoomLayouts.Describe(from)}");
        }

        public static void BlockedShot(string attack, Vector2 position)
        {
            BlockedShotCount++;
            RoomLayouts.Note(Kind.BlockedShot, position, ShotReach);
            if (Verbose) Debug.Log($"[막힌 탄] {attack} {position}");
        }

        public static void ChargeWallHit(string enemy, string attack, Vector2 position)
        {
            ChargeWallHitCount++;
            RoomLayouts.Note(Kind.ChargeWallHit, position, BodyReach);
            if (Verbose) Debug.Log($"[벽 박힘] {enemy} · {attack} {position}");
        }
    }
}
