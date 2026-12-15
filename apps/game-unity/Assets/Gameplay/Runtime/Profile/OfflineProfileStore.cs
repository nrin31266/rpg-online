using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace HuyenLo.Probes.Profile
{
    [Serializable]
    public sealed class OfflineAccountRecord
    {
        public string username;
        public string passwordHash;
        public bool hasCharacter;
        public string characterName;
        public int headIndex;
        public int lastClass;
        public int lastLevel = 1;
        public string lastZoneName = "Vân Khê Thôn";
    }

    [Serializable]
    internal sealed class OfflineProfileDatabase
    {
        public string lastUsername;
        public List<OfflineAccountRecord> accounts = new List<OfflineAccountRecord>();
    }

    public static class ProfileValidation
    {
        public static bool ValidateCredential(string raw, string fieldLabel, out string error)
        {
            if (string.IsNullOrEmpty(raw) || raw.Length < 4)
            {
                error = $"{fieldLabel} phải có ít nhất 4 ký tự.";
                return false;
            }
            if (raw.Length > 20)
            {
                error = $"{fieldLabel} tối đa 20 ký tự.";
                return false;
            }
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                bool valid = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
                if (!valid)
                {
                    error = $"{fieldLabel} chỉ gồm chữ thường (a-z) và số (0-9), không viết hoa hay ký tự đặc biệt.";
                    return false;
                }
            }
            error = string.Empty;
            return true;
        }

        public static bool ValidateCharacterName(string raw, out string trimmed, out string error)
        {
            trimmed = (raw ?? string.Empty).Trim();
            if (trimmed.Length < 2)
            {
                error = "Tên nhân vật phải có ít nhất 2 ký tự.";
                return false;
            }
            if (trimmed.Length > 16)
            {
                error = "Tên nhân vật tối đa 16 ký tự.";
                return false;
            }
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (c < ' ' || c == '<' || c == '>')
                {
                    error = "Tên nhân vật không được chứa ký tự điều khiển hoặc < >.";
                    return false;
                }
            }
            error = string.Empty;
            return true;
        }
    }

    public static class OfflineProfileStore
    {
        private const string ProfileKey = "huyenlo_offline_profiles_v1";

#if UNITY_EDITOR
        // The PlayMode fixture must never delete or overwrite the real local profile.
        private static string testKey;
        private static string PrefsKey => testKey ?? ProfileKey;

        public static void BeginIsolatedTest() => testKey = ProfileKey + "_test_" + Guid.NewGuid().ToString("N");

        public static void EndIsolatedTest()
        {
            if (testKey == null) return;
            PlayerPrefs.DeleteKey(testKey);
            testKey = null;
            PlayerPrefs.Save();
        }
#else
        private const string PrefsKey = ProfileKey;
#endif

        public static bool ValidateCredential(string raw, string fieldLabel, out string error) =>
            ProfileValidation.ValidateCredential(raw, fieldLabel, out error);

        public static bool ValidateCharacterName(string raw, out string trimmed, out string error) =>
            ProfileValidation.ValidateCharacterName(raw, out trimmed, out error);

        public static OfflineAccountRecord GetLastAccount()
        {
            var db = Load();
            if (string.IsNullOrEmpty(db.lastUsername)) return null;
            return Find(db, db.lastUsername);
        }

        public static bool Register(string username, string password, out OfflineAccountRecord account, out string error)
        {
            account = null;
            if (!ValidateCredential(username, "Tên tài khoản", out error) ||
                !ValidateCredential(password, "Mật khẩu", out error))
                return false;

            var db = Load();
            if (Find(db, username) != null)
            {
                error = $"Tài khoản “{username}” đã tồn tại.";
                return false;
            }

            account = new OfflineAccountRecord
            {
                username = username,
                passwordHash = HashPassword(password),
                hasCharacter = false,
                characterName = string.Empty,
                headIndex = 0,
                lastClass = 0,
                lastLevel = 1,
                lastZoneName = "Vân Khê Thôn"
            };
            db.accounts.Add(account);
            db.lastUsername = username;
            Save(db);
            error = string.Empty;
            return true;
        }

        public static bool Login(string username, string password, out OfflineAccountRecord account, out string error)
        {
            account = null;
            if (!ValidateCredential(username, "Tên tài khoản", out error) ||
                !ValidateCredential(password, "Mật khẩu", out error))
                return false;

            var db = Load();
            var existing = Find(db, username);
            if (existing == null || !string.Equals(existing.passwordHash, HashPassword(password), StringComparison.Ordinal))
            {
                error = "Sai tên tài khoản hoặc mật khẩu.";
                return false;
            }

            db.lastUsername = username;
            Save(db);
            account = existing;
            error = string.Empty;
            return true;
        }

        public static OfflineAccountRecord SaveCharacter(
            string username,
            string characterName,
            int headIndex,
            int playerClass,
            int level,
            string zoneName)
        {
            var db = Load();
            var existing = Find(db, username);
            if (existing == null) return null;
            existing.hasCharacter = true;
            existing.characterName = characterName;
            existing.headIndex = Mathf.Max(0, headIndex);
            existing.lastClass = playerClass;
            existing.lastLevel = Mathf.Max(1, level);
            existing.lastZoneName = string.IsNullOrEmpty(zoneName) ? "Vân Khê Thôn" : zoneName;
            db.lastUsername = username;
            Save(db);
            return existing;
        }

        public static void SyncActiveProgress(string username, int playerClass, int level, string zoneName)
        {
            if (string.IsNullOrEmpty(username)) return;
            var db = Load();
            var existing = Find(db, username);
            if (existing == null || !existing.hasCharacter) return;
            bool changed = existing.lastClass != playerClass || existing.lastLevel != Mathf.Max(1, level) ||
                (!string.IsNullOrEmpty(zoneName) && existing.lastZoneName != zoneName);
            if (!changed) return;
            existing.lastClass = playerClass;
            existing.lastLevel = Mathf.Max(1, level);
            if (!string.IsNullOrEmpty(zoneName)) existing.lastZoneName = zoneName;
            Save(db);
        }

        public static void ClearLastAccount()
        {
            var db = Load();
            if (string.IsNullOrEmpty(db.lastUsername)) return;
            db.lastUsername = string.Empty;
            Save(db);
        }

        private static OfflineProfileDatabase Load()
        {
            string raw = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (string.IsNullOrEmpty(raw)) return new OfflineProfileDatabase();
            try
            {
                var db = JsonUtility.FromJson<OfflineProfileDatabase>(raw);
                if (db != null)
                {
                    db.accounts ??= new List<OfflineAccountRecord>();
                    return db;
                }
            }
            catch { }
            return new OfflineProfileDatabase();
        }

        private static void Save(OfflineProfileDatabase db)
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(db));
            PlayerPrefs.Save();
        }

        private static OfflineAccountRecord Find(OfflineProfileDatabase db, string username)
        {
            for (int i = 0; i < db.accounts.Count; i++)
                if (string.Equals(db.accounts[i].username, username, StringComparison.Ordinal))
                    return db.accounts[i];
            return null;
        }

        private static string HashPassword(string raw)
        {
            using var sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes("hl_v1_" + (raw ?? string.Empty)));
            var sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }
    }
}
