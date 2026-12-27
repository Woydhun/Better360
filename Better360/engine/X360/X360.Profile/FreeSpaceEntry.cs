using System.Runtime.CompilerServices;

namespace X360.Profile
{
	internal class FreeSpaceEntry
	{
		[CompilerGenerated]
		internal int Size;

		[CompilerGenerated]
		internal int offset;

		[CompilerGenerated]
		private GPD xRef;

		public int Offset
		{
			get
			{
				return offset + xRef.HeaderSize;
			}
		}

		public FreeSpaceEntry(GPD xref)
		{
			xRef = xref;
			offset = xref.xIO.ReadInt32();
			Size = xref.xIO.ReadInt32();
		}

		public FreeSpaceEntry(GPD xref, int xOffset, int xSize)
		{
			if (xref.xFreeMax != xref.xFreeCurrent)
			{
				xRef = xref;
				offset = xOffset;
				Size = xSize;
				xref.xFreeEnts.Add(this);
			}
		}

		public FreeSpaceEntry(XDBFEntry xent)
		{
			xRef = xent.xRef;
			Size = xent.Size;
			offset = xent.xOffset;
		}

		public bool Allocate(int xSize)
		{
			try
			{
				if (xSize <= Size)
				{
					Size -= xSize;
					offset += xSize;
					return true;
				}
				return false;
			}
			catch
			{
				return false;
			}
		}
	}
}
