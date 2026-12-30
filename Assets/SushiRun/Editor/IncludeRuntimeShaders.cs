// 빌드 전에: 코드에서 Shader.Find로만 찾는 셰이더를 "항상 포함"에 넣어요.
// 어떤 에셋도 안 쓰는 셰이더는 빌드에서 빠져서, 빌드에서만 맵이 만들어지다 멈췄어요 (배경 그림 재질이 null 셰이더).
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace SushiRun.Editor
{
    public sealed class IncludeRuntimeShaders : IPreprocessBuildWithReport
    {
        /// <summary>Runtime 코드가 Shader.Find로 찾는데 어떤 에셋도 안 쓰는 셰이더 (ProtoMaterials.UnlitTexture).
        /// Lit은 URP 기본 재질이 쓰고 있어서 빌드에 들어가요 — 변형이 아주 많아 여기 넣지 않아요.</summary>
        public static readonly string[] Names =
        {
            "Universal Render Pipeline/Unlit",
        };

        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            Ensure();
        }

        [MenuItem("SushiRun/Build/Include Runtime Shaders")]
        public static void Ensure()
        {
            Object gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            if (gs == null)
            {
                gs = GraphicsSettings.GetGraphicsSettings();
            }
            var so = new SerializedObject(gs);
            SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");
            var have = new HashSet<Shader>();
            for (int i = 0; i < list.arraySize; i++)
            {
                var sh = list.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (sh != null)
                {
                    have.Add(sh);
                }
            }
            bool changed = false;
            foreach (string name in Names)
            {
                Shader sh = Shader.Find(name);
                if (sh == null)
                {
                    Debug.LogWarning("[SushiRun] 셰이더를 못 찾았어요: " + name);
                    continue;
                }
                if (have.Contains(sh))
                {
                    continue;
                }
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sh;
                changed = true;
                Debug.Log("[SushiRun] 항상 포함 셰이더에 추가: " + name);
            }
            if (changed)
            {
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }
        }
    }
}
