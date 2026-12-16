using System;
using System.IO;
using UnityEngine;

namespace App.Gateways.User
{
    /// <summary>
    /// Keeps the profile in a JSON file. It is written next to the old one and swapped in afterwards, so a crash or a
    /// dead battery in the middle of a write leaves the previous save.
    /// </summary>
    public class FileUserGateway : IUserGateway
    {
        private const string FileName = "profile.json";

        private readonly string _path;
        private readonly string _backupPath;
        private readonly string _temporaryPath;

        private UserProfile _profile;

        public FileUserGateway() : this(Application.persistentDataPath)
        {
        }

        internal FileUserGateway(string folder)
        {
            _path = Path.Combine(folder, FileName);
            _backupPath = _path + ".bak";
            _temporaryPath = _path + ".tmp";
        }

        public UserProfile Profile => _profile ??= Load();

        public void Save()
        {
            try
            {
                File.WriteAllText(_temporaryPath, JsonUtility.ToJson(Profile));
                if (File.Exists(_path))
                    File.Replace(_temporaryPath, _path, _backupPath);
                else
                    File.Move(_temporaryPath, _path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[Save] Progress is not saved: {e.Message}");
            }
        }

        private UserProfile Load() => TryRead(_path) ?? TryRead(_backupPath) ?? new UserProfile();

        private static UserProfile TryRead(string path)
        {
            if (!File.Exists(path))
                return null;

            try
            {
                return JsonUtility.FromJson<UserProfile>(File.ReadAllText(path));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogError($"[Save] {Path.GetFileName(path)} cannot be read: {e.Message}");
                return null;
            }
        }
    }
}
