// 레이스 맵 공용 도구 (2차 레이스 맵): 발판·체크포인트·결승문, 원판(고정·회전·출렁), 미는 덩어리, 구르는 공,
// 휘두르는 막대, 튀는 발판, 맵을 담는 쟁반(국물), 조명. 재질·메시는 SinkKit/MeshKit을 그대로 써요.
using UnityEngine;
using UnityEngine.Rendering;

namespace SushiRun.Runtime
{
    public static class CourseKit
    {
        /// <summary>둥근 발판 (윗면 = topCenter) + 상자 콜라이더.</summary>
        public static GameObject Pad(Transform root, string name, Vector3 topCenter, Vector2 sizeXZ, Material mat, float thick = 0.8f)
        {
            float radius = Mathf.Min(0.3f, Mathf.Min(thick, Mathf.Min(sizeXZ.x, sizeXZ.y)) * 0.4f);
            return SinkKit.Slab(root, name, topCenter, new Vector3(sizeXZ.x, thick, sizeXZ.y), radius, mat);
        }

        /// <summary>벽 (바닥 = floorCenter, 콜라이더 있음).</summary>
        public static GameObject Wall(Transform root, string name, Vector3 floorCenter, Vector3 size, Material mat)
        {
            float radius = Mathf.Min(0.3f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.4f);
            return SinkKit.Slab(root, name, floorCenter + Vector3.up * size.y, size, radius, mat);
        }

        /// <summary>체크포인트 발판 + 초록 띠·깃대 + 부활 지점.</summary>
        public static void Checkpoint(PrototypeLevel level, Transform root, int index, Vector3 topCenter, Vector2 sizeXZ, Material padMat, Material poleMat)
        {
            Pad(root, "Checkpoint" + index + "Pad", topCenter, sizeXZ, padMat);
            float entryZ = topCenter.z - sizeXZ.y * 0.5f + 0.5f;
            GreyboxKit.Box(root, "CheckpointStripe", new Vector3(topCenter.x, topCenter.y + 0.005f, entryZ), new Vector3(sizeXZ.x - 0.4f, 0.01f, 0.6f), GreyboxKit.CheckpointColor, 0.4f, false);
            Material flag = SinkKit.Mat(GreyboxKit.CheckpointColor, 0.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 pole = new Vector3(topCenter.x + s * (sizeXZ.x * 0.5f - 0.4f), topCenter.y, entryZ);
                SinkKit.Part(root, "Pole", MeshKit.RoundedBox(new Vector3(0.14f, 2.2f, 0.14f), 0.06f), pole + Vector3.up * 1.1f, Quaternion.identity, poleMat);
                SinkKit.Part(root, "Flag", MeshKit.RoundedBox(new Vector3(0.6f, 0.4f, 0.05f), 0.02f), pole + new Vector3(-s * 0.35f, 1.9f, 0f), Quaternion.identity, flag);
            }
            Vector3 respawn = new Vector3(topCenter.x, topCenter.y + 0.05f, topCenter.z);
            GreyboxKit.MakeCheckpoint(level, root, index, topCenter + Vector3.up * 1.5f, new Vector3(sizeXZ.x, 3f, sizeXZ.y), respawn, 0f);
        }

        /// <summary>결승 발판(12 × 10) + 문 + 결승선·트리거. padTop = 발판 윗면 가운데.</summary>
        public static void Finish(PrototypeLevel level, Transform root, Vector3 padTop, float finishZ, Material padMat, Material gateMat)
        {
            Pad(root, "FinishPad", padTop, new Vector2(12f, 10f), padMat);
            for (int s = -1; s <= 1; s += 2)
            {
                SinkKit.Part(root, "GatePillar", MeshKit.RoundedBox(new Vector3(0.6f, 4.8f, 0.6f), 0.2f), new Vector3(s * 5.3f, padTop.y + 2.4f, finishZ), Quaternion.identity, gateMat);
            }
            SinkKit.Part(root, "GateBeam", MeshKit.RoundedBox(new Vector3(12.2f, 0.6f, 0.8f), 0.2f), new Vector3(0f, padTop.y + 4.9f, finishZ), Quaternion.identity, gateMat);
            SinkKit.Part(root, "GateBeamTop", MeshKit.RoundedBox(new Vector3(13.2f, 0.35f, 1.1f), 0.14f), new Vector3(0f, padTop.y + 5.4f, finishZ), Quaternion.identity, gateMat);
            // 바둑판 무늬 결승 띠 (장식)
            Material white = SinkKit.Mat(new Color(0.97f, 0.97f, 0.95f), 0.4f);
            Material black = SinkKit.Mat(new Color(0.12f, 0.12f, 0.13f), 0.4f);
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 20; i++)
                {
                    ProtoMaterials.VisualPart(root, "Checker", PrimitiveType.Cube, new Vector3(-4.75f + i * 0.5f, padTop.y + 4.35f - row * 0.5f, finishZ),
                        new Vector3(0.5f, 0.5f, 0.06f), Quaternion.identity, (i + row) % 2 == 0 ? white : black, false);
                }
            }
            GreyboxKit.Box(root, "FinishLine", new Vector3(0f, padTop.y + 0.005f, finishZ), new Vector3(10f, 0.01f, 0.5f), GreyboxKit.FinishColor, 0.4f, false);
            GameObject trigger = GreyboxKit.Trigger(root, "FinishTrigger", new Vector3(0f, padTop.y + 1.5f, finishZ), new Vector3(10f, 3f, 1f));
            trigger.AddComponent<FinishLine>().Level = level;
        }

        private static void DiscParts(Transform t, float r, float thick, Material mat, Material topMat = null)
        {
            if (topMat != null)
            {
                SinkKit.Part(t, "Top", MeshKit.Disc(r * 0.93f), new Vector3(0f, 0.004f, 0f), Quaternion.identity, topMat, false);
            }
            Vector2[] profile =
            {
                new Vector2(0f, 0f), new Vector2(r * 0.92f, 0f), new Vector2(r, -0.1f), new Vector2(r, -thick + 0.1f),
                new Vector2(r * 0.92f, -thick), new Vector2(0f, -thick),
            };
            SinkKit.Part(t, "Disc", MeshKit.Lathe(profile, 48), Vector3.zero, Quaternion.identity, mat);
            SinkKit.CylinderCollider(t, 0f, r, thick);
        }

        /// <summary>가만히 있는 원판 (윗면 = topCenter).</summary>
        public static Transform Disc(Transform root, string name, Vector3 topCenter, float radius, float thick, Material mat, Material topMat = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = topCenter;
            DiscParts(go.transform, radius, thick, mat, topMat);
            return go.transform;
        }

        /// <summary>도는 원판.</summary>
        public static Transform SpinDisc(Transform root, string name, Vector3 topCenter, float radius, float thick, float speedDeg, Material mat, Material stripeMat, Material topMat = null)
        {
            Rotator pivot = GreyboxKit.MakeRotator(root, name, topCenter, speedDeg);
            DiscParts(pivot.transform, radius, thick, mat, topMat);
            for (int i = 0; i < 4; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 90f, 0f);
                ProtoMaterials.VisualPart(pivot.transform, "Stripe", PrimitiveType.Cube, q * new Vector3(0f, 0.006f, radius * 0.5f),
                    new Vector3(0.3f, 0.01f, radius * 0.7f), q, stripeMat, false);
            }
            return pivot.transform;
        }

        /// <summary>위아래로 출렁이는(가라앉았다 떠오르는) 원판. topCenter = 가운데 높이.</summary>
        public static Transform BobDisc(Transform root, string name, Vector3 topCenter, float radius, float thick, float amplitude, float period, float phase, Material mat, Material topMat = null)
        {
            Transform t = Disc(root, name, topCenter, radius, thick, mat, topMat);
            AddBob(t.gameObject, Vector3.up, amplitude, period, phase);
            return t;
        }

        /// <summary>위아래로 출렁이는 둥근 상자 (윗면 = topCenter).</summary>
        public static Transform BobBox(Transform root, string name, Vector3 topCenter, Vector3 size, float amplitude, float period, float phase, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = topCenter + Vector3.down * (size.y * 0.5f);
            SinkKit.Part(go.transform, "Body", MeshKit.RoundedBox(size, Mathf.Min(0.35f, size.y * 0.4f)), Vector3.zero, Quaternion.identity, mat);
            go.AddComponent<BoxCollider>().size = size;
            AddBob(go, Vector3.up, amplitude, period, phase);
            return go.transform;
        }

        /// <summary>좌우로 흔들리는 길 (다리). 윗면 = topCenter.</summary>
        public static Transform SwayPad(Transform root, string name, Vector3 topCenter, Vector3 size, float amplitude, float period, float phase, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = topCenter + Vector3.down * (size.y * 0.5f);
            SinkKit.Part(go.transform, "Body", MeshKit.RoundedBox(size, Mathf.Min(0.2f, size.y * 0.4f)), Vector3.zero, Quaternion.identity, mat);
            go.AddComponent<BoxCollider>().size = size;
            AddBob(go, Vector3.right, amplitude, period, phase);
            return go.transform;
        }

        private static void AddBob(GameObject go, Vector3 axis, float amplitude, float period, float phase)
        {
            var mover = go.AddComponent<SineMover>(); // 자리를 잡은 뒤에 붙여요
            mover.Axis = axis;
            mover.Amplitude = amplitude;
            mover.Period = period;
            mover.Phase = phase;
        }

        private static void AddKnock(Transform parent, Vector3 size, Vector3 center, bool low, float horizontal, float up, float stun)
        {
            var push = new GameObject("Push");
            push.transform.SetParent(parent, false);
            var box = push.AddComponent<BoxCollider>();
            box.size = size;
            box.center = center;
            box.enabled = false; // 크기만 씀 (KnockHazard가 OverlapBox로 직접 찾아요)
            var hazard = push.AddComponent<KnockHazard>();
            hazard.Box = box;
            hazard.Low = low;
            hazard.KnockHorizontal = horizontal;
            hazard.KnockUp = up;
            hazard.Stun = stun;
            hazard.RepeatDelay = 1f;
        }

        /// <summary>좌우로 왔다 갔다 하며 옆에 닿은 캐릭터를 밀어내는 덩어리 (바닥 = floorCenter). 위에 타면 실려 가요.</summary>
        public static Transform Pusher(Transform root, string name, Vector3 floorCenter, Vector3 size, float amplitude, float period, float phase, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = floorCenter + Vector3.up * (size.y * 0.5f);
            SinkKit.Part(go.transform, "Body", MeshKit.RoundedBox(size, Mathf.Min(0.3f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.4f)), Vector3.zero, Quaternion.identity, mat);
            go.AddComponent<BoxCollider>().size = size;
            AddKnock(go.transform, new Vector3(size.x + 0.2f, size.y - 0.4f, size.z + 0.2f), new Vector3(0f, -0.15f, 0f), false, 7f, 3f, 0.6f);
            AddBob(go, Vector3.right, amplitude, period, phase);
            return go.transform;
        }

        private static GameObject Ball(Transform root, string name, Vector3 floorPoint, float radius, Material mat, out Transform visual)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = floorPoint + Vector3.up * radius;
            visual = ProtoMaterials.VisualPart(go.transform, "Ball", PrimitiveType.Sphere, Vector3.zero, Vector3.one * (radius * 2f), Quaternion.identity, mat).transform;
            go.AddComponent<SphereCollider>().radius = radius;
            AddKnock(go.transform, new Vector3(radius * 1.7f, radius * 1.7f, radius * 1.7f), Vector3.zero, false, 8f, 4f, 0.8f);
            return go;
        }

        /// <summary>한 방향으로 굴러오는 공 (floorFrom에서 travel만큼 굴러가고 처음으로).</summary>
        public static Transform RollerLoop(Transform root, string name, Vector3 floorFrom, Vector3 travel, float radius, float period, float phase, Material mat)
        {
            Transform visual;
            GameObject go = Ball(root, name, floorFrom, radius, mat, out visual);
            var mover = go.AddComponent<LoopMover>();
            mover.Travel = travel;
            mover.Period = period;
            mover.Phase = phase;
            mover.Roll = visual;
            mover.Radius = radius;
            return go.transform;
        }

        /// <summary>좌우로 왔다 갔다 구르는 공 (floorCenter 가운데).</summary>
        public static Transform RollerSine(Transform root, string name, Vector3 floorCenter, float radius, float amplitude, float period, float phase, Material mat)
        {
            Transform visual;
            GameObject go = Ball(root, name, floorCenter, radius, mat, out visual);
            AddBob(go, Vector3.right, amplitude, period, phase);
            return go.transform;
        }

        /// <summary>휘두르는 막대 (가운데 기둥 + 무릎 높이 막대 = 점프로 넘기).</summary>
        public static Rotator Sweeper(Transform root, string name, Vector3 floorPivot, float length, float speedDeg, Material postMat, Material barMat)
        {
            const float barHeight = 0.45f;
            Rotator pivot = GreyboxKit.MakeRotator(root, name, floorPivot, speedDeg);
            Transform p = pivot.transform;
            Vector2[] post =
            {
                new Vector2(0f, barHeight + 0.42f), new Vector2(0.38f, barHeight + 0.40f), new Vector2(0.5f, barHeight + 0.25f),
                new Vector2(0.5f, 0.1f), new Vector2(0.62f, 0f), new Vector2(0f, 0f),
            };
            SinkKit.Part(p, "Post", MeshKit.Lathe(post, 32), Vector3.zero, Quaternion.identity, postMat);
            var bar = new GameObject("Bar");
            bar.transform.SetParent(p, false);
            bar.transform.localPosition = new Vector3(0f, barHeight, 0f);
            var box = bar.AddComponent<BoxCollider>();
            box.size = new Vector3(0.32f, 0.3f, length);
            var hazard = bar.AddComponent<KnockHazard>();
            hazard.Box = box;
            hazard.Low = true;
            SinkKit.Part(bar.transform, "Stick", MeshKit.RoundedBox(new Vector3(0.3f, 0.26f, length), 0.11f), Vector3.zero, Quaternion.identity, barMat);
            return pivot;
        }

        /// <summary>가만히 있는 낮은 턱 (점프로 넘기). 바닥 = floorCenter, 길 폭 = width.</summary>
        public static GameObject LowBar(Transform root, string name, Vector3 floorCenter, float width, Material mat)
        {
            return SinkKit.Slab(root, name, floorCenter + Vector3.up * 0.5f, new Vector3(width, 0.5f, 0.5f), 0.2f, mat);
        }

        /// <summary>튀는 발판 (윗면 = topCenter).</summary>
        public static GameObject Bounce(Transform root, string name, Vector3 topCenter, Vector2 sizeXZ, float speed, Material mat, Material accentMat)
        {
            GameObject pad = SinkKit.Slab(root, name, topCenter, new Vector3(sizeXZ.x, 1f, sizeXZ.y), 0.4f, mat);
            SinkKit.Part(pad.transform, "Cushion", MeshKit.RoundedBox(new Vector3(sizeXZ.x - 0.8f, 0.3f, sizeXZ.y - 0.8f), 0.12f), new Vector3(0f, 0.42f, 0f), Quaternion.identity, accentMat, false);
            var trig = new GameObject("BounceTrigger");
            trig.transform.SetParent(pad.transform, false);
            trig.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            var box = trig.AddComponent<BoxCollider>();
            box.size = new Vector3(sizeXZ.x - 0.3f, 0.5f, sizeXZ.y - 0.3f);
            box.isTrigger = true;
            trig.AddComponent<BouncePad>().Speed = speed;
            return pad;
        }

        /// <summary>코스를 담는 쟁반: 바닥·네 벽 + 양옆 탁자 + (있으면) 국물. 코스는 z zFrom → zTo.</summary>
        public static void Tray(Transform parent, float zFrom, float zTo, float halfW, float floorY, float rimY, Material wall, Material floor, Material table, Material liquid, float liquidY, Material rim = null)
        {
            var root = new GameObject("Tray").transform;
            root.SetParent(parent, false);
            float zMid = (zFrom + zTo) * 0.5f;
            float zLen = zTo - zFrom;
            float h = rimY - floorY;
            float yMid = (rimY + floorY) * 0.5f;
            SinkKit.Part(root, "Floor", MeshKit.RoundedBox(new Vector3(halfW * 2f + 2f, 1f, zLen), 0.4f), new Vector3(0f, floorY - 0.5f, zMid), Quaternion.identity, floor);
            for (int s = -1; s <= 1; s += 2)
            {
                SinkKit.Part(root, "Wall", MeshKit.RoundedBox(new Vector3(1.2f, h, zLen), 0.5f), new Vector3(s * (halfW + 0.6f), yMid, zMid), Quaternion.identity, wall);
                SinkKit.Part(root, "Table", MeshKit.RoundedBox(new Vector3(140f, 1.2f, zLen + 80f), 0.5f), new Vector3(s * (halfW + 71f), rimY - 0.6f, zMid), Quaternion.identity, table);
            }
            SinkKit.Part(root, "WallFront", MeshKit.RoundedBox(new Vector3(halfW * 2f + 2.4f, h, 1.2f), 0.5f), new Vector3(0f, yMid, zFrom), Quaternion.identity, wall);
            SinkKit.Part(root, "WallBack", MeshKit.RoundedBox(new Vector3(halfW * 2f + 2.4f, h, 1.2f), 0.5f), new Vector3(0f, yMid, zTo), Quaternion.identity, wall);
            SinkKit.Part(root, "TableFront", MeshKit.RoundedBox(new Vector3(halfW * 2f + 2.4f, 1.2f, 40f), 0.5f), new Vector3(0f, rimY - 0.6f, zFrom - 20.6f), Quaternion.identity, table);
            SinkKit.Part(root, "TableBack", MeshKit.RoundedBox(new Vector3(halfW * 2f + 2.4f, 1.2f, 40f), 0.5f), new Vector3(0f, rimY - 0.6f, zTo + 20.6f), Quaternion.identity, table);
            if (rim != null)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    SinkKit.Part(root, "Rim", MeshKit.RoundedBox(new Vector3(1.6f, 0.3f, zLen + 1.6f), 0.14f), new Vector3(s * (halfW + 0.6f), rimY + 0.1f, zMid), Quaternion.identity, rim, false);
                }
                SinkKit.Part(root, "RimFront", MeshKit.RoundedBox(new Vector3(halfW * 2f + 2.8f, 0.3f, 1.6f), 0.14f), new Vector3(0f, rimY + 0.1f, zFrom), Quaternion.identity, rim, false);
                SinkKit.Part(root, "RimBack", MeshKit.RoundedBox(new Vector3(halfW * 2f + 2.8f, 0.3f, 1.6f), 0.14f), new Vector3(0f, rimY + 0.1f, zTo), Quaternion.identity, rim, false);
            }
            if (liquid != null)
            {
                SinkKit.Part(root, "Liquid", MeshKit.RoundedBox(new Vector3(halfW * 2f, 0.1f, zLen - 1.2f), 0.04f), new Vector3(0f, liquidY - 0.05f, zMid), Quaternion.identity, liquid, false);
            }
        }

        /// <summary>맵 조명 (해 색·세기·방향, 환경광 3색, 안개). 원래대로는 GreyboxKit.SetupLighting.</summary>
        public static void Lighting(Color sunColor, float intensity, Vector3 sunEuler, Color sky, Color equator, Color ground, Color fog, float fogStart, float fogEnd)
        {
            Light sun = RenderSettings.sun;
            if (sun != null)
            {
                sun.color = sunColor;
                sun.intensity = intensity;
                sun.transform.rotation = Quaternion.Euler(sunEuler);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }
    }
}
