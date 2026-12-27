namespace X360.STFS
{
	public sealed class ThemeParams
	{
		public SphereColor Sphere { get; set; }

		public decimal AvatarLightingDirectional0 { get; set; }

		public decimal AvatarLightingDirectional1 { get; set; }

		public decimal AvatarLightingDirectional2 { get; set; }

		public uint AvatarLightingDirectional3 { get; set; }

		public uint AvatarLightingAmbient { get; set; }

		public DashStyle StyleType { get; set; }

		public ThemeParams()
		{
			Sphere = SphereColor.Default;
			StyleType = DashStyle.Default;
			AvatarLightingAmbient = 943208703u;
			AvatarLightingDirectional0 = -0.5m;
			AvatarLightingDirectional1 = -0.6123m;
			AvatarLightingDirectional2 = -1m;
			AvatarLightingDirectional3 = 3029755135u;
		}
	}
}
