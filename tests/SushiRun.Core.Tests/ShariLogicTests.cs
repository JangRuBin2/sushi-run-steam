using System.Collections.Generic;
using SushiRun.Core.Combat;
using Xunit;

namespace SushiRun.Core.Tests
{
    public class ShariLogicTests
    {
        private static readonly ShariConfig C = new ShariConfig();

        [Fact]
        public void ThrowsUntilEmptyThenReloads()
        {
            var a = ShariAmmo.Full(C);
            float t = 0f;
            for (int i = 0; i < C.Ammo; i++)
            {
                Assert.True(ShariLogic.TryThrow(ref a, t, false, C));
                t += C.ThrowInterval;
            }
            Assert.Equal(0, a.Count);
            Assert.True(a.Reloading(t));
            Assert.False(ShariLogic.TryThrow(ref a, t, false, C)); // 뭉치는 중
            float done = a.ReloadUntil;
            Assert.True(ShariLogic.TryThrow(ref a, done, false, C)); // 다 뭉치면 다시
            Assert.Equal(C.Ammo - 1, a.Count);
        }

        [Fact]
        public void ThrowIntervalLimitsSpam()
        {
            var a = ShariAmmo.Full(C);
            Assert.True(ShariLogic.TryThrow(ref a, 0f, false, C));
            Assert.False(ShariLogic.TryThrow(ref a, C.ThrowInterval * 0.5f, false, C));
            Assert.Equal(C.Ammo - 1, a.Count);
        }

        [Fact]
        public void KingNeverRunsOut()
        {
            var a = ShariAmmo.Full(C);
            float t = 0f;
            for (int i = 0; i < C.Ammo * 3; i++)
            {
                Assert.True(ShariLogic.TryThrow(ref a, t, true, C));
                t += C.ThrowInterval;
            }
            Assert.Equal(C.Ammo, a.Count);
            Assert.False(a.Reloading(t));
        }

        [Fact]
        public void KingHasBiggerHurtRadiusAndMoreHp()
        {
            Assert.True(ShariLogic.HurtRadius(true, C) > ShariLogic.HurtRadius(false, C));
            Assert.Equal(C.MaxHp + C.KingHpBonus, ShariLogic.MaxHp(true, C));
            Assert.Equal(70 + C.KingHpBonus, ShariLogic.OnBecomeKing(70, C));
            Assert.Equal(C.MaxHp + C.KingHpBonus, ShariLogic.OnBecomeKing(C.MaxHp, C));
            Assert.Equal(C.MaxHp, ShariLogic.OnKingEnd(C.MaxHp + C.KingHpBonus, C));
            Assert.Equal(1, ShariLogic.OnKingEnd(0, C));
        }

        [Fact]
        public void FiveHitsKnockOut()
        {
            int hp = C.MaxHp;
            int hits = 0;
            while (hp > 0)
            {
                hp = ShariLogic.AfterHit(hp, C);
                hits++;
            }
            Assert.Equal(5, hits);
            Assert.Equal(0, ShariLogic.AfterHit(0, C));
        }

        [Fact]
        public void SegmentHitUsesHurtRadius()
        {
            var center = new Vec3(0f, 0.5f, 5f);
            // 옆으로 0.9 m 비껴 지나감: 보통은 빗나가고, 왕(범위 큼)은 맞아요
            var a = new Vec3(0.9f, 0.5f, 0f);
            var b = new Vec3(0.9f, 0.5f, 10f);
            Assert.False(ShariLogic.SegmentHits(a, b, center, ShariLogic.HurtRadius(false, C), C));
            Assert.True(ShariLogic.SegmentHits(a, b, center, ShariLogic.HurtRadius(true, C), C));
            // 구간이 몸 앞에서 끝나면 안 맞아요
            Assert.False(ShariLogic.SegmentHits(new Vec3(0f, 0.5f, 0f), new Vec3(0f, 0.5f, 3f), center, 0.55f, C));
        }

        [Fact]
        public void KnockPushesAlongBallFlight()
        {
            Vec3 k = ShariLogic.KnockFor(new Vec3(0f, -3f, 10f), C);
            Assert.Equal(0f, k.X, 3);
            Assert.Equal(C.KnockHorizontal, k.Z, 3);
            Assert.Equal(C.KnockUp, k.Y, 3);
        }

        [Fact]
        public void KingRollRespectsChanceAndSingleKing()
        {
            var ids = new List<int> { 3, 7, 9 };
            Assert.Equal(-1, ShariLogic.RollKing(ids, false, C.KingChance + 0.01, 0.0, C));
            Assert.Equal(-1, ShariLogic.RollKing(ids, true, 0.0, 0.0, C));
            Assert.Equal(-1, ShariLogic.RollKing(new List<int>(), false, 0.0, 0.0, C));
            Assert.Equal(3, ShariLogic.RollKing(ids, false, 0.1, 0.0, C));
            Assert.Equal(7, ShariLogic.RollKing(ids, false, 0.1, 0.5, C));
            Assert.Equal(9, ShariLogic.RollKing(ids, false, 0.1, 0.9999, C));
            Assert.Equal(9, ShariLogic.RollKing(ids, false, 0.1, 1.0, C));
        }

        [Fact]
        public void AimAssistSnapsOnlyWithinCone()
        {
            var from = new Vec3(0f, 0f, 0f);
            var fwd = new Vec3(0f, 0f, 1f);
            var near = new List<Vec3> { new Vec3(2f, 0f, 10f) }; // 약 11도
            Vec3 d = ShariLogic.AimAssist(from, fwd, near, C);
            Assert.True(d.X > 0.1f);
            var wide = new List<Vec3> { new Vec3(10f, 0f, 5f) }; // 약 63도
            Vec3 d2 = ShariLogic.AimAssist(from, fwd, wide, C);
            Assert.Equal(0f, d2.X, 4);
            Assert.Equal(1f, d2.Z, 4);
            var far = new List<Vec3> { new Vec3(0.5f, 0f, 40f) };
            Assert.Equal(0f, ShariLogic.AimAssist(from, fwd, far, C).X, 4);
        }
    }
}
