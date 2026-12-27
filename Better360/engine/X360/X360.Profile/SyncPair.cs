using System.Runtime.CompilerServices;

namespace X360.Profile
{
	public sealed class SyncPair
	{
		[CompilerGenerated]
		internal long xID;

		[CompilerGenerated]
		internal long xSync;

		public long ID
		{
			get
			{
				return xID;
			}
		}

		public long Sync
		{
			get
			{
				return xSync;
			}
		}

		internal SyncPair(long xid, long xsync)
		{
			xID = xid;
			xSync = xsync;
		}
	}
}
