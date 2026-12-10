// 다른 사람 캐릭터 — 받은 상태(초당 20번)를 조금 늦게(Delay) 재생하며 사이를 보간해요.
// 새 상태가 늦으면 마지막 속도로 잠깐(MaxExtrapolate) 이어 가요. 물리·판정 없음 (SushiCharacter.IsRemote).
using System.Collections.Generic;
using SushiRun.Core.Movement;
using UnityEngine;

namespace SushiRun.Runtime
{
    [DisallowMultipleComponent]
    public sealed class NetPuppet : MonoBehaviour
    {
        [Tooltip("받은 상태를 이만큼 늦게 재생 (초). 패킷 간격(0.05)의 2배쯤")]
        public float Delay = 0.1f;

        [Tooltip("새 상태가 안 오면 마지막 속도로 이어 가는 최대 시간 (초)")]
        public float MaxExtrapolate = 0.25f;

        [Tooltip("이보다 멀리 튀면 순간이동 (부활·체크포인트)")]
        public float TeleportDistance = 4f;

        private struct Snap
        {
            public float T;
            public Vector3 Pos;
            public Vector3 Vel;
            public float Yaw;
            public MotorMode Mode;
            public byte Flags;
        }

        private const byte FlagGrounded = 1;
        private const byte FlagHidden = 2;

        private readonly List<Snap> _buf = new List<Snap>();
        private float _offset; // 내 시계 - 보낸 쪽 시계 (지연 포함)
        private bool _hasOffset;
        private Vector3 _lastPos;
        private bool _placed;

        public int NetId;
        public string DisplayName = "";
        public SushiCharacter Character { get; private set; }

        /// <summary>마지막으로 받은 지 몇 초 (연결 상태 표시용).</summary>
        public float SinceLast => _buf.Count > 0 ? Time.time - (_buf[_buf.Count - 1].T + _offset) : float.PositiveInfinity;

        private void Awake()
        {
            Character = GetComponent<SushiCharacter>();
        }

        public void Push(NetStateMsg m)
        {
            float now = Time.time;
            float o = now - m.Time;
            if (!_hasOffset)
            {
                _offset = o;
                _hasOffset = true;
            }
            else
            {
                // 지연이 줄면 빨리, 늘면 천천히 따라가요 (튀는 패킷 하나에 흔들리지 않게)
                _offset = o < _offset ? Mathf.Lerp(_offset, o, 0.3f) : Mathf.Lerp(_offset, o, 0.01f);
            }

            var s = new Snap
            {
                T = m.Time,
                Pos = m.Pos,
                Vel = m.Vel,
                Yaw = m.Yaw,
                Mode = (MotorMode)m.Mode,
                Flags = m.Flags,
            };
            // 시간 순으로 끼워 넣어요 (Unreliable이라 순서가 바뀔 수 있음)
            int i = _buf.Count;
            while (i > 0 && _buf[i - 1].T > s.T)
            {
                i--;
            }
            if (i > 0 && Mathf.Approximately(_buf[i - 1].T, s.T))
            {
                return; // 중복
            }
            _buf.Insert(i, s);
            if (_buf.Count > 40)
            {
                _buf.RemoveAt(0);
            }
        }

        public void PlayEvent(NetEventMsg m)
        {
            if (Character == null)
            {
                return;
            }
            if (m.Kind == NetPlay.EventAttack)
            {
                AttackAbility attack = Character.GetComponent<AttackAbility>();
                if (attack != null)
                {
                    attack.PlayRemoteAttack(Mathf.RoundToInt(m.Value));
                }
                return;
            }
            Character.PlayRemoteEvent(m.Kind, m.Vec, m.Value);
        }

        private void FixedUpdate()
        {
            if (Character == null || _buf.Count == 0)
            {
                return;
            }
            float renderT = Time.time - _offset - Delay;

            // 지나간 상태 정리 (보간에 쓸 앞쪽 하나는 남겨요)
            while (_buf.Count > 2 && _buf[1].T <= renderT)
            {
                _buf.RemoveAt(0);
            }

            Snap a = _buf[0];
            Snap cur;
            if (renderT <= a.T || _buf.Count == 1)
            {
                cur = a;
                if (renderT > a.T)
                {
                    // 하나뿐이고 이미 지남 → 속도로 잠깐 이어 가기
                    float ex = Mathf.Min(renderT - a.T, MaxExtrapolate);
                    cur.Pos = a.Pos + a.Vel * ex;
                }
            }
            else
            {
                Snap b = _buf[1];
                if (renderT >= b.T)
                {
                    cur = b;
                    float ex = Mathf.Min(renderT - b.T, MaxExtrapolate);
                    cur.Pos = b.Pos + b.Vel * ex;
                }
                else
                {
                    float t = Mathf.InverseLerp(a.T, b.T, renderT);
                    cur = t < 0.5f ? a : b; // 모드·플래그는 가까운 쪽
                    cur.Pos = Vector3.Lerp(a.Pos, b.Pos, t);
                    cur.Vel = Vector3.Lerp(a.Vel, b.Vel, t);
                    cur.Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t);
                }
            }

            bool hidden = (cur.Flags & FlagHidden) != 0;
            if (hidden)
            {
                if (!Character.IsDespawned)
                {
                    Character.Despawn();
                }
                _placed = false;
                return;
            }
            if (Character.IsDespawned || !_placed || (cur.Pos - _lastPos).sqrMagnitude > TeleportDistance * TeleportDistance)
            {
                Character.Respawn(cur.Pos, cur.Yaw); // 처음 보임·부활·순간이동
                _placed = true;
            }
            Character.ApplyRemote(cur.Pos, cur.Yaw, cur.Vel, cur.Mode, (cur.Flags & FlagGrounded) != 0);
            _lastPos = cur.Pos;
        }
    }
}
