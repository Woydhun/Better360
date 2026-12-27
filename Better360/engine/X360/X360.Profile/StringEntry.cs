using System.Runtime.CompilerServices;
using X360.IO;

namespace X360.Profile
{
	public sealed class StringEntry : XDBFEntry
	{
		[CompilerGenerated]
		public string Data;

		[CompilerGenerated]
		private bool xLoaded;

		internal StringEntry(XDBFEntry xEntry)
			: base(xEntry)
		{
		}

		internal bool LoadString()
		{
			try
			{
				xRef.xIO.Position = Offset;
				Data = xRef.xIO.ReadString(StringForm.Unicode, Size / 2);
				xLoaded = true;
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool Update()
		{
			if (!xRef.ParseCheck())
			{
				return false;
			}
			return xUpdate() & !(xRef.xActive = false);
		}

		internal bool xUpdate()
		{
			if (!xLoaded)
			{
				return false;
			}
			try
			{
				xRef.xIO.Position = Offset;
				xRef.xIO.Write(Data, StringForm.Unicode);
				xRef.xIO.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}
	}
}
