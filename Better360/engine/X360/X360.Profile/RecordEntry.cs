using System.Collections.Generic;
using System.Runtime.CompilerServices;
using X360.IO;

namespace X360.Profile
{
	public sealed class RecordEntry : XDBFEntry
	{
		[CompilerGenerated]
		internal List<SyncPair> xpairs = new List<SyncPair>();

		public SyncPair[] SyncPairs
		{
			get
			{
				return xpairs.ToArray();
			}
		}

		internal RecordEntry(XDBFEntry xEntry)
			: base(xEntry)
		{
		}

		internal bool xLoadDetails()
		{
			try
			{
				xRef.xIO.Position = Offset;
				DJsIO dJsIO = new DJsIO(xRef.xIO.ReadBytes(Size), true);
				dJsIO.Position = 0L;
				while (dJsIO.Position < dJsIO.Length)
				{
					try
					{
						xpairs.Add(new SyncPair(dJsIO.ReadInt64(), dJsIO.ReadInt64()));
					}
					catch
					{
					}
				}
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal bool xUpdate()
		{
			try
			{
				int num = xpairs.Count * 16;
				if (Size > num)
				{
					new FreeSpaceEntry(xRef, xOffset + num, Size - num);
					xRef.PatchFree();
				}
				else if (Size < num)
				{
					int num2 = xRef.AllocateData(num);
					if (num2 == -1)
					{
						return false;
					}
					new FreeSpaceEntry(xRef, xOffset, Size);
					xRef.PatchFree();
					xOffset = num2;
				}
				DJsIO dJsIO = new DJsIO(new byte[num], true);
				dJsIO.Position = 0L;
				foreach (SyncPair item in xpairs)
				{
					dJsIO.Write(item.ID);
					dJsIO.Write(item.Sync);
				}
				dJsIO.Flush();
				xRef.xIO.Position = Offset;
				xRef.xIO.Write(dJsIO.ReadStream());
				xRef.xIO.Flush();
				if (num > xSize)
				{
					xRef.UpdateHeader();
				}
				xSize = num;
				return true;
			}
			catch
			{
				return false;
			}
		}

		private int SortID(Setting Ee, Setting Er)
		{
			return Ee.ID.CompareTo(Er.ID);
		}

		private int SortDate(TitlePlayedEntry Ee, TitlePlayedEntry Er)
		{
			return Ee.LastLoadedDT.CompareTo(Er.LastLoadedDT);
		}
	}
}
