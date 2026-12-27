using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using X360.Other;

namespace X360.IO
{
	[DebuggerStepThrough]
	public class DJsIO
	{
		[CompilerGenerated]
		protected DataType xThisData;

		[CompilerGenerated]
		protected internal string xFile = "Null";

		[CompilerGenerated]
		protected internal Stream xStream;

		[CompilerGenerated]
		private int[] txtidx;

		public bool Accessed
		{
			get
			{
				return GetAccessed();
			}
		}

		public string FileNameShort
		{
			get
			{
				if (txtidx == null || txtidx[0] == -1)
				{
					return null;
				}
				return xFile.Substring(txtidx[0] + 1);
			}
		}

		public string FilePath
		{
			get
			{
				if (txtidx == null || txtidx[0] == -1)
				{
					return null;
				}
				return xFile.Substring(0, txtidx[0] + 1);
			}
		}

		public string FileNameLong
		{
			get
			{
				return xFile;
			}
		}

		public string FileExtension
		{
			get
			{
				if (txtidx == null || txtidx[0] == -1)
				{
					return null;
				}
				if (txtidx[1] < txtidx[0])
				{
					return "";
				}
				return xFile.Substring(txtidx[1] + 1);
			}
		}

		[CompilerGenerated]
		public bool IsBigEndian { get; set; }

		[CompilerGenerated]
		public DataType IOType
		{
			get
			{
				return xThisData;
			}
		}

		public virtual long Length
		{
			get
			{
				try
				{
					return xStream.Length;
				}
				catch (Exception ex)
				{
					throw ex;
				}
			}
		}

		public string LengthFriendly
		{
			get
			{
				return VariousFunctions.GetFriendlySize(Length);
			}
		}

		public virtual long Position
		{
			get
			{
				return xStream.Position;
			}
			set
			{
				try
				{
					if (value != xStream.Position)
					{
						xStream.Seek(value, SeekOrigin.Begin);
					}
				}
				catch (Exception ex)
				{
					throw ex;
				}
			}
		}

		protected void XSetStrings()
		{
			if (xThisData == DataType.File)
			{
				txtidx = new int[2];
				txtidx[0] = xFile.LastIndexOfAny(new char[2] { '/', '\\' });
				txtidx[1] = xFile.LastIndexOf('.');
			}
		}

		private void XSetStream(DJFileMode xftype)
		{
			try
			{
				xStream = ((xftype == DJFileMode.Create) ? File.Create(xFile) : new FileStream(xFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None));
				xThisData = DataType.File;
				XSetStrings();
			}
			catch (Exception ex)
			{
				xStream = null;
				throw ex;
			}
		}

		public DJsIO(string xFileIn, DJFileMode xType, bool BigEndian)
		{
			IsBigEndian = BigEndian;
			xFile = xFileIn;
			XSetStream(xType);
		}

		public DJsIO(DJFileMode xType, string xTitle, string xFilter, bool BigEndian)
		{
			IsBigEndian = BigEndian;
			xTitle = xTitle.Replace("\0", "");
			xFilter = xFilter.Replace("\0", "");
			if (xType == DJFileMode.Open)
			{
				OpenFileDialog xOFD = new OpenFileDialog();
				if (xTitle != null)
				{
					xOFD.Title = xTitle;
				}
				if (xFilter != null)
				{
					xOFD.Filter = xFilter;
				}
				xImp2(ref xOFD);
			}
			else
			{
				SaveFileDialog xSFD = new SaveFileDialog();
				if (xTitle != null)
				{
					xSFD.Title = xTitle;
				}
				if (xFilter != null)
				{
					xSFD.Filter = xFilter;
				}
				xImp1(ref xSFD);
			}
		}

		private void xImp1(ref SaveFileDialog xSFD)
		{
			if (xSFD.ShowDialog() == DialogResult.OK)
			{
				xSFD.AddExtension = true;
				xFile = xSFD.FileName;
				XSetStream(DJFileMode.Create);
			}
		}

		private void xImp2(ref OpenFileDialog xOFD)
		{
			if (xOFD.ShowDialog() == DialogResult.OK)
			{
				xOFD.AddExtension = true;
				xFile = xOFD.FileName;
				XSetStream(DJFileMode.Open);
			}
		}

		public DJsIO(ref SaveFileDialog xSFDin, bool BigEndian)
		{
			IsBigEndian = BigEndian;
			xImp1(ref xSFDin);
		}

		public DJsIO(ref OpenFileDialog xOFD, bool BigEndian)
		{
			IsBigEndian = BigEndian;
			xImp2(ref xOFD);
		}

		public DJsIO(Stream ImportGeneric, bool BigEndian)
		{
			IsBigEndian = BigEndian;
			if (ImportGeneric.GetType() == typeof(FileStream))
			{
				xFile = ((FileStream)ImportGeneric).Name;
				XSetStrings();
				xThisData = DataType.File;
			}
			else
			{
				xThisData = DataType.None;
			}
			xStream = ImportGeneric;
		}

		public DJsIO(byte[] xIn, bool BigEndian)
		{
			IsBigEndian = BigEndian;
			try
			{
				MemoryStream memoryStream = new MemoryStream(xIn);
				xStream = memoryStream;
				xThisData = DataType.Memory;
			}
			catch
			{
				try
				{
					xStream.Close();
				}
				catch
				{
				}
				xStream = null;
			}
		}

		public DJsIO(long ArraySize, bool BigEndian)
		{
			try
			{
				IsBigEndian = BigEndian;
				byte[] buffer = new byte[ArraySize];
				MemoryStream memoryStream = new MemoryStream(buffer);
				xStream = memoryStream;
				xThisData = DataType.Memory;
			}
			catch
			{
				try
				{
					xStream.Close();
				}
				catch
				{
				}
				xStream = null;
			}
		}

		public DJsIO(bool BigEndian)
		{
			IsBigEndian = BigEndian;
			xFile = string.Copy(VariousFunctions.GetTempFileLocale());
			XSetStream(DJFileMode.Create);
		}

		protected DJsIO()
		{
		}

		public virtual byte[] ReadBytes(int xSize)
		{
			try
			{
				if (Position >= Length)
				{
					throw IOExcepts.PositionError;
				}
				if (xSize == 0)
				{
					return new byte[0];
				}
				byte[] array = new byte[xSize];
				xStream.Read(array, 0, xSize);
				return array;
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		internal byte[] unbufferedread(int xSize)
		{
			try
			{
				byte[] array = new byte[xSize];
				xStream.Read(array, 0, xSize);
				return array;
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public short ReadInt16()
		{
			try
			{
				return ReadInt16(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public short ReadInt16(bool BigEndian)
		{
			try
			{
				byte[] value = ReadBytes(2);
				return BitConv.ToInt16(value, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public uint ReadUInt24()
		{
			try
			{
				return ReadUInt24(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public uint ReadUInt24(bool BigEndian)
		{
			try
			{
				byte[] array = ReadBytes(3);
				if (BigEndian)
				{
					array.EndianConvert();
				}
				return (uint)((array[2] << 16) | (array[1] << 8) | array[0]);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ulong ReadUInt40()
		{
			try
			{
				return ReadUInt40(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ulong ReadUInt40(bool BigEndian)
		{
			try
			{
				byte[] array = ReadBytes(5);
				if (BigEndian)
				{
					array.EndianConvert();
				}
				return ((ulong)array[4] << 32) | ((ulong)array[3] << 24) | ((ulong)array[2] << 16) | ((ulong)array[1] << 8) | array[0];
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ulong ReadUInt48()
		{
			try
			{
				return ReadUInt48(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ulong ReadUInt48(bool BigEndian)
		{
			try
			{
				byte[] array = ReadBytes(6);
				if (BigEndian)
				{
					array.EndianConvert();
				}
				return ((ulong)array[5] << 40) | ((ulong)array[4] << 32) | ((ulong)array[3] << 24) | ((ulong)array[2] << 16) | ((ulong)array[1] << 8) | array[0];
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ulong ReadUInt56()
		{
			try
			{
				return ReadUInt56(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ulong ReadUInt56(bool BigEndian)
		{
			try
			{
				byte[] array = ReadBytes(7);
				if (BigEndian)
				{
					array.EndianConvert();
				}
				return ((ulong)array[6] << 48) | ((ulong)array[5] << 40) | ((ulong)array[4] << 32) | ((ulong)array[3] << 24) | ((ulong)array[2] << 16) | ((ulong)array[1] << 8) | array[0];
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public int ReadInt32()
		{
			try
			{
				return ReadInt32(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public int ReadInt32(bool BigEndian)
		{
			try
			{
				byte[] value = ReadBytes(4);
				return BitConv.ToInt32(value, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public long ReadInt64()
		{
			try
			{
				return ReadInt64(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public long ReadInt64(bool BigEndian)
		{
			try
			{
				byte[] value = ReadBytes(8);
				return BitConv.ToInt64(value, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public byte ReadByte()
		{
			try
			{
				return ReadBytes(1)[0];
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public sbyte ReadSByte()
		{
			try
			{
				return (sbyte)ReadBytes(1)[0];
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public float ReadSingle()
		{
			try
			{
				return ReadSingle(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public float ReadSingle(bool BigEndian)
		{
			try
			{
				byte[] value = ReadBytes(4);
				return BitConv.ToSingle(value, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public double ReadDouble()
		{
			try
			{
				return ReadDouble(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public double ReadDouble(bool BigEndian)
		{
			try
			{
				byte[] value = ReadBytes(8);
				return BitConv.ToDouble(value, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ushort ReadUInt16()
		{
			try
			{
				return ReadUInt16(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ushort ReadUInt16(bool BigEndian)
		{
			try
			{
				byte[] value = ReadBytes(2);
				return BitConv.ToUInt16(value, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public uint ReadUInt32()
		{
			try
			{
				return ReadUInt32(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public uint ReadUInt32(bool BigEndian)
		{
			try
			{
				byte[] value = ReadBytes(4);
				return BitConv.ToUInt32(value, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ulong ReadUInt64()
		{
			try
			{
				return ReadUInt64(IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public ulong ReadUInt64(bool BigEndian)
		{
			try
			{
				byte[] value = ReadBytes(8);
				return BitConv.ToUInt64(value, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public bool ReadBool()
		{
			try
			{
				return (ReadByte() & 1) == 1;
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadLine()
		{
			try
			{
				return ReadLine(StringForm.ASCII, 10, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadLine(byte BreakType)
		{
			try
			{
				return ReadLine(StringForm.ASCII, BreakType, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadLine(StringForm xType)
		{
			try
			{
				return ReadLine(xType, 10, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadLine(StringForm xType, bool BigEndian)
		{
			try
			{
				return ReadLine(xType, 10, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadLine(StringForm xType, short BreakIndicator, bool BigEndian)
		{
			try
			{
				List<byte> list = new List<byte>();
				if (xType == StringForm.Unicode)
				{
					if (Position >= Length - 1)
					{
						return "";
					}
					byte[] array = ReadBytes(2);
					while (array[0] != BreakIndicator)
					{
						try
						{
							list.AddRange(array);
							array = ReadBytes(2);
						}
						catch
						{
							break;
						}
					}
					if (BigEndian)
					{
						return Encoding.BigEndianUnicode.GetString(list.ToArray());
					}
					return Encoding.Unicode.GetString(list.ToArray());
				}
				if (Position >= Length)
				{
					return "";
				}
				byte b = ReadByte();
				while (b != (byte)BreakIndicator)
				{
					try
					{
						list.Add(b);
						b = ReadByte();
					}
					catch
					{
						break;
					}
				}
				return Encoding.ASCII.GetString(list.ToArray()).Replace('\0'.ToString(), "");
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadString(StringForm xStringType)
		{
			try
			{
				return ReadString(xStringType, 0, StringRead.ToNull, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadString(StringForm xStringType, bool BigEndian)
		{
			try
			{
				return ReadString(xStringType, 0, StringRead.ToNull, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadString(StringForm xStringType, int xStringSize)
		{
			try
			{
				return ReadString(xStringType, xStringSize, StringRead.Defined, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadString(StringForm xStringType, int xStringSize, bool BigEndian)
		{
			try
			{
				return ReadString(xStringType, xStringSize, StringRead.Defined, BigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadString(StringForm xStringType, int xStringSize, StringRead xRead)
		{
			try
			{
				return ReadString(xStringType, xStringSize, xRead, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadString(StringForm xStringType, int xStringSize, StringRead xRead, bool BigEndian)
		{
			if (!Enum.IsDefined(typeof(StringForm), xStringType) || !Enum.IsDefined(typeof(StringRead), xRead))
			{
				throw new Exception("Invalid parameters");
			}
			try
			{
				switch (xRead)
				{
				case StringRead.ToNull:
				{
					if (Position >= Length - 1)
					{
						return "";
					}
					List<byte> list2 = new List<byte>();
					if (xStringType == StringForm.Unicode)
					{
						byte[] array = ReadBytes(2);
						int num = 0;
						while ((xStringSize == 0 || num < xStringSize) && (array[0] != 0 || array[1] != 0))
						{
							try
							{
								list2.AddRange(array);
								array = ReadBytes(2);
							}
							catch
							{
								break;
							}
						}
						if (BigEndian)
						{
							return Encoding.BigEndianUnicode.GetString(list2.ToArray()).Replace('\0'.ToString(), "");
						}
						return Encoding.Unicode.GetString(list2.ToArray()).Replace('\0'.ToString(), "");
					}
					if (Position >= Length)
					{
						return "";
					}
					byte b2 = ReadByte();
					for (int j = 0; xStringSize == 0 || j < xStringSize; j++)
					{
						if (b2 == 0)
						{
							break;
						}
						try
						{
							list2.Add(b2);
							b2 = ReadByte();
						}
						catch
						{
							break;
						}
					}
					return Encoding.ASCII.GetString(list2.ToArray()).Replace('\0'.ToString(), "");
				}
				case StringRead.PrecedingLength:
				{
					List<byte> list = new List<byte>();
					byte b = ReadByte();
					for (int i = 0; i < b; i++)
					{
						if (xStringType == StringForm.ASCII)
						{
							list.AddRange(ReadBytes(2));
						}
						else
						{
							list.Add(ReadByte());
						}
					}
					if (xStringType == StringForm.ASCII)
					{
						return Encoding.ASCII.GetString(list.ToArray()).Replace('\0'.ToString(), "");
					}
					if (BigEndian)
					{
						return Encoding.BigEndianUnicode.GetString(list.ToArray()).Replace('\0'.ToString(), "");
					}
					return Encoding.Unicode.GetString(list.ToArray()).Replace('\0'.ToString(), "");
				}
				default:
				{
					byte[] bytes = ReadBytes((int)xStringType * xStringSize);
					if (xStringType == StringForm.ASCII)
					{
						return Encoding.ASCII.GetString(bytes).Replace('\0'.ToString(), "");
					}
					if (BigEndian)
					{
						return Encoding.BigEndianUnicode.GetString(bytes).Replace('\0'.ToString(), "");
					}
					return Encoding.Unicode.GetString(bytes).Replace('\0'.ToString(), "");
				}
				}
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public string ReadHexString(int xLength)
		{
			try
			{
				return ReadBytes(xLength).HexString();
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public DateTime ReadFileTime()
		{
			try
			{
				return DateTime.FromFileTime(ReadInt64());
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public virtual byte[] ReadStream()
		{
			try
			{
				byte[] array = new byte[Length];
				long position = Position;
				Position = 0L;
				for (long num = 0L; num < array.Length; num++)
				{
					array[num] = ReadByte();
				}
				Position = position;
				return array;
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public virtual void Write(byte[] xIn)
		{
			try
			{
				if (xThisData == DataType.Real)
				{
					foreach (byte xIn2 in xIn)
					{
						Write(xIn2);
					}
				}
				else if (xThisData != DataType.Drive)
				{
					xStream.Write(xIn, 0, xIn.Length);
				}
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		internal void unbufferedwrite(byte[] xIn)
		{
			try
			{
				xStream.Write(xIn, 0, xIn.Length);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(short xIn)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, IsBigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(short xIn, bool BigEndian)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, BigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(int xIn)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, IsBigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(int xIn, bool BigEndian)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, BigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(long xIn)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, IsBigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(long xIn, bool BigEndian)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, BigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(ushort xIn)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, IsBigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(ushort xIn, bool BigEndian)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, BigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(uint xIn)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, IsBigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(uint xIn, bool BigEndian)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, BigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(ulong xIn)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, IsBigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(ulong xIn, bool BigEndian)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, BigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(float xIn)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, IsBigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(float xIn, bool BigEndian)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, BigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(double xIn)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, IsBigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(double xIn, bool BigEndian)
		{
			try
			{
				Write(BitConv.GetBytes(xIn, BigEndian));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(sbyte xIn)
		{
			Write((byte)xIn);
		}

		public void Write(bool xIn)
		{
			try
			{
				Write((byte)(xIn ? 1u : 0u));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void WriteUInt24(uint xIn)
		{
			try
			{
				WriteUInt24(xIn, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void WriteUInt24(uint xIn, bool BigEndian)
		{
			try
			{
				List<byte> list = BitConv.GetBytes(xIn, false).ToList();
				list.RemoveAt(3);
				if (BigEndian)
				{
					list.Reverse();
				}
				Write(list.ToArray());
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void WriteUInt40(ulong xIn)
		{
			try
			{
				WriteUInt40(xIn, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void WriteUInt40(ulong xIn, bool BigEndian)
		{
			try
			{
				List<byte> list = BitConv.GetBytes(xIn, false).ToList();
				list.RemoveAt(5);
				list.RemoveAt(5);
				list.RemoveAt(5);
				if (BigEndian)
				{
					list.Reverse();
				}
				Write(list.ToArray());
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void WriteUInt48(ulong xIn)
		{
			try
			{
				WriteUInt48(xIn, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void WriteUInt48(ulong xIn, bool BigEndian)
		{
			try
			{
				List<byte> list = BitConv.GetBytes(xIn, false).ToList();
				list.RemoveAt(6);
				list.RemoveAt(6);
				if (BigEndian)
				{
					list.Reverse();
				}
				Write(list.ToArray());
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void WriteUInt56(ulong xIn)
		{
			try
			{
				WriteUInt56(xIn, IsBigEndian);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void WriteUInt56(ulong xIn, bool BigEndian)
		{
			try
			{
				List<byte> list = BitConv.GetBytes(xIn, BigEndian).ToList();
				list.RemoveAt(7);
				if (BigEndian)
				{
					list.Reverse();
				}
				Write(list.ToArray());
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(string xIn)
		{
			try
			{
				Write(Encoding.ASCII.GetBytes(xIn.ToCharArray()));
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(string xIn, StringForm xType)
		{
			try
			{
				if (xType == StringForm.ASCII)
				{
					Write(xIn);
				}
				else if (IsBigEndian)
				{
					Write(Encoding.BigEndianUnicode.GetBytes(xIn.ToCharArray()));
				}
				else
				{
					Write(Encoding.Unicode.GetBytes(xIn.ToCharArray()));
				}
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(string xIn, StringForm xType, int xDesiredSize, PadLocale xPadLocale, char PadChar)
		{
			if (!Enum.IsDefined(typeof(StringForm), xType) || !Enum.IsDefined(typeof(PadLocale), xPadLocale))
			{
				throw new Exception("Invalid Parameters");
			}
			try
			{
				xIn = ((xPadLocale != PadLocale.Right) ? xIn.PadLeft(xDesiredSize, PadChar) : xIn.PadRight(xDesiredSize, PadChar));
				switch (xType)
				{
				case StringForm.ASCII:
					Write(Encoding.ASCII.GetBytes(xIn.ToCharArray()));
					break;
				case StringForm.Unicode:
					if (IsBigEndian)
					{
						Write(Encoding.BigEndianUnicode.GetBytes(xIn.ToCharArray()));
					}
					else
					{
						Write(Encoding.Unicode.GetBytes(xIn.ToCharArray()));
					}
					break;
				}
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void WriteHexString(string xIn)
		{
			try
			{
				Write(xIn.HexToBytes());
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public void Write(byte xIn)
		{
			Write(new byte[1] { xIn });
		}

		public void WriteFileTime(DateTime xIn)
		{
			try
			{
				Write(xIn.ToFileTime());
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public virtual void Flush()
		{
			try
			{
				if (xThisData == DataType.File)
				{
					xStream.Flush();
				}
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public virtual bool Close()
		{
			if (Accessed)
			{
				try
				{
					xStream.Close();
				}
				catch
				{
					return false;
				}
			}
			return true;
		}

		public virtual bool Dispose()
		{
			return Dispose(false);
		}

		internal bool Dispose(bool DeleteFile)
		{
			if (!Close())
			{
				return false;
			}
			if (xThisData != DataType.Real)
			{
				try
				{
					xStream.Dispose();
				}
				catch
				{
					return false;
				}
				if (xThisData == DataType.File && DeleteFile)
				{
					VariousFunctions.DeleteFile(FileNameLong);
				}
			}
			xFile = null;
			txtidx = null;
			return true;
		}

		public virtual bool OpenAgain()
		{
			if (!Accessed)
			{
				if (xThisData == DataType.Real)
				{
					return false;
				}
				if (xThisData == DataType.File)
				{
					XSetStream(DJFileMode.Open);
				}
				else
				{
					DataType dataType = xThisData;
					int num = 3;
				}
			}
			return Accessed;
		}

		public virtual Stream GrabStream()
		{
			if (xThisData == DataType.Real)
			{
				return null;
			}
			return xStream;
		}

		public virtual bool SetLength(long xLen)
		{
			if (xThisData != DataType.File)
			{
				return false;
			}
			try
			{
				((FileStream)xStream).SetLength(xLen);
				return true;
			}
			catch
			{
				return false;
			}
		}

		protected virtual bool GetAccessed()
		{
			if (xStream.CanRead)
			{
				return xStream.CanWrite;
			}
			return false;
		}
	}
}
