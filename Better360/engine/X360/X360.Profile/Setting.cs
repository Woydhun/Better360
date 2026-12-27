using System;
using System.Runtime.CompilerServices;
using System.Text;
using X360.IO;

namespace X360.Profile
{
	public sealed class Setting : XDBFEntry
	{
		[CompilerGenerated]
		private byte xContentID;

		[CompilerGenerated]
		private int xSettingID;

		[CompilerGenerated]
		private object xdata;

		[CompilerGenerated]
		private int Var2;

		[CompilerGenerated]
		private bool xLoaded;

		public object Data
		{
			get
			{
				return xdata;
			}
			set
			{
				switch (value.GetType().ToString().ToLower())
				{
				case "system.single":
					if (ContentType == SettingType.Float)
					{
						xdata = value;
					}
					break;
				case "system.double":
					if (ContentType == SettingType.Double)
					{
						xdata = value;
					}
					break;
				case "system.int32":
					if (ContentType == SettingType.UInt32)
					{
						xdata = value;
					}
					break;
				case "system.uint32":
					if (ContentType == SettingType.UInt32)
					{
						xdata = (uint)value;
					}
					break;
				case "system.int64":
					if (ContentType == SettingType.Int64 && ContentType == SettingType.DateTime)
					{
						xdata = value;
					}
					break;
				case "system.datetime":
					if (ContentType == SettingType.DateTime)
					{
						xdata = ((DateTime)value).ToFileTime();
					}
					break;
				case "system.byte[]":
					if (ContentType == SettingType.Context && ContentType == SettingType.Binary)
					{
						xdata = (byte[])value;
					}
					break;
				case "system.string":
					if (ContentType == SettingType.Unicode)
					{
						xdata = (string)value;
					}
					break;
				}
			}
		}

		public int SettingID
		{
			get
			{
				return xSettingID;
			}
		}

		public GPDIDs IDType
		{
			get
			{
				return (GPDIDs)ID;
			}
		}

		public SettingType ContentType
		{
			get
			{
				return (SettingType)xContentID;
			}
		}

		internal Setting(XDBFEntry xEntry)
			: base(xEntry)
		{
		}

		internal bool LoadDetails()
		{
			try
			{
				int num = 0;
				xRef.xIO.Position = Offset;
				xSettingID = xRef.xIO.ReadInt32();
				xRef.xIO.Position += 4L;
				xContentID = xRef.xIO.ReadByte();
				xRef.xIO.Position += 7L;
				switch (ContentType)
				{
				case SettingType.Binary:
					num = xRef.xIO.ReadInt32();
					Var2 = xRef.xIO.ReadInt32();
					break;
				case SettingType.Context:
					xdata = xRef.xIO.ReadInt32();
					break;
				case SettingType.DateTime:
					xdata = xRef.xIO.ReadInt64();
					break;
				case SettingType.Double:
					xdata = xRef.xIO.ReadDouble();
					break;
				case SettingType.Float:
					xdata = xRef.xIO.ReadSingle();
					break;
				case SettingType.UInt32:
					xdata = xRef.xIO.ReadUInt32();
					break;
				case SettingType.Int64:
					xdata = xRef.xIO.ReadInt64();
					break;
				case SettingType.Unicode:
					num = xRef.xIO.ReadInt32();
					Var2 = xRef.xIO.ReadInt32();
					break;
				default:
					Data = xRef.xIO.ReadBytes(8);
					break;
				}
				if (num > 0)
				{
					xdata = xRef.xIO.ReadBytes(num);
				}
				if (ContentType == SettingType.Unicode)
				{
					xdata = Encoding.BigEndianUnicode.GetString((byte[])xdata).Replace("\0", "");
				}
				xLoaded = true;
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool Update(SyncType xType)
		{
			if (!xRef.ParseCheck())
			{
				return false;
			}
			return xUpdate(xType) & !(xRef.xActive = false);
		}

		internal bool xUpdate(SyncType xType)
		{
			if (!xLoaded)
			{
				return false;
			}
			try
			{
				xRef.xIO.Position = Offset;
				xRef.xIO.Write(xSettingID);
				xRef.xIO.Position += 4L;
				xRef.xIO.Write(xContentID);
				xRef.xIO.Position += 7L;
				switch (ContentType)
				{
				case SettingType.Context:
				case SettingType.Binary:
				{
					byte[] array = (byte[])xdata;
					int num4 = 24 + array.Length;
					if (num4 < xSize)
					{
						xRef.xFreeEnts.Add(new FreeSpaceEntry(xRef, xOffset + array.Length, xSize - num4));
					}
					else if (num4 > xSize)
					{
						int num5 = xRef.AllocateData(num4);
						if (num5 == -1)
						{
							return false;
						}
						xRef.xIO.Position = num5 + xRef.HeaderSize;
						xRef.xIO.Write(xSettingID);
						xRef.xIO.Write(new byte[4]);
						xRef.xIO.Write(xContentID);
						xRef.xIO.Write(new byte[7]);
						xRef.xFreeEnts.Add(new FreeSpaceEntry(xRef, xOffset, xSize));
						xOffset = num5;
					}
					xSize = num4;
					xRef.xIO.Write(((byte[])xdata).Length);
					xRef.xIO.Write(Var2);
					xRef.xIO.Write((byte[])xdata);
					xRef.xIO.Flush();
					break;
				}
				case SettingType.Unicode:
				{
					string text = (string)xdata;
					int num = (text.Length + 1) * 2;
					int num2 = 24 + num;
					if (num2 < xSize)
					{
						xRef.xFreeEnts.Add(new FreeSpaceEntry(xRef, xOffset + num, xSize - num2));
					}
					else if (num2 > xSize)
					{
						int num3 = xRef.AllocateData(num2);
						if (num3 == -1)
						{
							return false;
						}
						xRef.xIO.Position = num3 + xRef.HeaderSize;
						xRef.xIO.Write(xSettingID);
						xRef.xIO.Write(new byte[4]);
						xRef.xIO.Write(xContentID);
						xRef.xIO.Write(new byte[7]);
						xRef.xFreeEnts.Add(new FreeSpaceEntry(xRef, xOffset, xSize));
						xOffset = num3;
					}
					xSize = num2;
					xRef.xIO.Write(num);
					xRef.xIO.Write(Var2);
					xRef.xIO.Write((string)xdata, StringForm.Unicode);
					xRef.xIO.Write((short)0);
					xRef.xIO.Flush();
					break;
				}
				case SettingType.DateTime:
					xRef.xIO.Write((long)xdata);
					xRef.xIO.Flush();
					return true;
				case SettingType.Float:
					xRef.xIO.Write((float)xdata);
					xRef.xIO.Flush();
					break;
				case SettingType.Double:
					xRef.xIO.Write((double)xdata);
					xRef.xIO.Flush();
					break;
				case SettingType.UInt32:
					if (xdata.GetType().ToString().ToLower() == "system.uint32")
					{
						xRef.xIO.Write((uint)xdata);
					}
					else
					{
						xRef.xIO.Write((int)xdata);
					}
					xRef.xIO.Flush();
					break;
				case SettingType.Int64:
					xRef.xIO.Write((long)xdata);
					xRef.xIO.Flush();
					break;
				default:
					return true;
				}
				if (xType != SyncType.None)
				{
					return xRef.UpdateSync(NameSpace.Setting, ID, xType) & xRef.UpdateHeader();
				}
				return xRef.UpdateHeader();
			}
			catch
			{
				return false;
			}
		}
	}
}
