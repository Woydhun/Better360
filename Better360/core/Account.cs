using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Better360
{
    // The encrypted Account file of a gamer profile (404 bytes).
    public class Account
    {
        static readonly byte[] Retail = Be.Hex("E1BC159C73B1EAE9AB3170F3AD47EBF3"), Devkit = Be.Hex("DAB69AD98E28764F977EE2487E4F3F68");
        readonly byte[] d;                  // 8 random bytes, then 380 bytes of account data
        public readonly bool IsDevkit;

        public Account(byte[] file)
        {
            if (file.Length != 404) throw new InvalidDataException("The Account file has the wrong size.");
            foreach (bool dev in new[] { false, true })
            {
                byte[] seal = Be.Part(file, 0, 16), data = Rc4(Mac(dev, seal), Be.Part(file, 16, 388));
                if (!Mac(dev, data).SequenceEqual(seal)) continue;
                d = data; IsDevkit = dev;
                return;
            }
            throw new InvalidDataException("The Account file could not be decrypted.");
        }

        public byte[] Save()
        {
            var random = new byte[8];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(random);
            random.CopyTo(d, 0);
            byte[] seal = Mac(IsDevkit, d);
            return seal.Concat(Rc4(Mac(IsDevkit, seal), d)).ToArray();
        }

        public static byte[] Create(string gamertag, bool dev)
        {
            byte[] blank = new byte[388], seal = Mac(dev, blank);
            return new Account(seal.Concat(Rc4(Mac(dev, seal), blank)).ToArray()) { Gamertag = gamertag }.Save();
        }

        static byte[] Mac(bool dev, byte[] data) { using (var h = new HMACSHA1(dev ? Devkit : Retail)) return Be.Part(h.ComputeHash(data), 0, 16); }

        static byte[] Rc4(byte[] key, byte[] data)
        {
            var s = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
            for (int i = 0, j = 0; i < 256; i++) { j = j + s[i] + key[i % key.Length] & 255; byte t = s[i]; s[i] = s[j]; s[j] = t; }
            var o = new byte[data.Length];
            for (int n = 0, i = 0, j = 0; n < data.Length; n++) { i = i + 1 & 255; j = j + s[i] & 255; byte t = s[i]; s[i] = s[j]; s[j] = t; o[n] = (byte)(data[n] ^ s[s[i] + s[j] & 255]); }
            return o;
        }

        bool Flag(int bit) { return (d[8] >> bit & 1) == 1; }
        void Flag(int bit, bool on) { d[8] = (byte)(on ? d[8] | 1 << bit : d[8] & ~(1 << bit)); }

        public bool IsLive
        {
            get { return Flag(5); }
            set { Flag(5, value); Encoding.ASCII.GetBytes(value ? IsDevkit ? "PART" : "PROD" : "\0\0\0\0").CopyTo(d, 8 + 52); }
        }
        public string Gamertag
        {
            get { return Encoding.BigEndianUnicode.GetString(d, 16, 30).Split('\0')[0]; }
            set
            {
                if (value.Length < 1 || value.Length > 15 || !value.All(c => c < 128 && (char.IsLetterOrDigit(c) || c == ' ')) || value.Trim() != value) throw new FormatException("A gamertag has 1 to 15 letters, numbers and spaces.");
                Array.Clear(d, 16, 32);
                Encoding.BigEndianUnicode.GetBytes(value).CopyTo(d, 16);
            }
        }
        public string Xuid
        {
            get { return Be.Hex(Be.Part(d, 8 + 40, 8)); }
            set { if (value.Length != 16) throw new FormatException("An XUID has 16 characters, 0-9 and A-F."); Be.Hex(value).CopyTo(d, 8 + 40); }
        }
        public int Tier { get { return d[8 + 49] >> 4; } set { d[8 + 49] = (byte)(d[8 + 49] & 15 | value << 4); } }     // 0 none, 3 Silver, 6 Gold

        // Four buttons, or null when the profile has no pass code.
        public byte[] PassCode
        {
            get { return Flag(4) ? Be.Part(d, 8 + 56, 4) : null; }
            set { Flag(4, value != null); (value ?? new byte[4]).CopyTo(d, 8 + 56); }
        }
    }
}
