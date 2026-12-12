//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework.FileSystem;
using System;

namespace UnityGameFramework.Runtime
{
    public class DefaultFileSystemHelper : FileSystemHelperBase
    {
        private const string ANDROID_FILE_SYSTEM_PREFIX_STRING = "jar:";

        public override FileSystemStream CreateFileSystemStream(string fullPath, EFileSystemAccess access, bool bCreateNew)
        {
            if (fullPath.StartsWith(ANDROID_FILE_SYSTEM_PREFIX_STRING, StringComparison.Ordinal))
            {
                return new AndroidFileSystemStream(fullPath, access, bCreateNew);
            }
            else
            {
                return new CommonFileSystemStream(fullPath, access, bCreateNew);
            }
        }
    }
}
