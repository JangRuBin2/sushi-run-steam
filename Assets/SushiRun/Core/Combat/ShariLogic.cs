// 샤리싸움 규칙 — 몸에 붙은 밥풀을 떼서 던지고, 맞으면 체력이 깎이고 뒤로 밀려요.
//   탄창: 밥풀 N발, 다 쓰면 몸을 뭉쳐 다시 채움(재장전). 체력 0 또는 낙하 = 탈락.
//   왕 오니기리: N초마다 확률로 한 명이 변해요 — 탄창 무한 · 맞는 범위 커짐 · 체력 조금 증가.
// 판정은 모두 여기 (스킨 id 안 씀). 시간·난수는 밖에서 넣어요 (테스트로 고정).
using System;
using System.Collections.Generic;

namespace SushiRun.Core.Combat
{
    [Serializable]
    public sealed class ShariConfig
    {
        // 탄창
        public int Ammo = 6;
        public float ThrowInterval = 0.35f; // 연사 간격
        public float ReloadSeconds = 1.5f; // 다 쓰면 몸 뭉치는 시간

        // 밥풀 덩어리
        public float BallSpeed = 17f;
        public float BallLift = 2.2f; // 살짝 위로 던져 포물선
        public float BallGravity = 7f;
        public float BallLife = 1.3f;
        public float BallRadius = 0.22f;

        // 맞으면
        public int MaxHp = 100;
        public int Damage = 20;
        public float KnockHorizontal = 7f;
        public float KnockUp = 3.2f;
        public float Stun = 0.55f;
        public float HurtRadius = 0.55f; // 몸 맞는 범위 (몸 중심 기준 구)
        public float SpawnGrace = 2f; // 나오고 이 시간 동안은 안 맞아요

        // 왕 오니기리
        public float KingRollEvery = 8f;
        public float KingChance = 0.5f;
        public float KingSeconds = 12f;
        public float KingHurtScale = 1.8f;
        public int KingHpBonus = 30;

        // 던질 때 살짝 맞춰 주는 각도 (사람·봇 같음)
        public float AimAssistDeg = 20f;
        public float AimAssistRange = 15f;

        public static readonly ShariConfig Default = new ShariConfig();
    }

    /// <summary>한 사람의 밥풀 탄창.</summary>
    public struct ShariAmmo
    {
        public int Count;
        public float ReloadUntil; // > now 이면 뭉치는 중
        public float NextThrowAt;

        public static ShariAmmo Full(ShariConfig c) => new ShariAmmo { Count = c.Ammo, ReloadUntil = 0f, NextThrowAt = 0f };

        public bool Reloading(float now) => ReloadUntil > now;
    }

    public static class ShariLogic
    {
        /// <summary>재장전이 끝났으면 탄창을 채워요.</summary>
        public static void Tick(ref ShariAmmo a, float now, ShariConfig c)
        {
            if (a.Count <= 0 && a.ReloadUntil > 0f && now >= a.ReloadUntil)
            {
                a.Count = c.Ammo;
                a.ReloadUntil = 0f;
            }
        }

        /// <summary>던질 수 있으면 한 발 쓰고 true. 왕이면 탄창이 줄지 않아요. 마지막 발이면 재장전 시작.</summary>
        public static bool TryThrow(ref ShariAmmo a, float now, bool king, ShariConfig c)
        {
            Tick(ref a, now, c);
            if (now < a.NextThrowAt)
            {
                return false;
            }
            if (!king && (a.Count <= 0 || a.Reloading(now)))
            {
                return false;
            }
            a.NextThrowAt = now + c.ThrowInterval;
            if (king)
            {
                return true;
            }
            a.Count--;
            if (a.Count <= 0)
            {
                a.Count = 0;
                a.ReloadUntil = now + c.ReloadSeconds;
            }
            return true;
        }

        /// <summary>맞는 범위 반지름 (왕이면 커짐).</summary>
        public static float HurtRadius(bool king, ShariConfig c) => king ? c.HurtRadius * c.KingHurtScale : c.HurtRadius;

        /// <summary>최대 체력 (왕이면 조금 많음).</summary>
        public static int MaxHp(bool king, ShariConfig c) => king ? c.MaxHp + c.KingHpBonus : c.MaxHp;

        /// <summary>왕이 될 때: 늘어난 만큼 체력도 채워요.</summary>
        public static int OnBecomeKing(int hp, ShariConfig c) => Math.Min(hp + c.KingHpBonus, MaxHp(true, c));

        /// <summary>왕이 끝날 때: 보통 최대치로 깎아요 (0이 되진 않음).</summary>
        public static int OnKingEnd(int hp, ShariConfig c) => Math.Max(1, Math.Min(hp, c.MaxHp));

        /// <summary>맞은 뒤 체력 (0 아래로는 안 내려감).</summary>
        public static int AfterHit(int hp, ShariConfig c) => Math.Max(0, hp - c.Damage);

        /// <summary>날아가는 공(a→b 한 틱 구간)이 몸(center, 반지름 hurt)에 닿나요.</summary>
        public static bool SegmentHits(Vec3 a, Vec3 b, Vec3 center, float hurtRadius, ShariConfig c)
        {
            float r = hurtRadius + c.BallRadius;
            Vec3 ab = b - a;
            Vec3 ac = center - a;
            float len2 = ab.X * ab.X + ab.Y * ab.Y + ab.Z * ab.Z;
            float t = len2 > 1e-9f ? (ac.X * ab.X + ac.Y * ab.Y + ac.Z * ab.Z) / len2 : 0f;
            t = Math.Max(0f, Math.Min(1f, t));
            Vec3 p = a + ab * t;
            return Vec3.Distance(p, center) <= r;
        }

        /// <summary>맞은 쪽 튕김: 공이 날아온 방향(수평)으로 밀고 살짝 띄워요.</summary>
        public static Vec3 KnockFor(Vec3 ballVelocity, ShariConfig c)
        {
            float len = ballVelocity.FlatLength;
            float dx = 0f, dz = 1f;
            if (len > 1e-6f)
            {
                dx = ballVelocity.X / len;
                dz = ballVelocity.Z / len;
            }
            return new Vec3(dx * c.KnockHorizontal, c.KnockUp, dz * c.KnockHorizontal);
        }

        /// <summary>왕 오니기리 추첨. roll·pick은 0~1 난수. 이미 왕이 있거나 후보가 없거나 확률에 못 들면 -1.</summary>
        public static int RollKing(IReadOnlyList<int> candidateIds, bool kingExists, double roll, double pick, ShariConfig c)
        {
            if (kingExists || candidateIds == null || candidateIds.Count == 0 || roll >= c.KingChance)
            {
                return -1;
            }
            int i = (int)(pick * candidateIds.Count);
            if (i >= candidateIds.Count)
            {
                i = candidateIds.Count - 1;
            }
            return candidateIds[Math.Max(0, i)];
        }

        /// <summary>던지는 방향(수평 단위벡터 dx,dz)을 근처 상대 쪽으로 살짝 맞춰요. 범위 안 가장 가까운 각도의 상대.
        /// 없으면 원래 방향. 반환: 수평 단위벡터.</summary>
        public static Vec3 AimAssist(Vec3 from, Vec3 dir, IReadOnlyList<Vec3> targets, ShariConfig c)
        {
            float dl = dir.FlatLength;
            if (dl < 1e-6f)
            {
                return new Vec3(0f, 0f, 1f);
            }
            float fx = dir.X / dl, fz = dir.Z / dl;
            float cosMax = (float)Math.Cos(c.AimAssistDeg * Math.PI / 180.0);
            float bestCos = cosMax;
            Vec3 best = new Vec3(fx, 0f, fz);
            if (targets == null)
            {
                return best;
            }
            for (int i = 0; i < targets.Count; i++)
            {
                float tx = targets[i].X - from.X, tz = targets[i].Z - from.Z;
                float tl = (float)Math.Sqrt(tx * tx + tz * tz);
                if (tl < 1e-4f || tl > c.AimAssistRange)
                {
                    continue;
                }
                float cos = (tx * fx + tz * fz) / tl;
                if (cos > bestCos)
                {
                    bestCos = cos;
                    best = new Vec3(tx / tl, 0f, tz / tl);
                }
            }
            return best;
        }
    }
}
