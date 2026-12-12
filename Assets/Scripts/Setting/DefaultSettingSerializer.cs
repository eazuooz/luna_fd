//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;

namespace UnityGameFramework.Runtime
{
    public sealed class DefaultSettingSerializer : GameFrameworkSerializer<DefaultSetting>
    {
        private static readonly byte[] HEADER = new byte[] { (byte)'G', (byte)'F', (byte)'S' };

        public DefaultSettingSerializer()
        {
        }

        protected override byte[] GetHeader()
        {
            return HEADER;
        }
    }
}
