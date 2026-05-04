using PepelulkaRacers.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PepelulkaRacers.Editor
{
    public static class PepelulkaRacersSceneTools
    {
        [MenuItem("Tools/Pepelulka Racers/Generate Race Scene")]
        public static void GenerateRaceScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before generating the race scene.");
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid())
            {
                Debug.LogWarning("Open a scene before generating the race scene.");
                return;
            }

            GameObject generatedRoot = RaceSceneGenerator.GenerateDefaultScene(rebuild: true);
            if (generatedRoot == null)
            {
                Debug.LogWarning("Race scene generation did not create GeneratedRaceRoot.");
                return;
            }

            Selection.activeGameObject = generatedRoot;
            EditorGUIUtility.PingObject(generatedRoot);
            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log("PepelulkaRacers: race scene generated into the active scene.");
        }

        [MenuItem("Tools/Pepelulka Racers/Clear Generated Race Scene")]
        public static void ClearGeneratedRaceScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before clearing the generated race scene.");
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid())
            {
                Debug.LogWarning("Open a scene before clearing the generated race scene.");
                return;
            }

            RaceSceneGenerator.ClearGeneratedScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log("PepelulkaRacers: generated race scene cleared from the active scene.");
        }
    }
}
