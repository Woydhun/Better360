using System.Runtime.CompilerServices;

namespace X360.STFS
{
	public sealed class STFSLicense
	{
		[CompilerGenerated]
		internal long xID;

		[CompilerGenerated]
		internal int xInt1;

		[CompilerGenerated]
		internal int xInt2;

		[CompilerGenerated]
		private bool xfirst;

		public long ID
		{
			get
			{
				return xID;
			}
		}

		public int Var1
		{
			get
			{
				return xInt1;
			}
		}

		public int Flags
		{
			get
			{
				return xInt2;
			}
		}

		internal STFSLicense(long xid, int x1, int x2, bool first)
		{
			xInt1 = x1;
			xInt2 = x2;
			xID = xid;
			xfirst = first;
		}

		public bool Clear()
		{
			try
			{
				if (xfirst)
				{
					xID = -1L;
				}
				else
				{
					xID = 0L;
				}
				xInt1 = 0;
				xInt2 = 0;
				return true;
			}
			catch
			{
				return false;
			}
		}
	}
}
