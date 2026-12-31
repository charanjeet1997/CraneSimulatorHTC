using PortOps.VRAuth;
using UnityEditor;
using UnityEngine;

namespace PortOps.EditorTools
{
    /// <summary>Adds buttons that replace the answer of the server, to test the lock without it.</summary>
    [CustomEditor(typeof(VRAuthManager))]
    public class VRAuthManagerEditor : Editor
    {
        // Same order as VRAuthManager.MockAnswer
        private static readonly string[] Labels =
        {
            "Real server", "Authorized", "Not authorized", "Server error (500)", "Invalid data", "Can't connect"
        };

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Mock server answer (Editor only)", EditorStyles.boldLabel);
            var selected = (int)VRAuthManager.Mock;
            int clicked = GUILayout.SelectionGrid(selected, Labels, 2, GUILayout.Height(84f));
            if (clicked != selected) ((VRAuthManager)target).SetMock((VRAuthManager.MockAnswer)clicked);

            if (VRAuthManager.Mock != VRAuthManager.MockAnswer.RealServer)
                EditorGUILayout.HelpBox("The real server is not asked. Builds always ask it.", MessageType.Warning);
            if (Application.isPlaying)
                EditorGUILayout.LabelField("State", ((VRAuthManager)target).Authorized ? "Open" : "Closed");
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
