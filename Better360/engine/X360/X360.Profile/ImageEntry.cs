using System.Drawing;
using System.Runtime.CompilerServices;
using X360.Other;

namespace X360.Profile
{
	public sealed class ImageEntry : XDBFEntry
	{
		[CompilerGenerated]
		private Image xImage;

		private bool xLoaded
		{
			get
			{
				return xImage != null;
			}
		}

		public Image ImageOutput
		{
			get
			{
				if (xLoaded)
				{
					return xImage;
				}
				return PublicResources.NoImage;
			}
		}

		internal ImageEntry(XDBFEntry xEntry)
			: base(xEntry)
		{
		}

		internal bool LoadImage()
		{
			try
			{
				xRef.xIO.Position = Offset;
				xImage = xRef.xIO.ReadBytes(Size).BytesToImage();
				return true;
			}
			catch
			{
				return false;
			}
		}
	}
}
