namespace X360.Profile
{
	public enum SettingType : byte
	{
		Context = 0,
		UInt32 = 1,
		Int64 = 2,
		Double = 3,
		Unicode = 4,
		Float = 5,
		Binary = 6,
		DateTime = 7,
		Null = byte.MaxValue
	}
}
