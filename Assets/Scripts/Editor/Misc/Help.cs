//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------

using UnityEditor;
using UnityEngine;

namespace UnityGameFramework.Editor
{
    public static class Help
    {
        [MenuItem("Game Framework/Documentation", false, 90)]
        public static void ShowDocumentation()
        {
            showHelp("https://www.yamyamcoding.com/389de3e1-fced-463f-873a-bcd7b40c4ed6");
        }

        private static void showHelp(string uri)
        {
            Application.OpenURL(uri);
        }
    }
}
