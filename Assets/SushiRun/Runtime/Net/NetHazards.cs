// 랜덤 장애물 (집게·끓어오름·생선·운석·증기) — 방장이 고른 위치·순간을 참가자에게 보내요.
// 장애물은 고른 순간 Report를 부르고, 참가자 PC에서는 NetStart로 같은 것을 시작해요.
// 판정(넘어뜨리기)은 각 PC가 자기 캐릭터만 해요 (원격 캐릭터는 Knock를 무시).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SushiRun.Runtime
{
    public interface INetHazard
    {
        /// <summary>참가자 PC: 방장이 보낸 것으로 시작 (Report는 부르지 않아요).</summary>
        void NetStart(Vector4[] data);
    }

    /// <summary>방장이 계속 보내는 상태 (회전체·범고래). 맵 안 순서대로 이어 붙여 초당 4번.</summary>
    public interface INetContinuous
    {
        int NetFloats { get; }

        /// <summary>방장: 지금 상태를 NetFloats개 붙여요.</summary>
        void NetWrite(List<float> buf);

        /// <summary>참가자: d[o..o+NetFloats)를 latency초 전 방장 상태로 받아요.</summary>
        void NetRead(float[] d, int o, float latency);
    }

    public static class NetHazards
    {
        /// <summary>방장 PC에서 장애물이 시작될 때 (NetPlay가 보내요).</summary>
        public static event Action<INetHazard, Vector4[]> Started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Started = null;
        }

        /// <summary>참가자는 스스로 고르지 않아요 (방장이 보낸 것만).</summary>
        public static bool SelfTrigger => !NetClock.Follower;

        public static void Report(INetHazard hazard, params Vector4[] data)
        {
            if (!NetClock.Follower)
            {
                Started?.Invoke(hazard, data);
            }
        }
    }
}
