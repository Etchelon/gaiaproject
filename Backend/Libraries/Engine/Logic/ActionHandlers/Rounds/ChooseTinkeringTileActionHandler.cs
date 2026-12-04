using System.Collections.Generic;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Decisions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	/// <summary>
	/// The Tinkeroids choose the round's tinkering tile (LF p.13), one of those their decision offers. The choice opens the
	/// round and is not the turn's action, so it owes nothing after it. Only the player whose decision it is may answer it:
	/// GameManager accepts a move only from the active player, and the decision makes the chooser active.
	/// </summary>
	public class ChooseTinkeringTileActionHandler : ActionHandlerBase<ChooseTinkeringTileAction>
	{
		protected override List<Effect> HandleImpl(GaiaProjectGame game, ChooseTinkeringTileAction action)
		{
			return new List<Effect> { new TinkeringTileChosenEffect(action.Tile) };
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, ChooseTinkeringTileAction action)
		{
			if (Player.Actions.PendingDecision is not ChooseTinkeringTileDecision decision)
			{
				return (false, "You are not choosing a tinkering tile");
			}
			if (decision.Tiles?.Contains(action.Tile) != true)
			{
				return (false, "This tinkering tile is not one you can choose in this round");
			}
			return (true, null);
		}
	}
}
