using System.Runtime.CompilerServices;
using X360.IO;
using X360.STFS;

namespace X360.Media
{
	public sealed class MusicFile
	{
		[CompilerGenerated]
		private string so;

		[CompilerGenerated]
		private string al;

		[CompilerGenerated]
		private string ar;

		[CompilerGenerated]
		private string ge;

		[CompilerGenerated]
		private DJsIO IO;

		[CompilerGenerated]
		private bool xActive;

		[CompilerGenerated]
		public string Song
		{
			get
			{
				return so;
			}
		}

		[CompilerGenerated]
		public string Artist
		{
			get
			{
				return ar;
			}
		}

		[CompilerGenerated]
		public string Album
		{
			get
			{
				return al;
			}
		}

		[CompilerGenerated]
		public string Genre
		{
			get
			{
				return ge;
			}
		}

		[CompilerGenerated]
		public long WMASize
		{
			get
			{
				return IO.Length - 3336;
			}
		}

		public MusicFile(string FileLocale)
		{
			xActive = true;
			DJsIO dJsIO = new DJsIO(FileLocale, DJFileMode.Open, true);
			if (!dJsIO.Accessed)
			{
				throw STFSExcepts.ParseError;
			}
			try
			{
				dJsIO.Position = 0L;
				dJsIO.IsBigEndian = true;
				if (dJsIO.ReadUInt32() != 1179470157)
				{
					throw MusicExcepts.NotMusic;
				}
				dJsIO.Position = 12L;
				so = dJsIO.ReadString(StringForm.Unicode, 256);
				al = dJsIO.ReadString(StringForm.Unicode, 256);
				ar = dJsIO.ReadString(StringForm.Unicode, 256);
				dJsIO.Position += 512L;
				ge = dJsIO.ReadString(StringForm.Unicode, 256);
				IO = dJsIO;
				xActive = false;
			}
			catch
			{
				dJsIO.Dispose();
				throw STFSExcepts.ParseError;
			}
		}

		private void xExtract(ref DJsIO xIOOut)
		{
			xIOOut.Position = 0L;
			IO.Position = 3336L;
			while (IO.Position < IO.Length)
			{
				xIOOut.Write(IO.ReadBytes(4096));
			}
			xIOOut.Flush();
		}

		public bool ExtractWMA(DJsIO xIOOut)
		{
			if (xActive)
			{
				return false;
			}
			xActive = true;
			try
			{
				xExtract(ref xIOOut);
				return !(xActive = false);
			}
			catch
			{
				xActive = false;
				throw STFSExcepts.WriteError;
			}
		}

		public bool ExtractWMA()
		{
			if (xActive)
			{
				return false;
			}
			xActive = true;
			try
			{
				DJsIO xIOOut = new DJsIO(DJFileMode.Create, "Save Where?", "Windows Music File|*.wma", true);
				if (!xIOOut.Accessed)
				{
					return xActive = false;
				}
				xExtract(ref xIOOut);
				return !(xActive = false);
			}
			catch
			{
				xActive = false;
				throw STFSExcepts.WriteError;
			}
		}
	}
}
