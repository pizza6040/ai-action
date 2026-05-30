#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace AIAction
{
    public class CreateGameTuning
    {
        [MenuItem("Assets/Create/AI Action/Game Tuning")]
        public static void CreateGameTuningAsset()
        {
            var tuning = ScriptableObject.CreateInstance<GameTuning>();
            if (tuning == null)
            {
                EditorUtility.DisplayDialog("Error", "Failed to create GameTuning instance.", "OK");
                return;
            }

            string path = "Assets/Resources/GameTuning.asset";
            AssetDatabase.CreateAsset(tuning, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Success", "GameTuning asset created at " + path, "OK");
        }
    }
}
#endif
