using UnityEditor;
using UnityEngine;

namespace IThinker.GameChat.Editor
{
    internal static class GameChatMenu
    {
        [MenuItem("GameObject/Game Chat/Legacy Companion Launcher (Prototype)", false, 100)]
        private static void CreateLauncher(MenuCommand command)
        {
            var gameObject = new GameObject("AI Chat Launcher");
            GameObjectUtility.SetParentAndAlign(gameObject, command.context as GameObject);
            Undo.RegisterCreatedObjectUndo(gameObject, "Create AI Chat Launcher");
            gameObject.AddComponent<GameChatLauncher>();
            Selection.activeGameObject = gameObject;
        }
    }
}
