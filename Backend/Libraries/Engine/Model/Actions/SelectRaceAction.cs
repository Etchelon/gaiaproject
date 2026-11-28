using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class SelectRaceAction : PlayerAction
	{
		public override ActionType Type => ActionType.SelectRace;
		public Race Race { get; set; }

		public override string ToString()
		{
			return $"{PlayerUsername} chose {Race.ToDescription()}";
		}
	}
}