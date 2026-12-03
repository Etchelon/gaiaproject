using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Model
{
	public class PlayerInGame
	{
		public const string AutomaId = "Automa";

		public string Id { get; set; }
		public string Username { get; set; }
		public int InitialOrder { get; set; }
		public Race? RaceId { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public bool? IsWinner { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public int? Placement { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public ActionState Actions { get; set; } = new ActionState();

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public PlayerState State { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public AutomaState Automa { get; set; }

		public bool IsAutoma => Id == AutomaId;

		public bool HasPassed => Actions?.HasPassed ?? true;

		public int TurnOrder => State?.CurrentRoundTurnOrder ?? InitialOrder;

		public void ClearTempEffects()
		{
			if (State == null)
			{
				return;
			}
			State.TempTerraformationSteps = null;
			State.RangeBoost = null;
			State.PendingShipEffect = null;
		}

		public PlayerInGame Clone()
		{
			return new PlayerInGame
			{
				Id = Id,
				Username = Username,
				InitialOrder = InitialOrder,
				RaceId = RaceId,
				IsWinner = IsWinner,
				Actions = Actions?.Clone(),
				State = State?.Clone(),
				Automa = Automa?.Clone()
			};
		}
	}
}