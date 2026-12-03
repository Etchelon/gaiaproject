namespace GaiaProject.Engine.Logic.Entities.Effects.Gains
{
	/// <summary>
	/// New power tokens placed straight in area III: the Lost Fleet's federation token ShipPowerTokens (LF art
	/// Boards/Federations/FEDlfPwt.webp shows the bowl "III" with "+2"), where the base token puts its tokens in area I.
	/// </summary>
	public class AreaThreePowerTokensGain : Gain
	{
		public override GainType Type => GainType.AreaThreePowerTokens;
		public int Tokens { get; }

		public AreaThreePowerTokensGain(int tokens)
		{
			Tokens = tokens;
		}

		public override string ToString()
		{
			return $"{Tokens} power tokens in area III";
		}
	}
}
