// 네트워크 메시지 (Fish-Net Broadcast). 프리팹·NetworkObject 없이 메시지만 주고받아요.
// 위치는 각자 자기 캐릭터가 주인(owner-authoritative): 내 PC가 계산한 내 위치를 보내고, 남의 것은 받아서 따라가요.
using FishNet.Broadcast;
using UnityEngine;

namespace SushiRun.Runtime
{
    /// <summary>클라이언트 → 서버: 들어왔어요 (스팀 닉네임).</summary>
    public struct NetHelloMsg : IBroadcast
    {
        public string Name;
    }

    /// <summary>서버 → 모두: 방에 있는 사람 (들어온 순서 = 자리 번호 = 색·출발 위치).</summary>
    public struct NetRosterMsg : IBroadcast
    {
        public int[] Ids;
        public string[] Names;
    }

    /// <summary>서버 → 모두: 이 맵으로 (방장이 고름). Seq가 바뀌면 맵을 다시 만들어요.</summary>
    public struct NetMapMsg : IBroadcast
    {
        public byte Kind;
        public int Seq;
        public float StartTime; // 방장이 이 맵을 만든 시각 (방장 시계) — 판 타이머·주기 장애물 기준
        public float HostTime; // 보낸 순간 방장 시계 (참가자가 시계 차이를 재요)

        // 한 판 라운드 (Round가 0이면 자유 플레이)
        public byte Round;
        public byte RoundCount;
        public byte RoundKind; // Core.Rules.RoundKind
        public byte Qualify;
        public int[] Alive; // 이번 라운드를 뛰는 사람 (나머지는 구경)
    }

    /// <summary>서버 → 모두: 한 판 진행 상태 (누가 완주·탈락할 때마다).</summary>
    public struct NetMatchMsg : IBroadcast
    {
        public int Seq; // 맵 번호 (서버가 채워요)
        public byte Phase; // Core.Rules.MatchPhase
        public byte StillIn;
        public byte Total;
        public int Winner; // 없으면 -1
        public int[] Alive;
        public int[] Ids; // Places와 같은 순서
        public int[] Places; // 아직이면 0
    }

    /// <summary>클라이언트 → 서버: 이번 라운드에서 내가 완주(true)·탈락(false)했어요.</summary>
    public struct NetResultMsg : IBroadcast
    {
        public int Seq;
        public bool Finished;
    }

    /// <summary>서버 → 모두: 방장 맵 상태 (초당 4번). 회전체 각도·속도·멈춤 + 시계.</summary>
    public struct NetLevelMsg : IBroadcast
    {
        public int Seq; // 맵 번호 (다른 맵 것은 버려요)
        public float HostTime;
        public float[] Rotors; // Rotator.NetFloats개씩
    }

    /// <summary>서버 → 모두: 방장 PC에서 랜덤 장애물이 시작됨 (Index = 맵 안 INetHazard 순서).</summary>
    public struct NetHazardMsg : IBroadcast
    {
        public int Seq;
        public int Index;
        public Vector4[] Data;
    }

    /// <summary>내 캐릭터 상태 (초당 20번, 순서 보장 없음). Id는 서버가 채워요.</summary>
    public struct NetStateMsg : IBroadcast
    {
        public int Id;
        public float Time; // 보낸 쪽 시계 (보간용)
        public Vector3 Pos;
        public Vector3 Vel;
        public float Yaw;
        public byte Mode; // MotorMode
        public byte Flags; // 1 = 땅, 2 = 안 보임(떨어짐)
    }

    /// <summary>연출 이벤트 (점프·착지·다이브·넘어짐·일어남·공격). Id는 서버가 채워요.</summary>
    public struct NetEventMsg : IBroadcast
    {
        public int Id;
        public byte Kind; // SushiCharacter.Event* 또는 NetPlay.EventAttack·EventThrow
        public Vector3 Vec;
        public Vector3 Vec2; // 밥풀 던지기: 속도 (Vec = 출발 자리)
        public float Value;
    }

    /// <summary>내 공격이 Target을 맞혔어요 → 서버가 Target 주인에게만 전달.</summary>
    public struct NetHitMsg : IBroadcast
    {
        public int Target;
        public Vector3 Vel;
        public float Stun;
    }
}
