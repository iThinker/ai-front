using UnityEditor;
using UnityEngine;

namespace IThinker.GameChat.Editor
{
    internal static class InGameChatMenu
    {
        [MenuItem("GameObject/Game Chat/In-Game Chat", false, 0)]
        private static void Create(MenuCommand command)
        {
            var item = new GameObject("In-Game Chat");
            GameObjectUtility.SetParentAndAlign(item, command.context as GameObject);
            Undo.RegisterCreatedObjectUndo(item, "Create In-Game Chat");
            item.AddComponent<InGameChatPanel>();
            Selection.activeGameObject = item;
        }
    }
}
