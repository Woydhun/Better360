using System.Runtime.CompilerServices;

namespace X360.Profile
{
	public sealed class OtherEntry : XDBFEntry
	{
		[CompilerGenerated]
		private byte[] xData;

		[CompilerGenerated]
		private bool xLoaded;

		public byte[] Data
		{
			get
			{
				return xData;
			}
			set
			{
				if (xData.Length >= value.Length)
				{
					for (int i = 0; i < xData.Length; i++)
					{
						xData[i] = value[i];
					}
					return;
				}
				int num = 0;
				for (int j = 0; j < value.Length; j++)
				{
					num = j;
					xData[j] = value[j];
				}
				for (int k = num; k < xData.Length; k++)
				{
					xData[k] = byte.MaxValue;
				}
			}
		}

		internal OtherEntry(XDBFEntry xEntry)
			: base(xEntry)
		{
		}

		internal bool LoadData()
		{
			try
			{
				xRef.xIO.Position = Offset;
				xData = xRef.xIO.ReadBytes(Size);
				xLoaded = true;
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool Update()
		{
			if (!xRef.ParseCheck())
			{
				return false;
			}
			return xUpdate() & !(xRef.xActive = false);
		}

		internal bool xUpdate()
		{
			if (!xLoaded)
			{
				return false;
			}
			try
			{
				xRef.xIO.Position = Offset;
				xRef.xIO.Write(xData);
				xRef.xIO.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}
	}
}
