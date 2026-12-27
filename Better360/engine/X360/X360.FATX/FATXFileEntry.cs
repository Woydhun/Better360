using System;
using System.Collections.Generic;
using X360.IO;
using X360.IO.FATXExtensions;
using X360.Other;
using X360.Profile;
using X360.STFS;

namespace X360.FATX
{
	public sealed class FATXFileEntry : FATXEntry
	{
		internal FATXFileEntry(FATXEntry x, ref FATXDrive xdrive)
			: base(ref x, ref xdrive)
		{
		}

		public bool Inject(string FileIn)
		{
			if (xDrive.ActiveCheck())
			{
				return false;
			}
			DJsIO dJsIO = null;
			try
			{
				dJsIO = new DJsIO(FileIn, DJFileMode.Open, true);
			}
			catch
			{
				return xDrive.xActive = false;
			}
			if (dJsIO == null || !dJsIO.Accessed)
			{
				return xDrive.xActive = false;
			}
			try
			{
				bool flag3 = xInject(dJsIO);
				bool flag4 = (xDrive.xActive = false);
				return flag3 & !flag4;
			}
			catch
			{
				dJsIO.Close();
				return xDrive.xActive = false;
			}
		}

		internal bool xInject(DJsIO xIOIn)
		{
			List<uint> list = new List<uint>(Partition.xTable.GetBlocks(xStartBlock));
			if (list.Count == 0)
			{
				throw new Exception();
			}
			uint num = xIOIn.BlockCountFATX(Partition);
			if (list.Count < num)
			{
				uint[] newBlockChain = Partition.xTable.GetNewBlockChain((uint)(num - list.Count), 1u);
				if (newBlockChain.Length == 0)
				{
					throw new Exception();
				}
				list.AddRange(newBlockChain);
				uint[] xChain = list.ToArray();
				if (!Partition.xTable.WriteChain(ref xChain))
				{
					throw new Exception();
				}
			}
			else if (list.Count > num)
			{
				uint[] xChain2 = new uint[list.Count - num];
				for (uint num2 = num; num2 < list.Count; num2++)
				{
					xChain2[num2] = num2;
					list.RemoveAt((int)num2--);
				}
				if (!Partition.xTable.DC(ref xChain2))
				{
					throw new Exception();
				}
			}
			xIOIn.Position = 0L;
			xDrive.GetIO();
			foreach (uint item in list)
			{
				xDrive.xIO.Position = Partition.BlockToOffset(item);
				xDrive.xIO.Write(xIOIn.ReadBytes(Partition.xBlockSize));
			}
			if ((xSize == 0 || (xSize - 1) / Partition.xBlockSize + 1 != (int)num) && !Partition.WriteAllocTable())
			{
				throw new Exception();
			}
			xSize = (int)xIOIn.Length;
			xIOIn.Close();
			return xWriteEntry();
		}

		public bool Replace(string FileIn)
		{
			if (xDrive.ActiveCheck())
			{
				return false;
			}
			DJsIO dJsIO = null;
			try
			{
				dJsIO = new DJsIO(FileIn, DJFileMode.Open, true);
			}
			catch
			{
				return xDrive.xActive = false;
			}
			if (dJsIO == null || !dJsIO.Accessed)
			{
				return xDrive.xActive = false;
			}
			bool flag3 = xReplace(dJsIO);
			bool flag4 = (xDrive.xActive = false);
			return flag3 & !flag4;
		}

		internal bool xReplace(DJsIO xIOIn)
		{
			uint num = xStartBlock;
			int num2 = xSize;
			try
			{
				uint[] xChain = Partition.xTable.GetBlocks(xStartBlock);
				uint[] xChain2 = Partition.xTable.GetNewBlockChain(xIOIn.BlockCountFATX(Partition), 1u);
				if (xChain2.Length == 0)
				{
					throw new Exception();
				}
				if (!Partition.xTable.WriteChain(ref xChain2))
				{
					throw new Exception();
				}
				if (!Partition.xTable.DC(ref xChain))
				{
					throw new Exception();
				}
				xIOIn.Position = 0L;
				xDrive.GetIO();
				if (!Partition.WriteFile(xChain2, ref xIOIn))
				{
					throw new Exception();
				}
				if (!Partition.WriteAllocTable())
				{
					throw new Exception();
				}
				xStartBlock = xChain2[0];
				xSize = (int)xIOIn.Length;
				xIOIn.Close();
				return xWriteEntry();
			}
			catch
			{
				xIOIn.Close();
				xStartBlock = num;
				xSize = num2;
				return false;
			}
		}

		public bool Delete()
		{
			if (xDrive.ActiveCheck())
			{
				return false;
			}
			try
			{
				uint[] xChain = Partition.xTable.GetBlocks(xStartBlock);
				if (xChain.Length == 0 || !Partition.xTable.DC(ref xChain) || !Partition.WriteAllocTable())
				{
					return xDrive.xActive = false;
				}
				xNLen = 229;
				if (!xWriteEntry())
				{
					return xDrive.xActive = false;
				}
				bool flag3 = (xDrive.xActive = false);
				return !flag3;
			}
			catch
			{
				return xDrive.xActive = false;
			}
		}

		internal bool xExtract(ref DJsIO xIOOut)
		{
			try
			{
				xIOOut.Position = 0L;
				uint[] blocks = Partition.xTable.GetBlocks(xStartBlock);
				uint num = (uint)((xSize - 1) / Partition.xBlockSize + 1);
				if (blocks.Length < num)
				{
					return false;
				}
				xDrive.GetIO();
				for (uint num2 = 0u; num2 < num - 1; num2++)
				{
					xDrive.xIO.Position = Partition.BlockToOffset(blocks[num2]);
					xIOOut.Write(xDrive.xIO.ReadBytes(Partition.xBlockSize));
				}
				int num3 = (xSize - 1) % Partition.xBlockSize + 1;
				xDrive.xIO.Position = Partition.BlockToOffset(blocks[num - 1]);
				xIOOut.Write(xDrive.xIO.ReadBytes(num3));
				xIOOut.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool Extract(string OutLocation)
		{
			if (xDrive.ActiveCheck())
			{
				return false;
			}
			bool flag = false;
			DJsIO xIOOut = new DJsIO(true);
			try
			{
				flag = xExtract(ref xIOOut);
				xIOOut.Close();
				if (flag)
				{
					flag = VariousFunctions.MoveFile(xIOOut.FileNameLong, OutLocation);
				}
			}
			catch
			{
				xIOOut.Close();
				flag = false;
			}
			VariousFunctions.DeleteFile(xIOOut.FileNameLong);
			xDrive.xActive = false;
			return flag;
		}

		public string GetSTFSName()
		{
			if (xDrive.ActiveCheck())
			{
				return null;
			}
			string result = null;
			try
			{
				if (xSize < 1280)
				{
					throw new Exception();
				}
				xDrive.GetIO();
				uint[] xBlocks = Partition.xTable.GetBlocks(xStartBlock);
				if (xBlocks.Length == 0)
				{
					throw new Exception();
				}
				xDrive.xActive = false;
				FATXStreamIO fATXStreamIO = new FATXStreamIO(this, ref xBlocks, true);
				uint num = fATXStreamIO.ReadUInt32();
				if (num != 1129270816 && num != 1279874629 && num != 1346982483)
				{
					throw new Exception();
				}
				fATXStreamIO.Position = 1041L;
				result = fATXStreamIO.ReadString(StringForm.Unicode, 128);
				fATXStreamIO.Position = 832L;
				byte b = (byte)(((fATXStreamIO.ReadUInt32() + 4095) & 0xF000) >> 12);
				if (fATXStreamIO.ReadUInt32() != 65536)
				{
					throw new Exception();
				}
				fATXStreamIO.Position = 889L;
				if (fATXStreamIO.ReadByte() != 36 || fATXStreamIO.ReadByte() != 0)
				{
					throw new Exception();
				}
				byte b2 = (byte)(fATXStreamIO.ReadByte() & 3);
				byte[] xDescriptor = fATXStreamIO.ReadBytes(5);
				switch (b2)
				{
				case 0:
				case 2:
					if (b != 10)
					{
						throw new Exception();
					}
					break;
				case 1:
					if (b != 11)
					{
						throw new Exception();
					}
					break;
				default:
					throw new Exception();
				}
				fATXStreamIO.Position = 917L;
				STFSDescriptor sTFSDescriptor = new STFSDescriptor(xDescriptor, fATXStreamIO.ReadUInt32(), fATXStreamIO.ReadUInt32(), b2);
				int num2 = (int)sTFSDescriptor.GenerateDataOffset(sTFSDescriptor.DirectoryBlock);
				uint num3 = sTFSDescriptor.DirectoryBlock;
				while (num2 != -1)
				{
					for (int i = 0; i < 64; i++)
					{
						if (num2 == -1)
						{
							break;
						}
						fATXStreamIO.Position = num2 + 40 + 64 * i;
						byte b3 = (byte)(fATXStreamIO.ReadByte() & 0x3F);
						if (b3 > 40)
						{
							b3 = 40;
						}
						fATXStreamIO.Position = num2 + 64 * i;
						if (fATXStreamIO.ReadString(StringForm.ASCII, b3) == "Account")
						{
							fATXStreamIO.Position = num2 + 64 * i + 47;
							List<byte> list = new List<byte>(fATXStreamIO.ReadBytes(3));
							list.Add(0);
							num3 = BitConv.ToUInt32(list.ToArray(), false);
							num2 = -1;
						}
					}
					if (num2 != -1)
					{
						byte b4 = sTFSDescriptor.TopRecord.Index;
						if (sTFSDescriptor.BlockCount >= Constants.BlockLevel[1])
						{
							fATXStreamIO.Position = (int)sTFSDescriptor.GenerateHashOffset(num3, TreeLevel.L2) + 20 + (b4 << 12);
							b4 = (byte)((fATXStreamIO.ReadByte() >> 6) & 1);
						}
						if (sTFSDescriptor.BlockCount >= Constants.BlockLevel[0])
						{
							fATXStreamIO.Position = (int)sTFSDescriptor.GenerateHashOffset(num3, TreeLevel.L1) + 20 + ((sTFSDescriptor.ThisType != STFSType.Type0) ? (b4 << 12) : 0);
							b4 = (byte)((fATXStreamIO.ReadByte() >> 6) & 1);
						}
						fATXStreamIO.Position = (int)sTFSDescriptor.GenerateHashOffset(num3, TreeLevel.L0) + 21 + ((sTFSDescriptor.ThisType != STFSType.Type0) ? (b4 << 12) : 0);
						List<byte> list2 = new List<byte>(fATXStreamIO.ReadBytes(3));
						list2.Reverse();
						list2.Insert(0, 3);
						num3 = BitConv.ToUInt32(list2.ToArray(), true);
						if (num3 == 16777215)
						{
							num2 = -1;
						}
					}
				}
				if (num3 == 16777215)
				{
					throw new Exception();
				}
				fATXStreamIO.Position = (int)sTFSDescriptor.GenerateDataOffset(num3);
				byte[] xIn = fATXStreamIO.ReadBytes(404);
				UserAccount userAccount = new UserAccount(new DJsIO(xIn, true), AccountType.Stock, false);
				if (!userAccount.Success)
				{
					userAccount = new UserAccount(new DJsIO(xIn, true), AccountType.Kits, false);
					if (!userAccount.Success)
					{
						throw new Exception();
					}
				}
				result = userAccount.GetGamertag();
				fATXStreamIO.Close();
				xDrive.xActive = false;
				return result;
			}
			catch
			{
				xDrive.xActive = false;
				return result;
			}
		}
	}
}
