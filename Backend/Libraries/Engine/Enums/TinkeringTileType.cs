namespace GaiaProject.Engine.Enums
{
	/// <summary>
	/// The Tinkeroids' six tinkering tiles (LF p.2; LF art Races/Tinkering), the rounds 1-3 group first. Stored and sent as
	/// numbers: append only.
	/// </summary>
	public enum TinkeringTileType
	{
		MineWithOneFreeStep,    // 1terra, rounds 1-3
		ChargeFourPower,        // 4pw, rounds 1-3
		OneQic,                 // q, rounds 1-3
		MineWithThreeFreeSteps, // 3terra, rounds 4-6
		ThreeKnowledge,         // 3k, rounds 4-6
		TwoQic,                 // 2q, rounds 4-6
	}
}
