//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using System;
using System.Text;

namespace UnityGameFramework.Runtime
{
    public class DefaultTextHelper : Utility.Text.ITextHelper
    {
        private const int STRING_BUILDER_CAPACITY = 1024;

        [ThreadStatic]
        private static StringBuilder mCachedStringBuilder = null;

        public string Format<T>(string format, T arg)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2>(string format, T1 arg1, T2 arg2)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3>(string format, T1 arg1, T2 arg2, T3 arg3)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7, T8>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7, T8, T9>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10, arg11);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10, arg11, arg12);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10, arg11, arg12, arg13);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10, arg11, arg12, arg13, arg14);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10, arg11, arg12, arg13, arg14, arg15);
            return mCachedStringBuilder.ToString();
        }

        public string Format<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>(string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15, T16 arg16)
        {
            if (format == null)
            {
                throw new GameFrameworkException("Format is invalid.");
            }

            checkCachedStringBuilder();
            mCachedStringBuilder.Length = 0;
            mCachedStringBuilder.AppendFormat(format, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10, arg11, arg12, arg13, arg14, arg15, arg16);
            return mCachedStringBuilder.ToString();
        }

        private static void checkCachedStringBuilder()
        {
            if (mCachedStringBuilder == null)
            {
                mCachedStringBuilder = new StringBuilder(STRING_BUILDER_CAPACITY);
            }
        }
    }
}
