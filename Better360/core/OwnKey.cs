using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using X360.Other;
using X360.Security.Cryptography;

namespace Better360
{
    // A new random signing key for every copy of the app, stored like a KV.bin. It belongs to no console:
    // Microsoft's signature in its certificate stays empty, so only a modified Xbox can accept it.
    public static class OwnKey
    {
        public static string FilePath = Config.Tool("own-key.bin");
        const int Size = 16368, Certificate = 2488;

        public static void Ensure()
        {
            if (File.Exists(FilePath)) return;
            RSAParameters k;
            using (var rsa = new RSACryptoServiceProvider(1024)) { rsa.PersistKeyInCsp = false; k = rsa.ExportParameters(true); }
            var kv = new byte[Size];
            byte[] exponent = new byte[4 - k.Exponent.Length].Concat(k.Exponent).ToArray();
            exponent.CopyTo(kv, 652);
            int at = 664;
            foreach (byte[] part in new[] { k.Modulus, k.P, k.Q, k.DP, k.DQ, k.InverseQ }) { ScrambleMethods.StockScramble((byte[])part.Clone(), false).CopyTo(kv, at); at += part.Length; }
            kv[Certificate] = 0x01; kv[Certificate + 1] = 0xA8;                 // length; the console ID after it starts as zeros
            Encoding.ASCII.GetBytes("BETTER360").CopyTo(kv, Certificate + 7);    // part number
            kv[Certificate + 0x1B] = 2;                                         // retail console
            Encoding.ASCII.GetBytes("01-01-05").CopyTo(kv, Certificate + 0x1C);  // date
            exponent.CopyTo(kv, Certificate + 0x24);
            Array.Copy(kv, 664, kv, Certificate + 0x28, 128);
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllBytes(FilePath + ".tmp", kv);
            Files.Replace(FilePath + ".tmp", FilePath);
        }

        // The 12 digits that the Xbox shows.
        public static string ConsoleID
        {
            get { return File.Exists(FilePath) ? FromBytes(Be.Part(File.ReadAllBytes(FilePath), Certificate + 2, 5)) : new string('0', 12); }
            set
            {
                byte[] id = ToBytes(value);
                Ensure();
                using (var f = new FileStream(FilePath, FileMode.Open, FileAccess.Write)) { f.Position = Certificate + 2; f.Write(id, 0, 5); }
            }
        }

        // 11 digits and a check digit, stored as the number and the check digit in 5 bytes.
        public static byte[] ToBytes(string digits)
        {
            digits = new string(digits.Where(c => c != ' ' && c != '-').ToArray());
            if (digits.Length != 12 || digits.Any(c => c < '0' || c > '9')) throw new FormatException("The Console ID has 12 digits.");
            long number = long.Parse(digits.Substring(0, 11));
            if (number >= 1L << 36 || digits.Take(11).Sum(c => c - '0') % 10 != digits[11] - '0') throw new FormatException("This Console ID is not right. Check the digits again.");
            long id = number << 4 | (long)(digits[11] - '0');
            return Enumerable.Range(0, 5).Select(i => (byte)(id >> (32 - i * 8))).ToArray();
        }

        public static string FromBytes(byte[] five)
        {
            long id = five.Aggregate(0L, (n, b) => n << 8 | b);
            return VariousFunctions.ConsoleIDToID(id).ToString("D12");
        }
    }
}
