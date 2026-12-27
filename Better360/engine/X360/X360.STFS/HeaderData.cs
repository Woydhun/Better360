using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using X360.IO;
using X360.Other;

namespace X360.STFS
{
	public sealed class HeaderData
	{
		[CompilerGenerated]
		internal PackageMagic xMagic = PackageMagic.Unknown;

		[CompilerGenerated]
		private List<STFSLicense> xLisc = new List<STFSLicense>();

		[CompilerGenerated]
		internal PackageType xThisType = PackageType.SavedGame;

		[CompilerGenerated]
		private byte[] xPackageImage;

		[CompilerGenerated]
		private byte[] xContentImage;

		[CompilerGenerated]
		public uint MetaDataVersion = 2u;

		[CompilerGenerated]
		private long xContentSize;

		[CompilerGenerated]
		public uint MediaID;

		[CompilerGenerated]
		public uint Version_;

		[CompilerGenerated]
		public uint Version_Base;

		[CompilerGenerated]
		public uint TitleID = 4294838225u;

		[CompilerGenerated]
		public byte Platform;

		[CompilerGenerated]
		public byte ExecutableType;

		[CompilerGenerated]
		public byte DiscNumber;

		[CompilerGenerated]
		public byte DiscInSet;

		[CompilerGenerated]
		public uint SaveGameID;

		[CompilerGenerated]
		public uint DataFileCount;

		[CompilerGenerated]
		public long DataFileSize;

		[CompilerGenerated]
		public long Reserved;

		[CompilerGenerated]
		private byte[] xSeriesID = new byte[16];

		[CompilerGenerated]
		private byte[] xSeasonID = new byte[16];

		[CompilerGenerated]
		public ushort SeasonNumber;

		[CompilerGenerated]
		public ushort EpidsodeNumber;

		[CompilerGenerated]
		private long xSaveConsoleID;

		[CompilerGenerated]
		public long ProfileID;

		[CompilerGenerated]
		private byte[] xDeviceID = new byte[20];

		[CompilerGenerated]
		private string[] xTitles = new string[9];

		[CompilerGenerated]
		private string[] xDescriptions = new string[9];

		[CompilerGenerated]
		private string xPublisher = "";

		[CompilerGenerated]
		private string xTitle = "";

		[CompilerGenerated]
		private byte IDTransferByte;

		[CompilerGenerated]
		private bool xLoaded;

		[CompilerGenerated]
		private Languages xCurrent;

		public PackageMagic Magic
		{
			get
			{
				return xMagic;
			}
		}

		public TransferLock IDTransfer
		{
			get
			{
				return (TransferLock)(IDTransferByte >> 6);
			}
			set
			{
				IDTransferByte = (byte)((uint)(value & TransferLock.AllowTransfer) << 6);
			}
		}

		public PackageType ThisType
		{
			get
			{
				return xThisType;
			}
			set
			{
				xThisType = value;
			}
		}

		public STFSLicense[] Liscenses
		{
			get
			{
				return xLisc.ToArray();
			}
		}

		public long RecordedContentSize
		{
			get
			{
				return xContentSize;
			}
		}

		public byte[] SeriesID
		{
			get
			{
				return xSeriesID;
			}
			set
			{
				VariousFunctions.xSetByteArray(ref xSeriesID, value);
			}
		}

		public byte[] SeasonID
		{
			get
			{
				return xSeasonID;
			}
			set
			{
				VariousFunctions.xSetByteArray(ref xSeasonID, value);
			}
		}

		public long SaveConsoleID
		{
			get
			{
				return xSaveConsoleID;
			}
			set
			{
				if (value > 1099511627775L)
				{
					value = 1099511627775L;
				}
				xSaveConsoleID = value;
			}
		}

		public byte[] DeviceID
		{
			get
			{
				return xDeviceID;
			}
			set
			{
				VariousFunctions.xSetByteArray(ref xDeviceID, value);
			}
		}

		public string Description
		{
			get
			{
				return xDescriptions[(uint)xCurrent];
			}
			set
			{
				if (value.Length > 128)
				{
					value = value.Substring(0, 128);
				}
				xDescriptions[(uint)xCurrent] = value;
			}
		}

		public string Title_Display
		{
			get
			{
				return xTitles[(uint)xCurrent];
			}
			set
			{
				if (value.Length > 128)
				{
					value = value.Substring(0, 128);
				}
				xTitles[(uint)xCurrent] = value;
			}
		}

		public string Title_Package
		{
			get
			{
				return xTitle;
			}
			set
			{
				if (value.Length > 64)
				{
					value = value.Substring(0, 64);
				}
				xTitle = value;
			}
		}

		public string Publisher
		{
			get
			{
				return xPublisher;
			}
			set
			{
				if (value.Length > 64)
				{
					value = value.Substring(0, 64);
				}
				xPublisher = value;
			}
		}

		public Image ContentImage
		{
			get
			{
				return ContentImageBinary.BytesToImage();
			}
			set
			{
				byte[] array = value.ImageToBytes(ImageFormat.Png);
				if (array.Length <= 16384)
				{
					xContentImage = array;
				}
			}
		}

		public Image PackageImage
		{
			get
			{
				return PackageImageBinary.BytesToImage();
			}
			set
			{
				byte[] array = value.ImageToBytes(ImageFormat.Png);
				if (array.Length <= 16384)
				{
					xPackageImage = array;
				}
			}
		}

		public byte[] PackageImageBinary
		{
			get
			{
				return xPackageImage;
			}
			set
			{
				if (value.Length <= 16384)
				{
					xPackageImage = value;
				}
			}
		}

		public byte[] ContentImageBinary
		{
			get
			{
				return xContentImage;
			}
			set
			{
				if (value.Length <= 16384)
				{
					xContentImage = value;
				}
			}
		}

		private void read(DJsIO xIO, STFSPackage xPackage, PackageMagic MagicType)
		{
			xMagic = MagicType;
			xIO.Position = 556L;
			if (xPackage != null)
			{
				xPackage.AddToLog("Reading Liscenses");
			}
			xLisc = new List<STFSLicense>();
			for (int i = 0; i < 16; i++)
			{
				xLisc.Add(new STFSLicense(xIO.ReadInt64(), xIO.ReadInt32(), xIO.ReadInt32(), i == 0));
			}
			if (xPackage != null)
			{
				xPackage.AddToLog("Reading Package locks");
			}
			xIO.Position = 836L;
			if (xPackage != null)
			{
				xPackage.AddToLog("Reading Header Values");
			}
			xThisType = (PackageType)xIO.ReadUInt32();
			MetaDataVersion = xIO.ReadUInt32();
			xContentSize = xIO.ReadInt64();
			MediaID = xIO.ReadUInt32();
			Version_ = xIO.ReadUInt32();
			Version_Base = xIO.ReadUInt32();
			TitleID = xIO.ReadUInt32();
			Platform = xIO.ReadByte();
			ExecutableType = xIO.ReadByte();
			DiscNumber = xIO.ReadByte();
			DiscInSet = xIO.ReadByte();
			SaveGameID = xIO.ReadUInt32();
			SaveConsoleID = (long)xIO.ReadUInt40();
			ProfileID = xIO.ReadInt64();
			xIO.Position = 925L;
			DataFileCount = xIO.ReadUInt32();
			DataFileSize = xIO.ReadInt64();
			Reserved = xIO.ReadInt64();
			xSeriesID = xIO.ReadBytes(16);
			xSeasonID = xIO.ReadBytes(16);
			SeasonNumber = xIO.ReadUInt16();
			EpidsodeNumber = xIO.ReadUInt16();
			xIO.Position += 40L;
			xDeviceID = xIO.ReadBytes(20);
			for (int j = 0; j < 9; j++)
			{
				xTitles[j] = xIO.ReadString(StringForm.Unicode, 128).Replace("\0", "");
			}
			for (int k = 0; k < 9; k++)
			{
				xDescriptions[k] = xIO.ReadString(StringForm.Unicode, 128).Replace("\0", "");
			}
			xPublisher = xIO.ReadString(StringForm.Unicode, 64).Replace("\0", "");
			xTitle = xIO.ReadString(StringForm.Unicode, 64).Replace("\0", "");
			IDTransferByte = xIO.ReadByte();
			int num = xIO.ReadInt32();
			xIO.Position = 5914L;
			if (num < 16384)
			{
				xPackageImage = xIO.ReadBytes(num);
			}
			else
			{
				xPackageImage = xIO.ReadBytes(16384);
			}
			xIO.Position = 5910L;
			num = xIO.ReadInt32();
			xIO.Position = 22298L;
			if (num < 16384)
			{
				xContentImage = xIO.ReadBytes(num);
			}
			else
			{
				xContentImage = xIO.ReadBytes(16384);
			}
			xLoaded = true;
		}

		internal HeaderData(STFSPackage xPackage, PackageMagic MagicType)
		{
			read(xPackage.xIO, xPackage, MagicType);
		}

		public HeaderData()
		{
			xLoaded = true;
			for (int i = 0; i < 9; i++)
			{
				xTitles[i] = "";
				xDescriptions[i] = "";
			}
			xLisc.Add(new STFSLicense(-1L, 0, 0, true));
			for (int j = 0; j < 15; j++)
			{
				xLisc.Add(new STFSLicense(0L, 0, 0, false));
			}
			IDTransfer = TransferLock.AllowTransfer;
			xPackageImage = PublicResources.NoImage.ImageToBytes(ImageFormat.Png);
			xContentImage = xPackageImage;
		}

		internal HeaderData(DJsIO xIOIn, PackageMagic MagicType)
		{
			read(xIOIn, null, MagicType);
		}

		internal bool Write(ref DJsIO x)
		{
			if (!xLoaded)
			{
				return false;
			}
			try
			{
				if (x == null || !x.Accessed)
				{
					return false;
				}
				x.Position = 556L;
				foreach (STFSLicense item in xLisc)
				{
					x.Write(item.ID);
					x.Write(item.Var1);
					x.Write(item.Flags);
				}
				x.Position = 836L;
				x.Write((uint)xThisType);
				x.Write(MetaDataVersion);
				x.Write(xContentSize);
				x.Write(MediaID);
				x.Write(Version_);
				x.Write(Version_Base);
				x.Write(TitleID);
				x.Write(Platform);
				x.Write(ExecutableType);
				x.Write(DiscNumber);
				x.Write(DiscInSet);
				x.Write(SaveGameID);
				x.WriteUInt40((ulong)SaveConsoleID);
				x.Write(ProfileID);
				x.Position = 925L;
				x.Write(DataFileCount);
				x.Write(DataFileSize);
				x.Write(Reserved);
				x.Write(SeriesID);
				x.Write(SeasonID);
				x.Write(SeasonNumber);
				x.Write(EpidsodeNumber);
				x.Position += 40L;
				x.Write(xDeviceID);
				for (int i = 0; i < 9; i++)
				{
					x.Write(xTitles[i], StringForm.Unicode, 128, PadLocale.Right, '\0');
				}
				for (int j = 0; j < 9; j++)
				{
					x.Write(xDescriptions[j], StringForm.Unicode, 128, PadLocale.Right, '\0');
				}
				x.Write(xPublisher, StringForm.Unicode, 64, PadLocale.Right, '\0');
				x.Write(xTitle, StringForm.Unicode, 64, PadLocale.Right, '\0');
				x.Write(IDTransferByte);
				x.Write(xPackageImage.Length);
				x.Write(xContentImage.Length);
				x.Write(xPackageImage);
				x.Write(new byte[16384 - xPackageImage.Length]);
				x.Write(xContentImage);
				x.Write(new byte[16384 - xContentImage.Length]);
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal bool WriteText(ref DJsIO x)
		{
			if (!xLoaded || x == null || !x.Accessed)
			{
				return false;
			}
			try
			{
				x.Position = 0L;
				x.Write("Signature Type - " + xMagic.ToString() + Environment.NewLine);
				x.Write("Package Licences:" + Environment.NewLine);
				for (int i = 0; i < xLisc.Count; i++)
				{
					x.Write("License " + i + " ID: " + xLisc[i].ID.ToString("X") + Environment.NewLine);
					x.Write("License " + i + " Bits: " + xLisc[i].Var1.ToString("X") + Environment.NewLine);
					x.Write("License " + i + " Flags: " + xLisc[i].Flags.ToString("X") + Environment.NewLine);
				}
				x.Write("Package Type: " + xThisType.ToString() + Environment.NewLine);
				x.Write("Meta Data Version: " + MetaDataVersion + Environment.NewLine);
				x.Write("Recorded ContentSize: " + xContentSize + " bytes" + Environment.NewLine);
				x.Write("Media ID: " + MediaID + Environment.NewLine);
				x.Write("Version: " + Version_ + Environment.NewLine);
				x.Write("Version Base: " + Version_Base + Environment.NewLine);
				x.Write("Title ID: " + TitleID.ToString("X2") + Environment.NewLine);
				x.Write("Platform: " + Platform + Environment.NewLine);
				x.Write("Executable Type: " + ExecutableType + Environment.NewLine);
				x.Write("Disc Number: " + DiscNumber + Environment.NewLine);
				x.Write("Disc In Set: " + DiscInSet + Environment.NewLine);
				x.Write("Save Game ID: " + SaveGameID + Environment.NewLine);
				x.Write("Creator's Console ID: " + xSaveConsoleID.ToString("X2") + Environment.NewLine);
				x.Write("Creator's Profile ID: " + ProfileID.ToString("X2") + Environment.NewLine);
				x.Write("Data File Count: " + DataFileCount + Environment.NewLine);
				x.Write("Data File Size: " + DataFileSize + Environment.NewLine);
				x.Write("Series ID: " + SeriesID.HexString() + Environment.NewLine);
				x.Write("Season ID: " + SeasonID.HexString() + Environment.NewLine);
				x.Write("Season Number: " + SeasonNumber + Environment.NewLine);
				x.Write("Epidsode Number: " + EpidsodeNumber + Environment.NewLine);
				x.Write("Device ID: " + xDeviceID.HexString() + Environment.NewLine);
				x.Write("Languages:" + Environment.NewLine);
				for (int j = 0; j < 9; j++)
				{
					x.Write(((Languages)j).ToString() + " Display Title and Description:" + Environment.NewLine);
					x.Write(xTitles[j] + Environment.NewLine);
					x.Write(xDescriptions[j] + Environment.NewLine);
				}
				x.Write("Publisher Name: " + xPublisher + Environment.NewLine);
				x.Write("Package Title: " + xTitle + Environment.NewLine);
				x.Write("Package Transfer Type: " + IDTransfer);
				x.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}

		public void SetLanguage(Languages xDesired)
		{
			xCurrent = xDesired;
		}

		public bool ClearLicenses()
		{
			if (!xLoaded)
			{
				return false;
			}
			foreach (STFSLicense item in xLisc)
			{
				item.Clear();
			}
			return true;
		}

		public bool MakeAnonymous()
		{
			if (!xLoaded)
			{
				return false;
			}
			try
			{
				xDeviceID = new byte[20];
				xSaveConsoleID = 0L;
				ProfileID = 0L;
				IDTransfer = TransferLock.AllowTransfer;
				ClearLicenses();
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal void SetSize(long x)
		{
			xContentSize = x;
		}

		public bool AddLicense(long ID, int Bits, int Flags)
		{
			for (int i = 0; i < 16; i++)
			{
				if (xLisc[i].xInt1 == 0 && xLisc[1].xInt2 == 0)
				{
					xLisc[i].xID = ID;
					xLisc[i].xInt1 = Bits;
					xLisc[i].xInt2 = Flags;
					return true;
				}
			}
			return false;
		}

		public bool UnlockDLC()
		{
			if (!xLoaded)
			{
				return false;
			}
			if (ClearLicenses())
			{
				return AddLicense(-1L, 0, 1);
			}
			return false;
		}
	}
}
