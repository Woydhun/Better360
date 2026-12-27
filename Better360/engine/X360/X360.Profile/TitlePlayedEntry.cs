using System;
using System.Runtime.CompilerServices;
using X360.IO;

namespace X360.Profile
{
	public sealed class TitlePlayedEntry : XDBFEntry
	{
		[CompilerGenerated]
		internal uint xid;

		[CompilerGenerated]
		public uint PossibleCount;

		[CompilerGenerated]
		public uint EarnedCount;

		[CompilerGenerated]
		public uint PossibleWorth;

		[CompilerGenerated]
		public uint EarnedWorth;

		[CompilerGenerated]
		private long LastLoadedL;

		[CompilerGenerated]
		private string xTitle;

		[CompilerGenerated]
		private bool xLoaded;

		[CompilerGenerated]
		private byte[] xReserved;

		public uint TitleID
		{
			get
			{
				return xid;
			}
		}

		public DateTime LastLoadedDT
		{
			get
			{
				return DateTime.FromFileTime(LastLoadedL);
			}
			set
			{
				LastLoadedL = value.ToFileTime();
			}
		}

		public byte[] Reserved
		{
			get
			{
				return xReserved;
			}
		}

		public string Title
		{
			get
			{
				return xTitle;
			}
		}

		internal TitlePlayedEntry(XDBFEntry xEntry)
			: base(xEntry)
		{
		}

		internal bool LoadDetails()
		{
			try
			{
				xRef.xIO.Position = Offset;
				xid = xRef.xIO.ReadUInt32();
				PossibleCount = xRef.xIO.ReadUInt32();
				EarnedCount = xRef.xIO.ReadUInt32();
				PossibleWorth = xRef.xIO.ReadUInt32();
				EarnedWorth = xRef.xIO.ReadUInt32();
				xReserved = xRef.xIO.ReadBytes(12);
				LastLoadedL = xRef.xIO.ReadInt64();
				xTitle = xRef.xIO.ReadString(StringForm.Unicode, Size - 40, StringRead.ToNull);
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
				xRef.xIO.Write(xid);
				xRef.xIO.Write(PossibleCount);
				xRef.xIO.Write(EarnedCount);
				xRef.xIO.Write(PossibleWorth);
				xRef.xIO.Write(EarnedWorth);
				xRef.xIO.Write(xReserved);
				xRef.xIO.Write(LastLoadedL);
				xRef.UpdateSync(NameSpace.Title, ID, SyncType.Server);
				xRef.xIO.Flush();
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
	}
}
