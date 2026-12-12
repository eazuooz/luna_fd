//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Localization;
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public class DefaultLocalizationHelper : LocalizationHelperBase
    {
        private static readonly string[] COLUMN_SPLIT_SEPARATOR = new string[] { "\t" };
        private static readonly string BYTES_ASSET_EXTENSION = ".bytes";
        private const int COLUMN_COUNT = 4;

        private ResourceComponent mResourceComponent = null;

        public override ELanguage SystemLanguage
        {
            get
            {
                switch (Application.systemLanguage)
                {
                    case UnityEngine.SystemLanguage.Afrikaans: return ELanguage.Afrikaans;
                    case UnityEngine.SystemLanguage.Arabic: return ELanguage.Arabic;
                    case UnityEngine.SystemLanguage.Basque: return ELanguage.Basque;
                    case UnityEngine.SystemLanguage.Belarusian: return ELanguage.Belarusian;
                    case UnityEngine.SystemLanguage.Bulgarian: return ELanguage.Bulgarian;
                    case UnityEngine.SystemLanguage.Catalan: return ELanguage.Catalan;
                    case UnityEngine.SystemLanguage.Chinese: return ELanguage.ChineseSimplified;
                    case UnityEngine.SystemLanguage.ChineseSimplified: return ELanguage.ChineseSimplified;
                    case UnityEngine.SystemLanguage.ChineseTraditional: return ELanguage.ChineseTraditional;
                    case UnityEngine.SystemLanguage.Czech: return ELanguage.Czech;
                    case UnityEngine.SystemLanguage.Danish: return ELanguage.Danish;
                    case UnityEngine.SystemLanguage.Dutch: return ELanguage.Dutch;
                    case UnityEngine.SystemLanguage.English: return ELanguage.English;
                    case UnityEngine.SystemLanguage.Estonian: return ELanguage.Estonian;
                    case UnityEngine.SystemLanguage.Faroese: return ELanguage.Faroese;
                    case UnityEngine.SystemLanguage.Finnish: return ELanguage.Finnish;
                    case UnityEngine.SystemLanguage.French: return ELanguage.French;
                    case UnityEngine.SystemLanguage.German: return ELanguage.German;
                    case UnityEngine.SystemLanguage.Greek: return ELanguage.Greek;
                    case UnityEngine.SystemLanguage.Hebrew: return ELanguage.Hebrew;
                    case UnityEngine.SystemLanguage.Hungarian: return ELanguage.Hungarian;
                    case UnityEngine.SystemLanguage.Icelandic: return ELanguage.Icelandic;
                    case UnityEngine.SystemLanguage.Indonesian: return ELanguage.Indonesian;
                    case UnityEngine.SystemLanguage.Italian: return ELanguage.Italian;
                    case UnityEngine.SystemLanguage.Japanese: return ELanguage.Japanese;
                    case UnityEngine.SystemLanguage.Korean: return ELanguage.Korean;
                    case UnityEngine.SystemLanguage.Latvian: return ELanguage.Latvian;
                    case UnityEngine.SystemLanguage.Lithuanian: return ELanguage.Lithuanian;
                    case UnityEngine.SystemLanguage.Norwegian: return ELanguage.Norwegian;
                    case UnityEngine.SystemLanguage.Polish: return ELanguage.Polish;
                    case UnityEngine.SystemLanguage.Portuguese: return ELanguage.PortuguesePortugal;
                    case UnityEngine.SystemLanguage.Romanian: return ELanguage.Romanian;
                    case UnityEngine.SystemLanguage.Russian: return ELanguage.Russian;
                    case UnityEngine.SystemLanguage.SerboCroatian: return ELanguage.SerboCroatian;
                    case UnityEngine.SystemLanguage.Slovak: return ELanguage.Slovak;
                    case UnityEngine.SystemLanguage.Slovenian: return ELanguage.Slovenian;
                    case UnityEngine.SystemLanguage.Spanish: return ELanguage.Spanish;
                    case UnityEngine.SystemLanguage.Swedish: return ELanguage.Swedish;
                    case UnityEngine.SystemLanguage.Thai: return ELanguage.Thai;
                    case UnityEngine.SystemLanguage.Turkish: return ELanguage.Turkish;
                    case UnityEngine.SystemLanguage.Ukrainian: return ELanguage.Ukrainian;
                    case UnityEngine.SystemLanguage.Unknown: return ELanguage.Unspecified;
                    case UnityEngine.SystemLanguage.Vietnamese: return ELanguage.Vietnamese;
                    default: return ELanguage.Unspecified;
                }
            }
        }

        public override bool ReadData(ILocalizationManager localizationManager, string dictionaryAssetName, object dictionaryAsset, object userData)
        {
            TextAsset dictionaryTextAsset = dictionaryAsset as TextAsset;
            if (dictionaryTextAsset != null)
            {
                if (dictionaryAssetName.EndsWith(BYTES_ASSET_EXTENSION, StringComparison.Ordinal))
                {
                    return localizationManager.ParseData(dictionaryTextAsset.bytes, userData);
                }
                else
                {
                    return localizationManager.ParseData(dictionaryTextAsset.text, userData);
                }
            }

            Log.Warning("Dictionary asset '{0}' is invalid.", dictionaryAssetName);
            return false;
        }

        public override bool ReadData(ILocalizationManager localizationManager, string dictionaryAssetName, byte[] dictionaryBytes, int startIndex, int length, object userData)
        {
            if (dictionaryAssetName.EndsWith(BYTES_ASSET_EXTENSION, StringComparison.Ordinal))
            {
                return localizationManager.ParseData(dictionaryBytes, startIndex, length, userData);
            }
            else
            {
                return localizationManager.ParseData(Utility.Converter.GetString(dictionaryBytes, startIndex, length), userData);
            }
        }

        public override bool ParseData(ILocalizationManager localizationManager, string dictionaryString, object userData)
        {
            try
            {
                int position = 0;
                string dictionaryLineString = null;
                while ((dictionaryLineString = dictionaryString.ReadLineOrNull(ref position)) != null)
                {
                    if (dictionaryLineString[0] == '#')
                    {
                        continue;
                    }

                    string[] splitedLine = dictionaryLineString.Split(COLUMN_SPLIT_SEPARATOR, StringSplitOptions.None);
                    if (splitedLine.Length != COLUMN_COUNT)
                    {
                        Log.Warning("Can not parse dictionary line string '{0}' which column count is invalid.", dictionaryLineString);
                        return false;
                    }

                    string dictionaryKey = splitedLine[1];
                    string dictionaryValue = splitedLine[3];
                    if (!localizationManager.AddRawString(dictionaryKey, dictionaryValue))
                    {
                        Log.Warning("Can not add raw string with dictionary key '{0}' which may be invalid or duplicate.", dictionaryKey);
                        return false;
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Can not parse dictionary string with exception '{0}'.", exception);
                return false;
            }
        }

        public override bool ParseData(ILocalizationManager localizationManager, byte[] dictionaryBytes, int startIndex, int length, object userData)
        {
            try
            {
                using (MemoryStream memoryStream = new MemoryStream(dictionaryBytes, startIndex, length, false))
                {
                    using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
                    {
                        while (binaryReader.BaseStream.Position < binaryReader.BaseStream.Length)
                        {
                            string dictionaryKey = binaryReader.ReadString();
                            string dictionaryValue = binaryReader.ReadString();
                            if (!localizationManager.AddRawString(dictionaryKey, dictionaryValue))
                            {
                                Log.Warning("Can not add raw string with dictionary key '{0}' which may be invalid or duplicate.", dictionaryKey);
                                return false;
                            }
                        }
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("Can not parse dictionary bytes with exception '{0}'.", exception);
                return false;
            }
        }

        public override void ReleaseDataAsset(ILocalizationManager localizationManager, object dictionaryAsset)
        {
            mResourceComponent.UnloadAsset(dictionaryAsset);
        }

        private void Start()
        {
            mResourceComponent = GameEntry.GetComponentOrNull<ResourceComponent>();
            if (mResourceComponent == null)
            {
                Log.Fatal("Resource component is invalid.");
                return;
            }
        }
    }
}
