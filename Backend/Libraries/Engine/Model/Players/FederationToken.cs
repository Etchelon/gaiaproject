using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Players
{
	public class FederationToken
	{
		public FederationTokenType Type { get; set; }
		public bool UsedForTechOrAdvancedTile { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string FederationId { get; set; }

		public FederationToken Clone()
		{
			return new FederationToken
			{
				Type = Type,
				FederationId = FederationId,
				UsedForTechOrAdvancedTile = UsedForTechOrAdvancedTile,
			};
		}

		public static FederationToken FromFederation(string federationId, FederationTokenType type)
		{
			return new FederationToken
			{
				Type = type,
				FederationId = federationId,
				UsedForTechOrAdvancedTile = type == FederationTokenType.Points
			};
		}

		public static FederationToken FromBonus(FederationTokenType type)
		{
			return new FederationToken
			{
				Type = type,
				UsedForTechOrAdvancedTile = type == FederationTokenType.Points
			};
		}
	}
}