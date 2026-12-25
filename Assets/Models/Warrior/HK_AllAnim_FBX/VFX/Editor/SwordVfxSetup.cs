#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using LastCitadel.VFX;

namespace LastCitadel.VFX.Editor
{
    internal static class SwordVfxSetup
    {
        private const string Root = "Assets/LastCitadel/VFX";
        [MenuItem("Tools/Last Citadel/VFX/Rebuild Materials and Prefabs")]
        private static void Build()
        {
            Shader shader = Shader.Find("LastCitadel/VFX/SoftAdditive");
            if (shader == null) { Debug.LogError("Shader not imported."); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SwordGlow.mat");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat,Root+"/Materials/SwordGlow.mat");
            }
            else mat.shader=shader;
            mat.SetFloat("_Intensity",1.65f);
            mat.SetFloat("_EdgePower",1.5f);
            EditorUtility.SetDirty(mat);
            Make("SwordWhirlwind",0,2.133333f,0f,mat);
            Make("SwordWave",1,.78f,5.2f,mat);
            AssetDatabase.SaveAssets();
            Debug.Log("Last Citadel sword VFX assets are ready.");
        }

        private static void Make(string name, int kind, float duration, float range, Material mat)
        {
            GameObject go = new GameObject(name);
            try
            {
                var fx = go.AddComponent<SwordVfxEffect>();
                var obj = new SerializedObject(fx);
                obj.FindProperty("effect").enumValueIndex = kind;
                obj.FindProperty("material").objectReferenceValue = mat;
                obj.FindProperty("duration").floatValue=duration;
                obj.FindProperty("travelHeights").floatValue=range;
                obj.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(go,Root+"/Prefabs/"+name+".prefab");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [MenuItem("Tools/Last Citadel/VFX/Attach to Selected Animator")]
        private static void Attach()
        {
            GameObject selected=Selection.activeGameObject;
            if (selected == null) { Debug.LogWarning("Select the hero's Animator object."); return; }
            Animator animator=selected.GetComponent<Animator>();
            if (animator == null) animator=selected.GetComponentInChildren<Animator>(true);
            if (animator == null) { Debug.LogWarning("No Animator found on selected object."); return; }
            var whirl=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/SwordWhirlwind.prefab");
            var wave=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/SwordWave.prefab");
            if (whirl==null || wave==null) { Debug.LogWarning("Rebuild VFX prefabs first."); return; }
            var controller=animator.GetComponent<WarriorSwordVfx>();
            if (controller==null) controller=Undo.AddComponent<WarriorSwordVfx>(animator.gameObject);
            var obj=new SerializedObject(controller);
            obj.FindProperty("whirlwindPrefab").objectReferenceValue=whirl.GetComponent<SwordVfxEffect>();
            obj.FindProperty("swordWavePrefab").objectReferenceValue=wave.GetComponent<SwordVfxEffect>();
            obj.FindProperty("fallbackGlowMaterial").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/SwordGlow.mat");
            obj.ApplyModifiedProperties();
            Selection.activeGameObject=animator.gameObject;
            Debug.Log("VFX connected. Configure foot origin/facing, then add Animation Events.",controller);
        }
    }
}
#endif
