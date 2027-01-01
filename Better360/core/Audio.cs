using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Better360
{
    // Turns any sound that Windows can play into a plain 16 bit WAV, which Aurora plays. Uses Media Foundation, a part of Windows.
    public static class Audio
    {
        [DllImport("mfplat.dll")] static extern int MFStartup(int version, int flags);
        [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IMFMediaType type);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] static extern int MFCreateSourceReaderFromURL(string url, IntPtr attributes, out IMFSourceReader reader);

        // The methods must stay in this order; the numbered ones are never called.
        [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMFMediaType
        {
            void _0(); void _1(); void _2(); void _3();
            [PreserveSig] int GetUINT32([In] ref Guid key, out int value);
            void _5(); void _6(); void _7(); void _8(); void _9(); void _10(); void _11(); void _12(); void _13(); void _14(); void _15(); void _16(); void _17();
            void SetUINT32([In] ref Guid key, int value);
            void _19(); void _20();
            void SetGUID([In] ref Guid key, [In] ref Guid value);
        }
        [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMFSourceReader
        {
            void _0();
            [PreserveSig] int SetStreamSelection(uint stream, bool on);
            void _2();
            [PreserveSig] int GetCurrentMediaType(uint stream, out IMFMediaType type);
            [PreserveSig] int SetCurrentMediaType(uint stream, IntPtr reserved, IMFMediaType type);
            void _5();
            [PreserveSig] int ReadSample(uint stream, int control, out int actual, out int flags, out long time, out IMFSample sample);
        }
        [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMFSample
        {
            void _0(); void _1(); void _2(); void _3(); void _4(); void _5(); void _6(); void _7(); void _8(); void _9(); void _10(); void _11(); void _12(); void _13(); void _14();
            void _15(); void _16(); void _17(); void _18(); void _19(); void _20(); void _21(); void _22(); void _23(); void _24(); void _25(); void _26(); void _27(); void _28(); void _29();
            void _30(); void _31(); void _32(); void _33(); void _34(); void _35(); void _36(); void _37();
            void ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
        }
        [ComImport, Guid("045FA593-8799-42b8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMFMediaBuffer { void Lock(out IntPtr data, out int most, out int length); void Unlock(); }

        static Guid major = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), sub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), audio = new Guid("73647561-0000-0010-8000-00AA00389B71"), pcm = new Guid("00000001-0000-0010-8000-00AA00389B71"),
            bits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669"), rate = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba"), channels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        const uint First = 0xFFFFFFFD;      // the first sound track

        // Longer sounds are cut and fade out.
        public static byte[] ToWav(string file, double seconds, out bool cut)
        {
            var bad = new InvalidDataException("Windows cannot read this sound. Try an MP3 or WAV file.");
            IMFSourceReader reader = null; IMFMediaType type = null;
            try
            {
                if (MFStartup(0x20070, 0) < 0 || MFCreateSourceReaderFromURL(file, IntPtr.Zero, out reader) < 0) throw bad;
                reader.SetStreamSelection(0xFFFFFFFE, false); reader.SetStreamSelection(First, true);
                bool ready = false;
                foreach (bool full in new[] { true, false })      // CD quality stereo; if Windows cannot convert to it, the rate of the file
                {
                    if (MFCreateMediaType(out type) < 0) throw bad;
                    type.SetGUID(ref major, ref audio); type.SetGUID(ref sub, ref pcm); type.SetUINT32(ref bits, 16);
                    if (full) { type.SetUINT32(ref rate, 44100); type.SetUINT32(ref channels, 2); }
                    if (ready = reader.SetCurrentMediaType(First, IntPtr.Zero, type) >= 0) break;
                }
                int hz, many;
                if (!ready || reader.GetCurrentMediaType(First, out type) < 0 || type.GetUINT32(ref rate, out hz) < 0 || type.GetUINT32(ref channels, out many) < 0 || hz < 1 || many < 1) throw bad;
                long most = (long)(seconds * hz) * many * 2;
                var sound = new MemoryStream();
                cut = false;
                while (!cut)
                {
                    int actual, flags; long time; IMFSample sample;
                    if (reader.ReadSample(First, 0, out actual, out flags, out time, out sample) < 0 || (flags & 1) != 0) throw bad;
                    if (sample != null)
                    {
                        IMFMediaBuffer buffer; IntPtr data; int size, length;
                        sample.ConvertToContiguousBuffer(out buffer);
                        buffer.Lock(out data, out size, out length);
                        var part = new byte[length];
                        Marshal.Copy(data, part, 0, length);
                        buffer.Unlock();
                        Marshal.ReleaseComObject(buffer); Marshal.ReleaseComObject(sample);
                        sound.Write(part, 0, length);
                        if (sound.Length > most) { sound.SetLength(most); cut = true; }
                    }
                    if ((flags & 2) != 0) break;
                }
                if (sound.Length == 0) throw bad;
                return Wav(sound.ToArray(), hz, many, cut);
            }
            finally { if (reader != null) Marshal.ReleaseComObject(reader); }
        }

        // Only the first two channels are kept.
        static byte[] Wav(byte[] sound, int hz, int many, bool fade)
        {
            int keep = Math.Min(many, 2), frames = sound.Length / many / 2, soft = fade ? Math.Min(frames, hz / 3) : 0;
            var b = new MemoryStream(); var w = new BinaryWriter(b);
            w.Write(0x46464952); w.Write(36 + frames * keep * 2); w.Write(0x45564157); w.Write(0x20746D66); w.Write(16);
            w.Write((short)1); w.Write((short)keep); w.Write(hz); w.Write(hz * keep * 2); w.Write((short)(keep * 2)); w.Write((short)16);
            w.Write(0x61746164); w.Write(frames * keep * 2);
            for (int i = 0; i < frames; i++)
                for (int c = 0; c < keep; c++)
                {
                    short v = BitConverter.ToInt16(sound, (i * many + c) * 2);
                    w.Write(frames - i <= soft ? (short)(v * (double)(frames - i - 1) / soft) : v);
                }
            return b.ToArray();
        }
    }
}
