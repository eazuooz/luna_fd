using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityGameFramework.Runtime;

/// <summary>Game Framework settings backed by an atomic, recoverable local save.</summary>
public sealed class LunaSaveSettingsHelper : SettingHelperBase
{
    private DefaultSetting mSettings = new DefaultSetting();
    private readonly object mSaveGate = new object();
    private volatile int mLastSaveAttemptCount;
    private long mSaveAttemptSerial;
    public const int MAX_SAVE_ATTEMPTS = 6;
    public const int RETRY_DELAY_MILLISECONDS = 25;
    public int LastSaveAttemptCount => mLastSaveAttemptCount;
    public long SaveAttemptSerial => Interlocked.Read(ref mSaveAttemptSerial);
    public string FilePath
    {
        get; private set;
    }
    public override int Count => mSettings.Count;

    public void Configure(string directory)
    {
        FilePath = Path.Combine(directory, "LunaSave.dat");
    }

    public override bool Load()
    {
        if (!File.Exists(FilePath) && !File.Exists(FilePath + ".bak"))
        {
            return true;
        }

        if (tryLoad(FilePath))
        {
            return true;
        }

        if (tryLoad(FilePath + ".bak"))
        {
            Debug.LogWarning("Recovered Luna progress from the backup save.");
            return true;
        }
        Debug.LogWarning("Luna save could not be read. Existing files have been preserved.");
        return false;
    }

    private bool tryLoad(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            var candidate = new DefaultSetting();
            using (FileStream stream = File.OpenRead(path))
            {
                candidate.Deserialize(stream);
            }

            mSettings = candidate;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Could not read Luna save: " + exception.Message);
            return false;
        }
    }

    public override bool Save()
    {
        lock (mSaveGate)
        {
            mLastSaveAttemptCount = 0;
            string temporary = FilePath + ".tmp." + Guid.NewGuid().ToString("N");
            string backupTemporary = temporary + ".backup";
            string operation = "serialize";
            byte[] pending;
            byte[] previous = null;
            try
            {
                using (var stream = new MemoryStream())
                {
                    mSettings.Serialize(stream);
                    pending = stream.ToArray();
                }
            }
            catch (Exception exception)
            {
                reportSaveFailure(exception, operation, temporary, backupTemporary);
                return false;
            }

            bool bPrepared = false;
            bool bBackupPublished = false;
            for (int attempt = 1; attempt <= MAX_SAVE_ATTEMPTS; attempt++)
            {
                mLastSaveAttemptCount = attempt;
                Interlocked.Increment(ref mSaveAttemptSerial);
                try
                {
                    if (!bPrepared)
                    {
                        operation = "prepare";
                        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                        if (File.Exists(FilePath))
                        {
                            byte[] candidate = File.ReadAllBytes(FilePath);
                            // A recovered corrupt primary must never replace the last good backup.
                            if (isReadableSetting(candidate))
                            {
                                previous = candidate;
                            }
                        }
                        writeFlushed(temporary, pending);
                        if (previous != null)
                        {
                            writeFlushed(backupTemporary, previous);
                        }

                        bPrepared = true;
                    }
                    if (previous != null && !bBackupPublished)
                    {
                        operation = "publish backup";
                        publishAtomically(backupTemporary, FilePath + ".bak", previous);
                        bBackupPublished = true;
                    }
                    operation = "publish primary";
                    publishAtomically(temporary, FilePath, pending);
                    if (attempt > 1)
                    {
                        Debug.Log("Luna progress saved after " + attempt + " atomic save attempts.");
                    }

                    return true;
                }
                catch (IOException exception)
                {
                    // Sharing/rename failures can be transient. Keep a complete candidate;
                    // never fall back to deleting or overwriting the destination in place.
                    if (attempt == MAX_SAVE_ATTEMPTS)
                    {
                        reportSaveFailure(exception, operation, temporary, backupTemporary);
                        return false;
                    }
                    Thread.Sleep(RETRY_DELAY_MILLISECONDS);
                }
                catch (Exception exception)
                {
                    reportSaveFailure(exception, operation, temporary, backupTemporary);
                    return false;
                }
            }
            return false;
        }
    }

    private static bool isReadableSetting(byte[] bytes)
    {
        try
        {
            using (var stream = new MemoryStream(bytes, false))
            {
                new DefaultSetting().Deserialize(stream);
            }

            return true;
        }
        catch (InvalidDataException) { return false; }
        catch (IOException) { return false; }
        catch (ArgumentException) { return false; }
        catch (FormatException) { return false; }
    }

    private static void writeFlushed(string path, byte[] bytes)
    {
        using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
    }

    private static void publishAtomically(string temporary, string destination, byte[] expected)
    {
        if (!File.Exists(temporary))
        {
            // Some replace failures can occur after a rename. Confirm the full commit
            // before treating a missing source as success or recreating its candidate.
            if (File.Exists(destination) && sameBytes(File.ReadAllBytes(destination), expected))
            {
                return;
            }

            writeFlushed(temporary, expected);
        }
        if (File.Exists(destination))
        {
            File.Replace(temporary, destination, null);
        }
        else
        {
            File.Move(temporary, destination);
        }
    }

    private static bool sameBytes(byte[] left, byte[] right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (int index = 0; index < left.Length; index++)
        {
            if (left[index] != right[index])
            {
                return false;
            }
        }

        return true;
    }

    private void reportSaveFailure(Exception exception, string operation, string temporary, string backupTemporary)
    {
        Debug.LogWarning("Could not save Luna progress: " + operation + " failed after " + mLastSaveAttemptCount +
            " attempt(s); " + exception.GetType().Name + " HResult=0x" + exception.HResult.ToString("X8") +
            "; path=" + FilePath + ". " + exception.Message +
            ". Existing complete saves and any temporary recovery files were retained: " + temporary + ", " + backupTemporary);
    }

    public override string[] GetAllSettingNames() => mSettings.GetAllSettingNames();
    public override void GetAllSettingNames(List<string> results) => mSettings.GetAllSettingNames(results);
    public override bool HasSetting(string name) => mSettings.HasSetting(name);
    public override bool RemoveSetting(string name) => mSettings.RemoveSetting(name);
    public override void RemoveAllSettings() => mSettings.RemoveAllSettings();
    public override bool GetBool(string name) => mSettings.GetBool(name);
    public override bool GetBool(string name, bool bFallback) => mSettings.GetBool(name, bFallback);
    public override void SetBool(string name, bool value) => mSettings.SetBool(name, value);
    public override int GetInt(string name) => mSettings.GetInt(name);
    public override int GetInt(string name, int fallback) => mSettings.GetInt(name, fallback);
    public override void SetInt(string name, int value) => mSettings.SetInt(name, value);
    public override float GetFloat(string name) => mSettings.GetFloat(name);
    public override float GetFloat(string name, float fallback) => mSettings.GetFloat(name, fallback);
    public override void SetFloat(string name, float value) => mSettings.SetFloat(name, value);
    public override string GetString(string name) => mSettings.GetStringOrNull(name);
    public override string GetString(string name, string fallback) => mSettings.GetString(name, fallback);
    public override void SetString(string name, string value) => mSettings.SetString(name, value);
    public override T GetObject<T>(string name) => JsonUtility.FromJson<T>(GetString(name));
    public override object GetObject(Type type, string name) => JsonUtility.FromJson(GetString(name), type);
    public override T GetObject<T>(string name, T fallback) => HasSetting(name) ? GetObject<T>(name) : fallback;
    public override object GetObject(Type type, string name, object fallback) => HasSetting(name) ? GetObject(type, name) : fallback;
    public override void SetObject<T>(string name, T value) => SetString(name, JsonUtility.ToJson(value));
    public override void SetObject(string name, object value) => SetString(name, JsonUtility.ToJson(value));
}
