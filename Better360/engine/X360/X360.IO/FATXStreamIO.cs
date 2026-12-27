using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using X360.FATX;

namespace X360.IO
{
	[DebuggerStepThrough]
	public sealed class FATXStreamIO : DJsIO
	{
		[CompilerGenerated]
		private FATXFileEntry xEntry;

		[CompilerGenerated]
		private uint[] blocks;

		[CompilerGenerated]
		private long pos = long.MaxValue;

		[CompilerGenerated]
		private long pos1 = long.MaxValue;

		[CompilerGenerated]
		private bool accessed;

		private FATXDrive xDrive
		{
			get
			{
				return Partition.xdrive;
			}
		}

		private FATXPartition Partition
		{
			get
			{
				return xEntry.Partition;
			}
		}

		private DJsIO xIO
		{
			get
			{
				return xDrive.xIO;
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
				if (value > xEntry.Size)
				{
					throw IOExcepts.PositionError;
				}
				if (pos / Partition.xBlockSize != value / Partition.xBlockSize)
				{
					pos1 = Partition.BlockToOffset(blocks[value / Partition.xBlockSize]);
				}
				xIO.Position = pos1 + value % Partition.xBlockSize;
				pos = (int)value;
			}
		}

		public override long Length
		{
			get
			{
				return xEntry.Size;
			}
		}

		public FATXStreamIO(FATXFileEntry Instance, ref uint[] xBlocks, bool BigEndian)
		{
			xEntry = Instance;
			if (xDrive.xActive)
			{
				throw IOExcepts.AccessError;
			}
			xDrive.GetIO();
			blocks = xBlocks;
			accessed = true;
			xDrive.xActive = true;
			IsBigEndian = BigEndian;
			Position = 0L;
		}

		public override byte[] ReadBytes(int xSize)
		{
			byte[] array = new byte[xSize];
			for (int i = 0; i < xSize; i++)
			{
				array[i] = xIO.ReadByte();
				Position = pos + 1;
			}
			return array;
		}

		public override void Write(byte[] xIn)
		{
			if (Position + xIn.Length >= Length)
			{
				throw IOExcepts.PositionError;
			}
			foreach (byte xIn2 in xIn)
			{
				xIO.Write(xIn2);
				Position = pos + 1;
			}
		}

		public override bool Close()
		{
			accessed = false;
			xDrive.xActive = false;
			return true;
		}

		public override bool Dispose()
		{
			Close();
			xEntry = null;
			return true;
		}

		protected override bool GetAccessed()
		{
			return accessed;
		}

		public override Stream GrabStream()
		{
			return null;
		}

		public override bool OpenAgain()
		{
			return false;
		}

		public override bool SetLength(long xLen)
		{
			return false;
		}
	}
}
