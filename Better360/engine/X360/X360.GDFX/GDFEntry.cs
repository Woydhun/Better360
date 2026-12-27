using System;
using System.Runtime.CompilerServices;
using X360.IO;
using X360.Other;

namespace X360.GDFX
{
	public class GDFEntry
	{
		[CompilerGenerated]
		private GDFAttributes Atts;

		[CompilerGenerated]
		private string xName = "";

		[CompilerGenerated]
		internal int xSize;

		[CompilerGenerated]
		internal uint xStartBlock;

		[CompilerGenerated]
		internal GDFImage xref;

		[CompilerGenerated]
		internal long entryoffset;

		public GDFAttributes EntryAttributes
		{
			get
			{
				return Atts;
			}
		}

		public string Name
		{
			get
			{
				return xName;
			}
		}

		public int Size
		{
			get
			{
				return xSize;
			}
		}

		internal GDFEntry(GDFImage xIn)
		{
			DJsIO dJsIO = xIn.xIO;
			entryoffset = dJsIO.Position;
			xStartBlock = dJsIO.ReadUInt32(false);
			xSize = dJsIO.ReadInt32(false);
			Atts = (GDFAttributes)dJsIO.ReadByte();
			byte b = dJsIO.ReadByte();
			if (b != byte.MaxValue)
			{
				(xName = dJsIO.ReadString(StringForm.ASCII, b)).IsValidXboxName();
			}
			if (xName == "")
			{
				throw new Exception("No Name");
			}
			xName.IsValidXboxName();
			xref = xIn;
		}

		internal GDFEntry(GDFEntry xIn)
		{
			xref = xIn.xref;
			xName = xIn.xName;
			xSize = xIn.xSize;
			Atts = xIn.Atts;
			xStartBlock = xIn.xStartBlock;
		}

		internal GDFEntry()
		{
		}
	}
}
