using System;
using System.Runtime.CompilerServices;
using X360.Other;

namespace X360.Profile
{
	public sealed class SyncEntry : XDBFEntry
	{
		[CompilerGenerated]
		internal long xNext = 1L;

		[CompilerGenerated]
		internal long xLastSync;

		[CompilerGenerated]
		internal long xServerSync;

		[CompilerGenerated]
		private bool xLoaded;

		public DateTime ServerSync
		{
			get
			{
				return TimeStamps.LongToDateTime(xServerSync);
			}
		}

		public long Last
		{
			get
			{
				return xLastSync;
			}
		}

		public long Next
		{
			get
			{
				return xNext;
			}
		}

		internal SyncEntry(XDBFEntry xEntry)
			: base(xEntry)
		{
		}

		internal bool LoadSyncs()
		{
			try
			{
				xRef.xIO.Position = Offset;
				xNext = xRef.xIO.ReadInt64();
				xLastSync = xRef.xIO.ReadInt64();
				xServerSync = xRef.xIO.ReadInt64();
				xLoaded = true;
				return true;
			}
			catch
			{
				return false;
			}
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
				xRef.xIO.Write(xNext);
				xRef.xIO.Write(xLastSync);
				xRef.xIO.Write(xServerSync);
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
