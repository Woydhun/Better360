using System;
using System.Runtime.CompilerServices;
using X360.IO;

namespace X360.Profile
{
	public sealed class AchievementEntry : XDBFEntry
	{
		[CompilerGenerated]
		internal int imageID;

		[CompilerGenerated]
		private string xTitle = "";

		[CompilerGenerated]
		private string xDescription1 = "";

		[CompilerGenerated]
		private string xDescription2 = "";

		[CompilerGenerated]
		private byte[] Flg;

		[CompilerGenerated]
		public uint Worth;

		[CompilerGenerated]
		private int xid;

		[CompilerGenerated]
		private long TimeL;

		[CompilerGenerated]
		private bool xLoaded;

		public int ImageID
		{
			get
			{
				return imageID;
			}
		}

		public string Description1
		{
			get
			{
				return xDescription1;
			}
			set
			{
				if (value.Length <= xDescription1.Length)
				{
					xDescription1 = value.PadRight(xDescription1.Length, ' ');
				}
				else
				{
					xDescription1 = value.Substring(0, xDescription1.Length);
				}
			}
		}

		public string Description2
		{
			get
			{
				return xDescription2;
			}
			set
			{
				if (value.Length <= xDescription2.Length)
				{
					xDescription2 = value.PadRight(xDescription2.Length, ' ');
				}
				else
				{
					xDescription2 = value.Substring(0, xDescription2.Length);
				}
			}
		}

		public byte[] Flags
		{
			get
			{
				return Flg;
			}
		}

		public int AchievementID
		{
			get
			{
				return xid;
			}
		}

		public string Title
		{
			get
			{
				return xTitle;
			}
			set
			{
				if (value.Length <= xTitle.Length)
				{
					xTitle = value.PadRight(xTitle.Length, ' ');
				}
				else
				{
					xTitle = value.Substring(0, xTitle.Length);
				}
			}
		}

		public bool Unlocked
		{
			get
			{
				if (LockType != FlagType.UnlockedOffline)
				{
					return LockType == FlagType.UnlockedOnline;
				}
				return true;
			}
		}

		public FlagType LockType
		{
			get
			{
				return (FlagType)Flg[1];
			}
			set
			{
				switch (value)
				{
				case FlagType.UnlockedOffline:
					Flg[1] = (byte)value;
					TimeL = 0L;
					break;
				case FlagType.UnlockedOnline:
					Flg[1] = (byte)value;
					TimeL = DateTime.Now.ToFileTime();
					break;
				default:
					Flg[1] = 0;
					TimeL = 0L;
					break;
				}
			}
		}

		public DateTime UnlockTime
		{
			get
			{
				return DateTime.FromFileTime(TimeL);
			}
			set
			{
				TimeL = value.ToFileTime();
			}
		}

		internal AchievementEntry(XDBFEntry xEntry)
			: base(xEntry)
		{
		}

		internal bool LoadDetails()
		{
			try
			{
				xRef.xIO.Position = Offset + 4;
				xid = xRef.xIO.ReadInt32();
				imageID = xRef.xIO.ReadInt32();
				Worth = xRef.xIO.ReadUInt32();
				Flg = xRef.xIO.ReadBytes(4);
				TimeL = xRef.xIO.ReadInt64();
				try
				{
					DJsIO dJsIO = new DJsIO(xRef.xIO.ReadBytes(Size - 28), true);
					xTitle = dJsIO.ReadString(StringForm.Unicode);
					xDescription1 = dJsIO.ReadString(StringForm.Unicode);
					xDescription2 = dJsIO.ReadString(StringForm.Unicode);
				}
				catch
				{
					xTitle = "";
					xDescription1 = "";
					xDescription2 = "";
				}
				xLoaded = true;
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal bool xUpdate(bool UpdateSync)
		{
			if (!xLoaded)
			{
				return false;
			}
			try
			{
				xRef.xIO.Position = Offset + 4;
				xRef.xIO.Write(AchievementID);
				xRef.xIO.Write(imageID);
				xRef.xIO.Write(Worth);
				xRef.xIO.Write(Flg);
				xRef.xIO.Write(TimeL);
				xRef.xIO.Flush();
				if (UpdateSync)
				{
					xRef.UpdateSync(NameSpace.Achievement, ID, SyncType.Server);
				}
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
			return xUpdate(true) & !(xRef.xActive = false);
		}
	}
}
