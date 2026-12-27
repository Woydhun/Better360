using System.Diagnostics;

namespace X360.IO
{
	[DebuggerStepThrough]
	public struct DiskGeometry
	{
		private long cylinders;

		private uint mediaType;

		private uint tracksPerCylinder;

		private uint sectorsPerTrack;

		private uint bytesPerSector;

		public uint BytesPerSector
		{
			get
			{
				return bytesPerSector;
			}
		}

		public long DiskSize
		{
			get
			{
				return cylinders * tracksPerCylinder * sectorsPerTrack * bytesPerSector;
			}
		}
	}
}
