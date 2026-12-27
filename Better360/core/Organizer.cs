using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Better360
{
    public static class Organizer
    {
        // Ready-made folder layouts; the last two are for avatar items.
        public static readonly string[] Patterns = {
            @"{TitleID}\{TypeID}\{File}", @"{Type}\{TitleID}\{TypeID}\{File}", @"{Game}\{TitleID}\{TypeID}\{File}", @"{Game}\{Name}\{TitleID}\{TypeID}\{File}", @"{Game} - {Name}\{TitleID}\{TypeID}\{File}",
            @"{Type}\{Game}\{TitleID}\{TypeID}\{File}", @"{Type}\{Game}\{Name}\{TitleID}\{TypeID}\{File}", @"{Install}", @"{Gender}\{Game}\{AvatarType}\{Name}\{File}", @"{AvatarType}\{Gender}\{Game}\{File}" };

        public static string Fill(string pattern, PkgHeader h, string file)
        {
            string filled = Regex.Replace(pattern, @"\{(\w+)\}", m =>
            {
                string v;
                switch (m.Groups[1].Value)
                {
                    case "File": v = file; break;
                    case "TitleID": v = h.TitleID; break;
                    case "TypeID": v = h.Type.ToString("X8"); break;
                    case "Type": v = ContentTypes.Name(h.Type); break;
                    case "Game": v = h.Game == "" ? "Unknown game" : h.Game; break;
                    case "Name": v = h.BestName == "" ? "Unnamed" : h.BestName; break;
                    case "Gender": v = AvatarItem(h).Body; break;
                    case "AvatarType": v = AvatarItem(h).Type; break;
                    case "Install": return h.InstallPath(file);
                    default: throw new FormatException("Unknown part in the folder pattern: " + m.Value);
                }
                v = Files.Clean(v);
                return v == "" ? "_" : v.Length > 80 ? v.Substring(0, 80).Trim() : v;
            });
            return string.Join("\\", filled.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries));
        }

        static AvatarGallery.Item AvatarItem(PkgHeader h)
        {
            if (h.Type != 0x9000) throw new InvalidDataException("This is not an avatar item.");
            return new AvatarGallery.Item { Id = Guid.ParseExact(Be.Hex(Be.Part(h.Raw, 0x3E1, 16)), "N") };
        }
    }
}
