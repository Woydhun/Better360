using System.Runtime.CompilerServices;

namespace X360.Profile
{
	public class XDBFEntry
	{
		[CompilerGenerated]
		internal int xOffset;

		[CompilerGenerated]
		private NameSpace xNS;

		[CompilerGenerated]
		internal int xSize;

		[CompilerGenerated]
		private long xID;

		[CompilerGenerated]
		internal GPD xRef;

		public int Offset
		{
			get
			{
				return xOffset + xRef.HeaderSize;
			}
		}

		public NameSpace NS
		{
			get
			{
				return xNS;
			}
		}

		public int Size
		{
			get
			{
				return xSize;
			}
		}

		public long ID
		{
			get
			{
				return xID;
			}
		}

		internal bool Valid
		{
			get
			{
				return xRef != null;
			}
		}

		internal XDBFEntry(GPD GPDRef)
		{
			xRef = GPDRef;
			xNS = (NameSpace)GPDRef.xIO.ReadUInt16();
			xID = GPDRef.xIO.ReadInt64();
			xOffset = GPDRef.xIO.ReadInt32();
			xSize = GPDRef.xIO.ReadInt32();
		}

		internal XDBFEntry(NameSpace ns, long id, int offset, int size, GPD xGPDRef)
		{
			if (xGPDRef.xEntryMax != xGPDRef.xEntryCurrent || xRef.IncreaseXDBFCount())
			{
				xNS = ns;
				xID = id;
				xOffset = offset;
				xSize = size;
				xRef = xGPDRef;
			}
		}

		internal XDBFEntry(XDBFEntry xCopy)
		{
			xOffset = xCopy.xOffset;
			xSize = xCopy.xSize;
			xNS = xCopy.xNS;
			xID = xCopy.xID;
			xRef = xCopy.xRef;
		}
	}
}
