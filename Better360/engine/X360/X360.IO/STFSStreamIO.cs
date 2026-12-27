using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using X360.STFS;

namespace X360.IO
{
	[DebuggerStepThrough]
	public sealed class STFSStreamIO : DJsIO
	{
		[CompilerGenerated]
		internal FileEntry xFileEnt;

		[CompilerGenerated]
		private int pos;

		[CompilerGenerated]
		private int idx;

		[CompilerGenerated]
		private bool accessed;

		[CompilerGenerated]
		internal STFSPackage xRef
		{
			get
			{
				return xFileEnt.xPackage;
			}
		}

		private DJsIO xIO
		{
			get
			{
				return xRef.xIO;
			}
		}

		public override long Position
		{
			get
			{
				return pos;
			}
			set
			{
				if (xRef != null && value != pos)
				{
					int num = (int)(value / 4096);
					if (xFileEnt.xBlocks.Length < idx)
					{
						throw IOExcepts.PositionError;
					}
					int num2 = (int)(value % 4096);
					if (num * 4096 + num2 > Length)
					{
						throw IOExcepts.PositionError;
					}
					if (idx != num)
					{
						idx = num;
						xRef.xIO.Position = xRef.GenerateDataOffset(xFileEnt.xBlocks[idx].ThisBlock);
					}
					xRef.xIO.Position = (xRef.xIO.Position & 0x7FFFFFFFFFFFF000L) + num2;
					pos = (int)value;
				}
			}
		}

		public override long Length
		{
			get
			{
				return xFileEnt.Size;
			}
		}

		internal STFSStreamIO(FileEntry Instance, bool BigEndian)
		{
			xFileEnt = Instance;
			if (xRef.xActive)
			{
				throw IOExcepts.AccessError;
			}
			xFile = Instance.GetPath();
			XSetStrings();
			xThisData = DataType.Real;
			IsBigEndian = BigEndian;
			accessed = true;
			Position = 0L;
		}

		public override byte[] ReadBytes(int xSize)
		{
			byte[] array = new byte[xSize];
			for (long num = 0L; num < xSize; num++)
			{
				array[num] = xIO.ReadByte();
				Position = pos + 1;
			}
			return array;
		}

		public override void Write(byte[] xIn)
		{
			if (pos + xIn.Length >= xFileEnt.Size)
			{
				throw IOExcepts.PositionError;
			}
			foreach (byte xIn2 in xIn)
			{
				xIO.Write(xIn2);
			}
		}

		public override bool Close()
		{
			xRef.xActive = false;
			accessed = false;
			return true;
		}

		public override bool Dispose()
		{
			Close();
			xFileEnt = null;
			return true;
		}

		public override Stream GrabStream()
		{
			return null;
		}

		public override bool SetLength(long xLen)
		{
			return false;
		}

		protected override bool GetAccessed()
		{
			return accessed;
		}

		public override bool OpenAgain()
		{
			return false;
		}
	}
}
