using System;

namespace VznBooster.Core.Hardware;

public sealed record BatteryInfo(string? Name, int? ChargePercent, string? Status, long? DesignCapacityMWh, long? FullChargeCapacityMWh)
{
	public double? HealthPercent
	{
		get
		{
			long? designCapacityMWh = DesignCapacityMWh;
			if (designCapacityMWh.HasValue && designCapacityMWh.GetValueOrDefault() > 0)
			{
				designCapacityMWh = FullChargeCapacityMWh;
				if (designCapacityMWh.HasValue && designCapacityMWh.GetValueOrDefault() > 0)
				{
					return Math.Clamp((double)FullChargeCapacityMWh.Value * 100.0 / (double)DesignCapacityMWh.Value, 0.0, 100.0);
				}
			}
			return null;
		}
	}
}
