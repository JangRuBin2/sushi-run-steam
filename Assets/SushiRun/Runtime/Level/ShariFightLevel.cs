// Survival 맵 — "샤리싸움" (눈싸움인 줄 알았는데 전부 밥). 거대 주먹밥 꼭대기 설원(밥알 눈밭)에서 밥풀 던지기.
//   공격 키 = 몸에서 밥풀을 떼서 던지기 (6발, 다 쓰면 몸을 뭉쳐 재장전). 맞으면 체력 -20 + 뒤로 밀림.
//   체력 0(샤리 KO) 또는 간장 호수로 떨어지면 탈락. 60초 버티거나 통과 인원만 남으면 끝.
//   왕 오니기리: 8초마다 50% 확률로 누군가 한 명이 변해요 (12초) — 탄창 무한 · 맞는 범위 1.8배 · 체력 +30.
// 무대 옆면 아래쪽엔 김이 붙어 있어요 (떨어질 때 보면 "아, 주먹밥 위였구나"). 규칙은 Core/Combat/ShariLogic.
using System.Collections.Generic;
using SushiRun.Core.Combat;
using UnityEngine;

namespace SushiRun.Runtime
{
    public sealed class ShariFightLevel : PrototypeLevel
    {
        public const float ArenaRadius = 16f; // 세모 꼭짓점까지 (둥글리기 전)
        public const float CornerRadius = 4f;
        public const float ArenaDepth = 7f;
        public const float RoundSeconds = 60f;
        public const float StartHold = 2.5f; // 판 시작 직후엔 못 던져요
        private const float LakeY = -6f;

        public ShariConfig Config = new ShariConfig();

        private sealed class Info
        {
            public int Hp;
            public ShariThrower Thrower;
            public float SpawnedAt;
            public bool KnockedOut;
        }

        private readonly Dictionary<SushiCharacter, Info> _info = new Dictionary<SushiCharacter, Info>();
        private readonly List<Material> _owned = new List<Material>();
        private readonly List<Vector3> _spawns = new List<Vector3>();
        private float _roundStart;
        private float _nextRoll;
        private SushiCharacter _king;
        private float _kingUntil;
        private string _announce = "";
        private float _announceUntil;
        private GUIStyle _tag;

        public override string Title => "샤리싸움 (Survival)";

        public override bool FallEliminates => true;

        public override float RoundTimeLeft => Mathf.Max(0f, RoundSeconds - (NetClock.Now - _roundStart));

        public override bool BotAttacksPaused => ThrowsPaused;

        public bool ThrowsPaused => NetClock.Now - _roundStart < StartHold;

        public SushiCharacter King => _king;

        public bool IsKing(SushiCharacter ch) => ch != null && ch == _king;

        public float KingTimeLeft => _king != null ? Mathf.Max(0f, _kingUntil - Time.time) : 0f;

        public float NextRollIn => Mathf.Max(0f, _nextRoll - Time.time);

        public override void Build()
        {
            KillY = LakeY + 2f;
            BotEdgeJumps = false;
            WanderCenter = transform.position;
            WanderRadius = 6f;
            Transform root = transform;
            SetupLighting();
            SinkKit.BackdropBox(root, SinkKit.Backdrop("Shari/shari_backdrop", _owned), new Vector3(0f, 14f, 0f), 120f);

            Material snow = SinkKit.TexMat("Shari/rice_snow", 0.22f, Color.white, 0.35f);
            Material snowSide = SinkKit.TexMat("Shari/rice_snow", 0.35f, new Color(0.96f, 0.97f, 1f), 0.3f);
            Material nori = SinkKit.TexMat("Soy/nori_sheet", 0.15f, new Color(0.55f, 0.62f, 0.55f), 0.35f);

            // 간장 호수 (떨어지면 여기로)
            SinkKit.Part(root, "SoyLake", MeshKit.Disc(140f), new Vector3(0f, LakeY, 0f), Quaternion.identity, SinkKit.Mat(new Color(0.38f, 0.17f, 0.06f), 0.92f), false);

            // 거대 주먹밥 무대 (윗면 = 밥알 눈밭, 옆면 아래쪽 = 김)
            Mesh top, side;
            OnigiriMeshes(ArenaRadius, CornerRadius, ArenaDepth, out top, out side);
            SinkKit.Part(root, "ArenaTop", top, Vector3.zero, Quaternion.identity, snow);
            SinkKit.Part(root, "ArenaSide", side, Vector3.zero, Quaternion.identity, snowSide);
            NoriPatches(root, ArenaRadius, CornerRadius, ArenaDepth, nori);
            var colGo = new GameObject("ArenaCollider");
            colGo.transform.SetParent(root, false);
            var mc = colGo.AddComponent<MeshCollider>();
            mc.sharedMesh = side;
            mc.convex = true;

            // 밥알 눈 요새 3개 (가림막) + 밥 눈사람 3개
            for (int i = 0; i < 3; i++)
            {
                float a = 90f + i * 120f;
                Fort(root, Quaternion.Euler(0f, -a + 90f, 0f) * new Vector3(0f, 0f, 6.2f), snow);
                Snowman(root, Quaternion.Euler(0f, -a + 90f + 60f, 0f) * new Vector3(0f, 0f, 5.6f), 1f, true);
            }

            Scenery(root, snowSide, nori);

            var fallGo = new GameObject("RiceSnowfall");
            fallGo.transform.SetParent(root, false);
            fallGo.AddComponent<RiceSnowfall>();

            _spawns.Clear();
            for (int i = 0; i < 8; i++)
            {
                _spawns.Add(Quaternion.Euler(0f, i * 45f + 22.5f, 0f) * new Vector3(0f, 0.05f, 3.6f));
            }
            BotPath.Clear();
            _roundStart = NetClock.StartOrNow; // 친구와 플레이: 방장이 맵을 만든 시각 (혼자면 지금)
            _nextRoll = _roundStart + StartHold + Config.KingRollEvery;
        }

        // ── 판정·상태 ───────────────────────────────

        public bool CanBeHit(SushiCharacter ch)
        {
            Info info;
            return ch != null && !ch.IsDespawned && _info.TryGetValue(ch, out info) && Time.time - info.SpawnedAt >= Config.SpawnGrace;
        }

        public float HurtRadius(SushiCharacter ch) => ShariLogic.HurtRadius(IsKing(ch), Config);

        public Vector3 HurtCenter(SushiCharacter ch)
        {
            float s = IsKing(ch) ? ShariThrower.KingScale : 1f;
            return ch.Center + Vector3.up * (ch.Height * 0.5f * (s - 1f));
        }

        public int Hp(SushiCharacter ch)
        {
            Info info;
            return ch != null && _info.TryGetValue(ch, out info) ? info.Hp : 0;
        }

        public int MaxHp(SushiCharacter ch) => ShariLogic.MaxHp(IsKing(ch), Config);

        /// <summary>밥풀이 몸에 맞았어요: 체력 깎고 날아온 방향으로 밀어요. 0이면 샤리 KO (탈락).</summary>
        public void BallHit(SushiCharacter target, SushiCharacter thrower, Vector3 ballVelocity, Vector3 at)
        {
            Info info;
            Runner r = Find(target);
            if (r == null || r.Out || !_info.TryGetValue(target, out info) || !CanBeHit(target))
            {
                return;
            }
            info.Hp = ShariLogic.AfterHit(info.Hp, Config);
            Core.Vec3 k = ShariLogic.KnockFor(new Core.Vec3(ballVelocity.x, ballVelocity.y, ballVelocity.z), Config);
            target.Knock(new Vector3(k.X, k.Y, k.Z), Config.Stun);
            RiceGrainFx.Burst(at, 8, 2.5f, 1f);
            if (info.Hp <= 0)
            {
                info.KnockedOut = true;
                RiceGrainFx.Burst(HurtCenter(target), 40, 5f, 1.4f, 1.3f);
                Debug.Log("SHARI_KO " + target.name + " by " + (thrower != null ? thrower.name : "?"));
                Eliminate(r);
            }
        }

        protected override void Update()
        {
            base.Update();
            float now = Time.time;
            float netNow = NetClock.Now; // 판 박자는 방장 시계
            if (!MatchMode && netNow - _roundStart >= RoundSeconds)
            {
                while (netNow - _roundStart >= RoundSeconds)
                {
                    _roundStart += RoundSeconds; // 시제품: 시간만 다시 (탈락은 3초 뒤 부활). 늦게 들어와도 방장과 같은 판
                }
            }
            if (_king != null && (now >= _kingUntil || _king.IsDespawned))
            {
                EndKing();
            }
            if (now >= _nextRoll)
            {
                _nextRoll = now + Config.KingRollEvery;
                RollKing();
            }
        }

        private void RollKing()
        {
            if (NetClock.Online)
            {
                return; // 친구와 플레이: 왕 오니기리는 아직 혼자서만 (PC마다 따로 뽑히지 않게)
            }
            var ids = new List<int>();
            List<SushiCharacter> alive = InCharacters();
            for (int i = 0; i < alive.Count; i++)
            {
                if (!alive[i].IsDespawned)
                {
                    ids.Add(alive[i].Id);
                }
            }
            int id = ShariLogic.RollKing(ids, _king != null, Random.value, Random.value, Config);
            if (id < 0)
            {
                return;
            }
            for (int i = 0; i < alive.Count; i++)
            {
                if (alive[i].Id == id)
                {
                    BecomeKing(alive[i]);
                    return;
                }
            }
        }

        private void BecomeKing(SushiCharacter ch)
        {
            _king = ch;
            _kingUntil = Time.time + Config.KingSeconds;
            Info info;
            if (_info.TryGetValue(ch, out info))
            {
                info.Hp = ShariLogic.OnBecomeKing(info.Hp, Config);
            }
            RiceGrainFx.Burst(ch.Center + Vector3.up * 0.6f, 36, 4.5f, 2f, 1.2f);
            _announce = ch == Player ? "당신이 왕 오니기리!\n밥풀 무한 — 대신 크고 잘 맞아요" : ch.DisplayName + " → 왕 오니기리!";
            _announceUntil = Time.time + 2.5f;
            Debug.Log("SHARI_KING " + ch.name);
        }

        private void EndKing()
        {
            Info info;
            if (_king != null && _info.TryGetValue(_king, out info))
            {
                info.Hp = ShariLogic.OnKingEnd(info.Hp, Config);
            }
            _king = null;
        }

        protected override void OnRegistered(Runner r)
        {
            var attack = r.Ch.GetComponent<AttackAbility>();
            if (attack != null)
            {
                attack.enabled = false; // 이 맵의 공격 키 = 밥풀 던지기
            }
            var info = new Info { Hp = Config.MaxHp, SpawnedAt = Time.time };
            info.Thrower = ShariThrower.Attach(r.Ch, this, Config);
            _info[r.Ch] = info;
        }

        protected override void OnFell(Runner r)
        {
            if (r.Ch == _king)
            {
                EndKing();
            }
        }

        protected override void OnRespawned(Runner r)
        {
            Info info;
            if (_info.TryGetValue(r.Ch, out info))
            {
                info.Hp = Config.MaxHp;
                info.SpawnedAt = Time.time;
                info.KnockedOut = false;
                if (info.Thrower != null)
                {
                    info.Thrower.ResetAmmo();
                }
            }
        }

        public override Vector3 SpawnPoint(int index, out float yaw)
        {
            Vector3 p = _spawns.Count > 0 ? _spawns[index % _spawns.Count] : Vector3.up * 0.05f;
            yaw = Mathf.Atan2(-p.x, -p.z) * Mathf.Rad2Deg; // 가운데를 봐요
            return transform.TransformPoint(p);
        }

        // ── 화면 글씨 ───────────────────────────────

        public override string StatusText(SushiCharacter player)
        {
            string ammo = "";
            Info info;
            if (player != null && _info.TryGetValue(player, out info) && info.Thrower != null)
            {
                if (IsKing(player))
                {
                    ammo = "밥풀 무한 (왕)";
                }
                else if (info.Thrower.Reloading)
                {
                    ammo = string.Format("밥 뭉치는 중… {0:0}%", info.Thrower.ReloadProgress * 100f);
                }
                else
                {
                    int n = info.Thrower.Ammo.Count;
                    ammo = "밥풀 " + new string('●', n) + new string('○', Mathf.Max(0, Config.Ammo - n));
                }
            }
            string king = NetClock.Online ? "왕 오니기리: 친구와 플레이에서는 아직 없음"
                : _king != null
                ? string.Format("왕 오니기리: {0} ({1:0}초)", _king == player ? "나" : _king.DisplayName, KingTimeLeft)
                : string.Format("왕 오니기리 추첨까지 {0:0}초 ({1:0}%)", NextRollIn, Config.KingChance * 100f);
            return string.Format("{0}  ·  F/공격 = 밥풀 던지기\n남은 시간 {1:00}초 · 체력 {2}/{3} · {4}\n{5} · 남은 {6}명",
                Title, RoundTimeLeft, Hp(player), MaxHp(player), ammo, king, InCount);
        }

        public override string CenterText(SushiCharacter player)
        {
            float c = RespawnCountdown(player);
            if (c >= 0f)
            {
                Info info;
                bool ko = player != null && _info.TryGetValue(player, out info) && info.KnockedOut;
                return (ko ? "샤리 KO!" : "간장에 빠졌어요!") + "\n" + Mathf.CeilToInt(c);
            }
            if (ThrowsPaused)
            {
                return "샤리싸움!\n밥풀을 던져 밀어내요";
            }
            return Time.time < _announceUntil ? _announce : "";
        }

        /// <summary>머리 위 체력 막대 (왕은 금색 + 이름표).</summary>
        private void OnGUI()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            if (_tag == null)
            {
                _tag = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            List<SushiCharacter> list = InCharacters();
            Color old = GUI.color;
            for (int i = 0; i < list.Count; i++)
            {
                SushiCharacter ch = list[i];
                if (ch.IsDespawned)
                {
                    continue;
                }
                bool king = IsKing(ch);
                float s = king ? ShariThrower.KingScale : 1f;
                Vector3 sp = cam.WorldToScreenPoint(ch.transform.position + Vector3.up * (1.35f * s));
                if (sp.z < 0.5f || sp.z > 45f)
                {
                    continue;
                }
                float w = king ? 70f : 48f;
                float h = 7f;
                var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y, w, h);
                float f = Mathf.Clamp01(Hp(ch) / (float)Mathf.Max(1, MaxHp(ch)));
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), Texture2D.whiteTexture);
                GUI.color = king ? new Color(1f, 0.82f, 0.2f) : f > 0.4f ? new Color(0.45f, 0.9f, 0.45f) : new Color(0.95f, 0.35f, 0.3f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width * f, r.height), Texture2D.whiteTexture);
                if (king)
                {
                    GUI.color = new Color(1f, 0.85f, 0.25f);
                    GUI.Label(new Rect(sp.x - 60f, r.y - 20f, 120f, 18f), "왕 오니기리", _tag);
                }
            }
            GUI.color = old;
        }

        // ── 무대·장식 ───────────────────────────────

        /// <summary>둥근 세모(주먹밥) 윗면·옆면 메시. 꼭짓점 하나가 +Z. 옆면은 위가 살짝 부풀어 둥그스름.</summary>
        public static void OnigiriMeshes(float radius, float corner, float depth, out Mesh top, out Mesh side)
        {
            List<Vector3> ring = OnigiriOutline(radius, corner, 14);
            int n = ring.Count;

            var tv = new List<Vector3> { Vector3.zero };
            var tuv = new List<Vector2> { Vector2.zero };
            var tt = new List<int>();
            for (int i = 0; i < n; i++)
            {
                tv.Add(ring[i]);
                tuv.Add(new Vector2(ring[i].x, ring[i].z));
            }
            for (int i = 0; i < n; i++)
            {
                tt.Add(0);
                tt.Add(1 + (i + 1) % n);
                tt.Add(1 + i);
            }
            top = new Mesh { name = "OnigiriTop" };
            top.SetVertices(tv);
            top.SetUVs(0, tuv);
            top.SetTriangles(tt, 0);
            top.RecalculateNormals();
            top.RecalculateBounds();

            // 옆면: 고리 높이별 크기 (위 가장자리 둥글게, 가운데 볼록, 아래 살짝 좁게)
            float[] ys = { 0f, -0.35f, -1.2f, -depth * 0.55f, -depth };
            float[] sc = { 1f, 1.025f, 1.05f, 1.04f, 0.97f };
            var sv = new List<Vector3>();
            var suv = new List<Vector2>();
            var st = new List<int>();
            float per = 0f;
            for (int k = 0; k < ys.Length; k++)
            {
                per = 0f;
                for (int i = 0; i <= n; i++)
                {
                    Vector3 p = ring[i % n];
                    if (i > 0)
                    {
                        per += (ring[i % n] - ring[i - 1]).magnitude;
                    }
                    sv.Add(new Vector3(p.x * sc[k], ys[k], p.z * sc[k]));
                    suv.Add(new Vector2(per, ys[k]));
                }
            }
            int row = n + 1;
            for (int k = 0; k < ys.Length - 1; k++)
            {
                for (int i = 0; i < n; i++)
                {
                    int a0 = k * row + i, a1 = a0 + 1, b0 = a0 + row, b1 = b0 + 1;
                    st.Add(a0);
                    st.Add(a1);
                    st.Add(b1);
                    st.Add(a0);
                    st.Add(b1);
                    st.Add(b0);
                }
            }
            // 콜라이더용으로도 쓰니 윗면을 닫아요 (보이는 건 위 OnigiriTop)
            int c = sv.Count;
            sv.Add(new Vector3(0f, 0f, 0f));
            suv.Add(Vector2.zero);
            for (int i = 0; i < n; i++)
            {
                st.Add(c);
                st.Add(i + 1);
                st.Add(i);
            }
            side = new Mesh { name = "OnigiriSide" };
            side.SetVertices(sv);
            side.SetUVs(0, suv);
            side.SetTriangles(st, 0);
            side.RecalculateNormals();
            side.RecalculateBounds();
        }

        /// <summary>둥근 세모 테두리 (위에서 봐서 반시계). 꼭짓점 하나가 +Z.</summary>
        public static List<Vector3> OnigiriOutline(float radius, float corner, int arcSeg)
        {
            var pts = new List<Vector3>();
            float d = radius - corner * 2f; // 꼭짓점 둥글리기 원의 중심 거리 (정삼각형: r / sin30)
            for (int k = 0; k < 3; k++)
            {
                float a = (90f + k * 120f) * Mathf.Deg2Rad;
                Vector3 cc = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                for (int s = 0; s <= arcSeg; s++)
                {
                    float t = a + Mathf.Lerp(-60f, 60f, s / (float)arcSeg) * Mathf.Deg2Rad;
                    pts.Add(cc + new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * corner);
                }
            }
            return pts;
        }

        /// <summary>세 옆면 아래쪽에 김 한 장씩 (주먹밥처럼).</summary>
        public static void NoriPatches(Transform root, float radius, float corner, float depth, Material nori, Vector3 offset = default(Vector3), float scale = 1f)
        {
            float d = radius - corner * 2f;
            for (int k = 0; k < 3; k++)
            {
                float a0 = (90f + k * 120f) * Mathf.Deg2Rad;
                float a1 = (90f + (k + 1) * 120f) * Mathf.Deg2Rad;
                float mid = (a0 + a1) * 0.5f;
                // 변의 바깥 방향 = 두 꼭짓점 사이 가운데 방향, 변까지 거리 = d·cos60 + corner
                Vector3 outDir = new Vector3(Mathf.Cos(mid), 0f, Mathf.Sin(mid));
                float edge = d * 0.5f + corner;
                float len = d * Mathf.Sqrt(3f) * 0.75f;
                float h = depth * 0.62f;
                Vector3 c = outDir * (edge * 1.055f + 0.04f) + Vector3.down * (depth - h * 0.5f - 0.15f);
                Quaternion q = Quaternion.LookRotation(outDir);
                SinkKit.Part(root, "Nori", MeshKit.RoundedBox(new Vector3(len, h, 0.12f), 0.05f), offset + c * scale, q, nori).transform.localScale = Vector3.one * scale;
            }
        }

        /// <summary>밥알 눈 벽돌 요새 (휘어진 낮은 벽 — 밥풀을 막아요).</summary>
        private static void Fort(Transform root, Vector3 at, Material snow)
        {
            Quaternion face = Quaternion.LookRotation(-new Vector3(at.x, 0f, at.z).normalized);
            for (int i = -2; i <= 2; i++)
            {
                Quaternion q = face * Quaternion.Euler(0f, i * 14f, 0f);
                Vector3 p = at + q * new Vector3(0f, 0f, 4f) - face * new Vector3(0f, 0f, 4f);
                var size = new Vector3(1.05f, 1.1f, 0.7f);
                SinkKit.Part(root, "FortBrick", MeshKit.RoundedBox(size, 0.28f), p + Vector3.up * 0.55f, q, snow).AddComponent<BoxCollider>().size = size;
                ProtoMaterials.VisualPart(root, "FortCap", PrimitiveType.Sphere, p + Vector3.up * 1.12f, new Vector3(1.1f, 0.35f, 0.8f), q, snow);
            }
        }

        /// <summary>밥 눈사람: 주먹밥 두 개 + 깨 눈 + 우메보시 코 + 김 목도리.</summary>
        private static void Snowman(Transform root, Vector3 at, float s, bool collider)
        {
            Material rice = SinkKit.TexMat("Shari/rice_snow", 1.2f, Color.white, 0.35f);
            Material sesame = SinkKit.Mat(new Color(0.08f, 0.07f, 0.06f), 0.6f);
            Material plum = SinkKit.Mat(new Color(0.85f, 0.18f, 0.22f), 0.75f);
            Material nori = SinkKit.Mat(new Color(0.10f, 0.16f, 0.11f), 0.4f);
            var go = new GameObject("RiceSnowman");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.LookRotation(-new Vector3(at.x, 0f, at.z).normalized);
            go.transform.localScale = Vector3.one * s;
            Transform t = go.transform;
            ProtoMaterials.VisualPart(t, "Bottom", PrimitiveType.Sphere, new Vector3(0f, 0.6f, 0f), Vector3.one * 1.3f, Quaternion.identity, rice);
            ProtoMaterials.VisualPart(t, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.5f, 0f), Vector3.one * 0.9f, Quaternion.identity, rice);
            SinkKit.Part(t, "Scarf", MeshKit.RoundedBox(new Vector3(0.95f, 0.18f, 0.95f), 0.09f), new Vector3(0f, 1.13f, 0f), Quaternion.identity, nori);
            for (int side = -1; side <= 1; side += 2)
            {
                ProtoMaterials.VisualPart(t, "SesameEye", PrimitiveType.Sphere, new Vector3(0.16f * side, 1.62f, 0.4f), new Vector3(0.07f, 0.11f, 0.05f), Quaternion.Euler(0f, 0f, 15f * side), sesame, false);
            }
            ProtoMaterials.VisualPart(t, "PlumNose", PrimitiveType.Sphere, new Vector3(0f, 1.48f, 0.46f), Vector3.one * 0.16f, Quaternion.identity, plum, false);
            if (collider)
            {
                var cap = go.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 1f, 0f);
                cap.radius = 0.6f;
                cap.height = 2f;
            }
        }

        /// <summary>멀리 보이는 주먹밥 산들 (김 붙음) + 간장 호수 위 밥 눈사람.</summary>
        private static void Scenery(Transform root, Material snowSide, Material nori)
        {
            Mesh top, side;
            OnigiriMeshes(10f, 3f, 14f, out top, out side);
            Material topMat = SinkKit.TexMat("Shari/rice_snow", 0.3f, Color.white, 0.35f);
            Material bodyMat = SinkKit.TexMat("Shari/rice_snow", 0.3f, Color.white, 0.3f);
            var rnd = new System.Random(11);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + (float)rnd.NextDouble() * 15f;
                float dist = 52f + (float)rnd.NextDouble() * 22f;
                float s = 1.2f + (float)rnd.NextDouble() * 1.4f;
                Vector3 p = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, dist);
                var go = new GameObject("OnigiriMountain");
                go.transform.SetParent(root, false);
                // 세운 주먹밥: 꼭짓점이 위로 (윗면이 앞을 봄)
                // 아래 변(가운데에서 5 m)이 호수에 살짝 잠기게
                go.transform.localPosition = p + Vector3.up * (LakeY + 5f * s - 0.6f);
                go.transform.localRotation = Quaternion.LookRotation(Vector3.up, -p.normalized); // 꼭짓점(+Z) 위로, 윗면(+Y) 무대 쪽으로
                go.transform.localScale = Vector3.one * s;
                SinkKit.Part(go.transform, "Face", top, Vector3.zero, Quaternion.identity, topMat, false);
                SinkKit.Part(go.transform, "Body", side, Vector3.zero, Quaternion.identity, bodyMat, false);
                SinkKit.Part(go.transform, "Nori", MeshKit.RoundedBox(new Vector3(6.4f, 0.2f, 3.4f), 0.08f), new Vector3(0f, 0.08f, -3.2f), Quaternion.identity, nori, false);
            }
        }

        private static void SetupLighting()
        {
            Light sun = RenderSettings.sun;
            if (sun != null)
            {
                sun.color = new Color(0.97f, 0.98f, 1f);
                sun.intensity = 1.25f;
                sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.82f, 0.88f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.78f, 0.88f);
            RenderSettings.ambientGroundColor = new Color(0.50f, 0.52f, 0.58f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.84f, 0.90f, 0.98f);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 230f;
        }

        private void OnDestroy()
        {
            GreyboxKit.SetupLighting(RenderSettings.sun);
            for (int i = 0; i < _owned.Count; i++)
            {
                if (_owned[i] != null)
                {
                    Destroy(_owned[i]);
                }
            }
            _owned.Clear();
        }
    }
}
