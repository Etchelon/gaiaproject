using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Players
{
	[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
	[JsonDerivedType(typeof(ResourceIncome), nameof(ResourceIncome))]
	[JsonDerivedType(typeof(PowerIncome), nameof(PowerIncome))]
	[JsonDerivedType(typeof(PowerTokenIncome), nameof(PowerTokenIncome))]
	public abstract class Income
	{
		public IncomeSource SourceType { get; set; }
		public string SourceId { get; set; }
		public abstract IncomeType Type { get; }

		public abstract Income Clone();
	}

	public class ResourceIncome : Income
	{
		public override IncomeType Type => IncomeType.Resources;
		public int Credits { get; set; }
		public int Ores { get; set; }
		public int Knowledge { get; set; }
		public int Qic { get; set; }

		public override Income Clone()
		{
			return new ResourceIncome
			{
				SourceType = SourceType,
				SourceId = SourceId,
				Credits = Credits,
				Ores = Ores,
				Knowledge = Knowledge,
				Qic = Qic
			};
		}
	}

	public class PowerIncome : Income
	{
		public override IncomeType Type => IncomeType.Power;
		public int Power { get; set; }

		public override Income Clone()
		{
			return new PowerIncome
			{
				SourceType = SourceType,
				SourceId = SourceId,
				Power = Power
			};
		}
	}

	public class PowerTokenIncome : Income
	{
		public override IncomeType Type => IncomeType.PowerToken;
		public int PowerTokens { get; set; }

		public override Income Clone()
		{
			return new PowerTokenIncome
			{
				SourceType = SourceType,
				SourceId = SourceId,
				PowerTokens = PowerTokens
			};
		}
	}
}