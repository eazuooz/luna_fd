//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.FileSystem;
using System;
using System.IO;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public sealed class AndroidFileSystemStream : FileSystemStream
    {
        private static readonly string SPLIT_FLAG = "!/assets/";
        private static readonly int SPLIT_FLAG_LENGTH = SPLIT_FLAG.Length;
        private static readonly AndroidJavaObject mAssetManager = null;
        private static readonly IntPtr INTERNAL_READ_METHOD_ID = IntPtr.Zero;
        private static readonly jvalue[] INTERNAL_READ_ARGS = null;

        private readonly AndroidJavaObject mFileStream;
        private readonly IntPtr mFileStreamRawObject;

        static AndroidFileSystemStream()
        {
            AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            if (unityPlayer == null)
            {
                throw new GameFrameworkException("Unity player is invalid.");
            }

            AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            if (currentActivity == null)
            {
                throw new GameFrameworkException("Current activity is invalid.");
            }

            AndroidJavaObject assetManager = currentActivity.Call<AndroidJavaObject>("getAssets");
            if (assetManager == null)
            {
                throw new GameFrameworkException("Asset manager is invalid.");
            }

            mAssetManager = assetManager;

            IntPtr inputStreamClassPtr = AndroidJNI.FindClass("java/io/InputStream");
            INTERNAL_READ_METHOD_ID = AndroidJNIHelper.GetMethodID(inputStreamClassPtr, "read", "([BII)I");
            INTERNAL_READ_ARGS = new jvalue[3];

            AndroidJNI.DeleteLocalRef(inputStreamClassPtr);
            currentActivity.Dispose();
            unityPlayer.Dispose();
        }

        public AndroidFileSystemStream(string fullPath, EFileSystemAccess access, bool bCreateNew)
        {
            if (string.IsNullOrEmpty(fullPath))
            {
                throw new GameFrameworkException("Full path is invalid.");
            }

            if (access != EFileSystemAccess.Read)
            {
                throw new GameFrameworkException(Utility.Text.Format("'{0}' is not supported in AndroidFileSystemStream.", access));
            }

            if (bCreateNew)
            {
                throw new GameFrameworkException("Create new is not supported in AndroidFileSystemStream.");
            }

            int position = fullPath.LastIndexOf(SPLIT_FLAG, StringComparison.Ordinal);
            if (position < 0)
            {
                throw new GameFrameworkException("Can not find split flag in full path.");
            }

            string fileName = fullPath.Substring(position + SPLIT_FLAG_LENGTH);
            mFileStream = internalOpen(fileName);
            if (mFileStream == null)
            {
                throw new GameFrameworkException(Utility.Text.Format("Open file '{0}' from Android asset manager failure.", fullPath));
            }

            mFileStreamRawObject = mFileStream.GetRawObject();
        }

        protected override long Position
        {
            get
            {
                throw new GameFrameworkException("Get position is not supported in AndroidFileSystemStream.");
            }
            set
            {
                Seek(value, SeekOrigin.Begin);
            }
        }

        protected override long Length
        {
            get
            {
                return internalAvailable();
            }
        }

        protected override void SetLength(long length)
        {
            throw new GameFrameworkException("SetLength is not supported in AndroidFileSystemStream.");
        }

        protected override void Seek(long offset, SeekOrigin origin)
        {
            if (origin == SeekOrigin.End)
            {
                Seek(Length + offset, SeekOrigin.Begin);
                return;
            }

            if (origin == SeekOrigin.Begin)
            {
                internalReset();
            }

            while (offset > 0)
            {
                long skip = internalSkip(offset);
                if (skip < 0)
                {
                    return;
                }

                offset -= skip;
            }
        }

        protected override int ReadByte()
        {
            return internalRead();
        }

        protected override int Read(byte[] buffer, int startIndex, int length)
        {
            byte[] result = null;
            int bytesRead = internalRead(length, out result);
            Array.Copy(result, 0, buffer, startIndex, bytesRead);
            return bytesRead;
        }

        protected override void WriteByte(byte value)
        {
            throw new GameFrameworkException("WriteByte is not supported in AndroidFileSystemStream.");
        }

        protected override void Write(byte[] buffer, int startIndex, int length)
        {
            throw new GameFrameworkException("Write is not supported in AndroidFileSystemStream.");
        }

        protected override void Flush()
        {
            throw new GameFrameworkException("Flush is not supported in AndroidFileSystemStream.");
        }

        protected override void Close()
        {
            internalClose();
            mFileStream.Dispose();
        }

        private AndroidJavaObject internalOpen(string fileName)
        {
            return mAssetManager.Call<AndroidJavaObject>("open", fileName);
        }

        private int internalAvailable()
        {
            return mFileStream.Call<int>("available");
        }

        private void internalClose()
        {
            mFileStream.Call("close");
        }

        private int internalRead()
        {
            return mFileStream.Call<int>("read");
        }

        private int internalRead(int length, out byte[] result)
        {
#if UNITY_2019_2_OR_NEWER
#pragma warning disable CS0618
#endif
            IntPtr resultPtr = AndroidJNI.NewByteArray(length);
#if UNITY_2019_2_OR_NEWER
#pragma warning restore CS0618
#endif
            int offset = 0;
            int bytesLeft = length;
            while (bytesLeft > 0)
            {
                jvalue resultArg = new jvalue();
                resultArg.l = resultPtr;
                jvalue offsetArg = new jvalue();
                offsetArg.i = offset;
                jvalue lengthArg = new jvalue();
                lengthArg.i = bytesLeft;
                INTERNAL_READ_ARGS[0] = resultArg;
                INTERNAL_READ_ARGS[1] = offsetArg;
                INTERNAL_READ_ARGS[2] = lengthArg;
                int bytesRead = AndroidJNI.CallIntMethod(mFileStreamRawObject, INTERNAL_READ_METHOD_ID, INTERNAL_READ_ARGS);
                if (bytesRead <= 0)
                {
                    break;
                }

                offset += bytesRead;
                bytesLeft -= bytesRead;
            }

#if UNITY_2019_2_OR_NEWER
#pragma warning disable CS0618
#endif
            result = AndroidJNI.FromByteArray(resultPtr);
#if UNITY_2019_2_OR_NEWER
#pragma warning restore CS0618
#endif
            AndroidJNI.DeleteLocalRef(resultPtr);
            return offset;
        }

        private void internalReset()
        {
            mFileStream.Call("reset");
        }

        private long internalSkip(long offset)
        {
            return mFileStream.Call<long>("skip", offset);
        }
    }
}
