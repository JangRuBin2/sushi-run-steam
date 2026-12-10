// 장애물 시계 — 친구와 플레이할 때 모든 PC가 방장 시계로 장애물을 돌리게 해요.
// 혼자 플레이(Offset 0, LevelStart 없음)에서는 Time.time·Time.fixedTime과 똑같아요.
using UnityEngine;

namespace SushiRun.Runtime
{
    public static class NetClock
    {
        /// <summary>방장 시계 - 내 시계 (초). 방장·혼자면 0.</summary>
        public static float Offset;

        /// <summary>친구와 플레이 중 (방장·참가자 모두). 혼자서만 되는 규칙(샤리싸움 왕 뽑기 등)을 꺼요.</summary>
        public static bool Online;

        /// <summary>참가자(방장 아님) — 랜덤 장애물을 직접 고르지 않고 방장이 보낸 것만 따라요.</summary>
        public static bool Follower;

        /// <summary>방장이 지금 맵을 만든 시각 (방장 시계). 음수면 없음 → 지금.</summary>
        public static float LevelStart = -1f;

        /// <summary>장애물 시각 (Update용).</summary>
        public static float Now => Time.time + Offset;

        /// <summary>장애물 시각 (FixedUpdate용).</summary>
        public static float FixedNow => Time.fixedTime + Offset;

        /// <summary>판 시작 시각: 방장이 정해 준 게 있으면 그것, 없으면 지금.</summary>
        public static float StartOrNow => LevelStart >= 0f ? LevelStart : Now;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Offset = 0f;
            Online = false;
            Follower = false;
            LevelStart = -1f;
        }
    }
}
