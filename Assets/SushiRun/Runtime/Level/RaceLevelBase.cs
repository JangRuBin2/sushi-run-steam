// 레이스 맵 공통 (로블록스판에서 옮긴 2차 레이스 맵들이 씀): 출발 자리, 완주 기록, 화면 글씨, 봇 길 도우미.
// 기존 맵(회전 벨트·설거지통·우주)은 각자 같은 코드를 갖고 있어요 — 건드리지 않았어요.
using System.Collections.Generic;
using UnityEngine;

namespace SushiRun.Runtime
{
    public abstract class RaceLevelBase : PrototypeLevel
    {
        protected const float StartZ = 1f;

        /// <summary>결승선 z (Build에서 정해요).</summary>
        protected float FinishZ = 100f;

        protected int CheckpointCount = 3;

        /// <summary>이 맵이 새로 만든 재질 (없어질 때 지워요).</summary>
        protected readonly List<Material> Owned = new List<Material>();

        private float _bestTime = -1f;

        public override Vector3 SpawnPoint(int index, out float yaw)
        {
            yaw = 0f;
            int col = index % 3;
            int row = index / 3;
            return transform.TransformPoint(new Vector3(-2.6f + 2.6f * col, 0.05f, StartZ + 2.2f * (row % 3)));
        }

        /// <summary>봇 길: 지나갈 점.</summary>
        protected void Way(float x, float z, float radius = 1.4f, float y = 0f)
        {
            BotPath.Add(new BotWaypoint(new Vector3(x, y, z), radius));
        }

        /// <summary>봇 길: 여기(가장자리)에서 점프.</summary>
        protected void Hop(float x, float z, float y = 0f)
        {
            BotPath.Add(new BotWaypoint(new Vector3(x, y, z), 1.0f, true));
        }

        protected virtual void OnDestroy()
        {
            GreyboxKit.SetupLighting(RenderSettings.sun); // 다른 맵 조명으로 되돌려요
            for (int i = 0; i < Owned.Count; i++)
            {
                if (Owned[i] != null)
                {
                    Destroy(Owned[i]);
                }
            }
            Owned.Clear();
        }

        protected override void OnRegistered(Runner r)
        {
            r.StartTime = Time.time;
        }

        public override void ReachFinish(SushiCharacter ch)
        {
            Runner r = Find(ch);
            if (r == null || r.Finished || ch.IsDespawned || r.RespawnAt >= 0f)
            {
                return;
            }
            if (MatchFinish(r))
            {
                return; // 한 판 흐름: 완주하면 빠져요
            }
            r.Finished = true;
            r.FinishTime = Time.time - r.StartTime;
            if (r.Best < 0f || r.FinishTime < r.Best)
            {
                r.Best = r.FinishTime;
            }
            if (_bestTime < 0f || r.FinishTime < _bestTime)
            {
                _bestTime = r.FinishTime;
            }
            // 잠깐 기뻐한 뒤 출발점으로 (다시 달리기)
            float yaw;
            r.RespawnPos = SpawnPoint(r.SpawnIndex, out yaw);
            r.RespawnYaw = yaw;
            r.Checkpoint = -1;
            ScheduleRespawn(r, ch == Player ? 3.5f : 2f, false);
        }

        protected override void OnRespawned(Runner r)
        {
            if (r.Finished)
            {
                r.Finished = false;
                r.StartTime = Time.time;
            }
        }

        public override string StatusText(SushiCharacter player)
        {
            Runner r = Find(player);
            if (r == null)
            {
                return Title;
            }
            float t = r.Finished ? r.FinishTime : Time.time - r.StartTime;
            string best = r.Best >= 0f ? string.Format(" · 내 최고 {0:0.0}초", r.Best) : "";
            string all = _bestTime >= 0f ? string.Format(" · 전체 최고 {0:0.0}초", _bestTime) : "";
            return string.Format("{0}\n기록 {1:0.0}초 · 체크포인트 {2}/{3}{4}{5}", Title, t, r.Checkpoint + 1, CheckpointCount, best, all);
        }

        public override string CenterText(SushiCharacter player)
        {
            Runner r = Find(player);
            if (r != null && r.Finished)
            {
                return string.Format("완주! {0:0.00}초", r.FinishTime);
            }
            return base.CenterText(player);
        }
    }
}
