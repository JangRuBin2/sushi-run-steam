using System.Collections.Generic;
using System.Linq;
using SushiRun.Core.Combat;
using Xunit;

namespace SushiRun.Core.Tests
{
    public class SkillLogicTests
    {
        private static AttackCandidate C(int id, float x, float z, bool alive = true, bool down = false, bool immune = false) =>
            new AttackCandidate { Id = id, Position = new Vec3(x, 0, z), Alive = alive, Down = down, Immune = immune };

        [Fact]
        public void NormalModeGivesNoSkill()
        {
            var ids = new List<int> { 1, 2, 3, 4 };
            var a = SkillLogic.Assign(ids, MatchMode.Normal, 7);
            Assert.All(ids, id => Assert.Equal(SkillKind.None, a[id]));
        }

        [Fact]
        public void SkillModeGivesEveryoneAPoolSkillDeterministically()
        {
            var ids = Enumerable.Range(1, 40).ToList();
            var a = SkillLogic.Assign(ids, MatchMode.Skill, 123);
            var b = SkillLogic.Assign(ids, MatchMode.Skill, 123);
            Assert.All(ids, id => Assert.Contains(a[id], SkillLogic.Pool));
            Assert.Equal(a, b); // 같은 seed → 같은 답
            Assert.Contains(SkillKind.Missile, a.Values); // 40명이면 두 종류 모두 나와요
            Assert.Contains(SkillKind.SoyBreath, a.Values);
        }

        [Fact]
        public void MissileHitsFirstValidTargetAlongPath()
        {
            var list = new List<AttackCandidate>
            {
                C(1, 0, 0.5f),             // 쏜 사람
                C(2, 0.3f, 6),             // 경로 위, 더 멀리
                C(3, -0.5f, 3),            // 경로 위, 더 가까이
                C(4, 0, 2, down: true),    // 넘어짐 → 무시
                C(5, 2, 1),                // 경로 밖
                C(6, 0, 1, immune: true),  // 면역 → 무시
            };
            int hit = SkillLogic.MissileHit(1, Vec3.Zero, new Vec3(0, 0, 8), list, 0.7f);
            Assert.Equal(3, hit);
        }

        [Fact]
        public void MissileMissReturnsMinusOne()
        {
            var list = new List<AttackCandidate> { C(2, 0, 10), C(3, 1.5f, 2) };
            Assert.Equal(-1, SkillLogic.MissileHit(1, Vec3.Zero, new Vec3(0, 0, 5), list, 0.7f));
        }

        [Fact]
        public void BreathConeChecksRangeAngleAndHeight()
        {
            var look = new Vec3(0, 0, 1);
            Assert.True(SkillLogic.InBreath(Vec3.Zero, look, new Vec3(0, 0, 4), 5.5f, 35f));
            Assert.True(SkillLogic.InBreath(Vec3.Zero, look, new Vec3(2, 0, 4), 5.5f, 35f));   // 약 26.6°
            Assert.False(SkillLogic.InBreath(Vec3.Zero, look, new Vec3(4, 0, 4), 5.5f, 35f));  // 45°
            Assert.False(SkillLogic.InBreath(Vec3.Zero, look, new Vec3(0, 0, 6), 5.5f, 35f));  // 너무 멀어요
            Assert.False(SkillLogic.InBreath(Vec3.Zero, look, new Vec3(0, 0, -2), 5.5f, 35f)); // 뒤
            Assert.False(SkillLogic.InBreath(Vec3.Zero, look, new Vec3(0, 3, 2), 5.5f, 35f));  // 높이 차
        }

        [Fact]
        public void KnockAlongFollowsDirection()
        {
            var v = SkillLogic.KnockAlong(new Vec3(3, 9, 4), 10f, 4f);
            Assert.Equal(6f, v.X, 3);
            Assert.Equal(4f, v.Y, 3);
            Assert.Equal(8f, v.Z, 3);
        }

        [Fact]
        public void CooldownPerSkill()
        {
            var cfg = SkillConfig.Default;
            Assert.Equal(cfg.MissileCooldown, cfg.CooldownOf(SkillKind.Missile));
            Assert.Equal(cfg.BreathCooldown, cfg.CooldownOf(SkillKind.SoyBreath));
            Assert.Equal(0f, cfg.CooldownOf(SkillKind.None));
        }
    }
}
