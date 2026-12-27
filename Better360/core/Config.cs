using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using X360.STFS;

namespace Better360
{
    // Settings in one text file next to the program.
    public static class Config
    {
        public static readonly string Home = AppDomain.CurrentDomain.BaseDirectory;
        public static string FilePath = Path.Combine(Home, "better360.ini");
        static Dictionary<string, string> values;

        static Dictionary<string, string> Values
        {
            get
            {
                if (values != null) return values;
                values = new Dictionary<string, string>();
                if (File.Exists(FilePath))
                    foreach (string line in File.ReadAllLines(FilePath)) { int i = line.IndexOf('='); if (i > 0) values[line.Substring(0, i)] = line.Substring(i + 1); }
                return values;
            }
        }
        public static string Get(string key, string fallback = "") { string v; return Values.TryGetValue(key, out v) && v != "" ? v : fallback; }
        public static int Int(string key, int fallback) { int v; return int.TryParse(Get(key), out v) ? v : fallback; }
        public static bool On(string key, bool fallback = false) { return Get(key, fallback ? "1" : "0") == "1"; }
        public static void Set(string key, string value)
        {
            value = (value ?? "").Replace("\r", "").Replace("\n", " ");
            if (Get(key) == value) return;
            Values[key] = value;
            string temp = FilePath + ".tmp";
            File.WriteAllLines(temp, Values.OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => v.Key + "=" + v.Value));
            Files.Replace(temp, FilePath);
        }
        // Passwords are encrypted for the Windows user.
        public static string Secret(string key, string fallback)
        {
            string v = Get(key);
            if (v == "") return fallback;
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(v), null, DataProtectionScope.CurrentUser)); }
            catch (CryptographicException) { return fallback; }
            catch (FormatException) { return fallback; }
        }
        public static void SetSecret(string key, string value) { if (Secret(key, "") != value) Set(key, value == "" ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser))); }

        public static string Tool(string exe) { return Path.Combine(Home, "tools", exe); }

        // Until some are entered, the one from Avatar Gallery is used.
        public static string[] Xuids
        {
            get
            {
                string gallery = Path.Combine(Home, "avatar", "xuid.txt");
                return Get("xuids", File.Exists(gallery) ? File.ReadAllText(gallery).Trim() : "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Where(x => x.Length == 16 && x.All(Uri.IsHexDigit)).ToArray();
            }
        }

        // Programs of other people; the user may have deleted them.
        public static string Missing(string exe) { return File.Exists(Tool(exe)) ? null : "This needs " + exe + ". Open Settings and add it in step 4."; }

        // The app's own key, unless the user chose the KV.bin of their Xbox.
        public static string KeyVault { get { return Get("keyvault", OwnKey.FilePath); } }

        public static readonly string[] Signatures = { "Same as before (recommended)", "Save or profile (CON)", "Download (LIVE)", "System file (PIRS)", "Repair only, do not sign" };

        // choice is an index in Signatures.
        public static RSAParams Keys(int choice, string magic)
        {
            if (choice == 4) return null;
            if (choice == 2 || choice == 0 && magic == "LIVE") return new RSAParams(StrongSigned.LIVE);
            if (choice == 3 || choice == 0 && magic == "PIRS") return new RSAParams(StrongSigned.PIRS);
            if (Get("keyvault") == "") OwnKey.Ensure();
            else if (!File.Exists(KeyVault)) throw new FileNotFoundException("The KV.bin that you chose is gone. Open Settings and choose it again in step 3, or click Use Better360's key.");
            return new RSAParams(KeyVault);
        }
    }
}
