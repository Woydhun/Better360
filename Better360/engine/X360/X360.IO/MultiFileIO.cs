using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;

namespace X360.IO
{
	[DebuggerStepThrough]
	public sealed class MultiFileIO : DJsIO
	{
		[CompilerGenerated]
		private List<DJsIO> xIOz;

		[CompilerGenerated]
		private long size;

		[CompilerGenerated]
		private int idx;

		[CompilerGenerated]
		private long fileloc;

		[CompilerGenerated]
		private DJsIO xIO
		{
			get
			{
				return xIOz[idx];
			}
		}

		public override long Position
		{
			get
			{
				return fileloc + xIO.Position;
			}
			set
			{
				if (Position == value && fileloc + xIO.Length != value)
				{
					return;
				}
				if (fileloc + xIO.Length > value)
				{
					long position = value - fileloc;
					xIO.Position = position;
					return;
				}
				int num = idx;
				if (value < fileloc)
				{
					num = 0;
				}
				for (int i = num; i < xIOz.Count; i++)
				{
					idx = i;
					if (fileloc + xIO.Length <= value)
					{
						fileloc += xIO.Length;
						continue;
					}
					long position2 = value - fileloc;
					xIO.Position = position2;
					break;
				}
			}
		}

		public override long Length
		{
			get
			{
				return size;
			}
		}

		public MultiFileIO(string[] Files, bool BigEndian)
		{
			if (Files == null || Files.Length == 0)
			{
				throw IOExcepts.MultiAccessError;
			}
			List<DJsIO> list = new List<DJsIO>();
			try
			{
				foreach (string xFileIn in Files)
				{
					list.Add(new DJsIO(xFileIn, DJFileMode.Open, BigEndian));
					if (!list[list.Count - 1].Accessed)
					{
						throw new Exception();
					}
					size += list[list.Count - 1].Length;
				}
				xIOz = list;
			}
			catch
			{
				foreach (DJsIO item in list)
				{
					item.Dispose();
				}
				throw IOExcepts.MultiAccessError;
			}
			xThisData = DataType.MultiFile;
		}

		public override byte[] ReadBytes(int xSize)
		{
			byte[] array = new byte[xSize];
			for (int i = 0; i < xSize; i++)
			{
				array[i] = xIO.ReadByte();
				Position = fileloc + xIO.Position;
			}
			return array;
		}

		public override void Write(byte[] xIn)
		{
			for (int i = 0; i < xIn.Length; i++)
			{
				byte b = xIn[i];
				Write(xIn);
			}
		}

		public override byte[] ReadStream()
		{
			return null;
		}

		public override bool SetLength(long xLen)
		{
			return false;
		}

		public override Stream GrabStream()
		{
			return null;
		}

		public override bool OpenAgain()
		{
			return Accessed;
		}

		protected override bool GetAccessed()
		{
			bool flag = xIOz != null;
			if (flag)
			{
				foreach (DJsIO item in xIOz)
				{
					flag &= item.Accessed;
				}
			}
			return flag;
		}

		public override void Flush()
		{
			foreach (DJsIO item in xIOz)
			{
				item.Flush();
			}
		}

		public override bool Close()
		{
			if (xIOz == null)
			{
				return true;
			}
			foreach (DJsIO item in xIOz)
			{
				item.Dispose();
			}
			return true;
		}

		public override bool Dispose()
		{
			Close();
			xIOz = null;
			return true;
		}
	}
}
