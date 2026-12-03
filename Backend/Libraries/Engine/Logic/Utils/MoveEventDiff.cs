using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.Utils
{
	/// <summary>
	/// The move events that tell how a player's state changed, as after minus before (so the resource caps are respected)
	/// </summary>
	public static class MoveEventDiff
	{
		public static List<MoveEvent> Between(string playerId, PlayerState before, PlayerState after, string source, bool includePoints = true)
		{
			var events = new List<MoveEvent>();
			MoveEvent Add(MoveEventKind kind)
			{
				var evt = new MoveEvent { Kind = kind, PlayerId = playerId, Source = source };
				events.Add(evt);
				return evt;
			}
			void Resource(MoveResource resource, int from, int to)
			{
				if (to != from)
				{
					var evt = Add(MoveEventKind.ResourceChanged);
					evt.Resource = resource;
					evt.Amount = to - from;
				}
			}
			void Change(MoveEventKind kind, int from, int to, bool? temporary = null)
			{
				if (to != from)
				{
					var evt = Add(kind);
					evt.Amount = to - from;
					evt.Temporary = temporary;
				}
			}

			Resource(MoveResource.Credits, before.Resources.Credits, after.Resources.Credits);
			Resource(MoveResource.Ores, before.Resources.Ores, after.Resources.Ores);
			Resource(MoveResource.Knowledge, before.Resources.Knowledge, after.Resources.Knowledge);
			Resource(MoveResource.Qic, before.Resources.Qic, after.Resources.Qic);
			if (includePoints)
			{
				Resource(MoveResource.Points, before.Points, after.Points);
			}

			foreach (var advancement in after.ResearchAdvancements)
			{
				var fromLevel = before.ResearchAdvancements.SingleOrDefault(a => a.Track == advancement.Track)?.Steps ?? 0;
				if (advancement.Steps != fromLevel)
				{
					var step = Add(MoveEventKind.ResearchStep);
					step.Track = advancement.Track;
					step.FromLevel = fromLevel;
					step.ToLevel = advancement.Steps;
				}
			}

			Change(MoveEventKind.NavigationRangeChanged, before.BasicRange, after.BasicRange);
			Change(MoveEventKind.NavigationRangeChanged, before.RangeBoost ?? 0, after.RangeBoost ?? 0, true);
			Change(MoveEventKind.TerraformingCostChanged, before.TerraformingCost, after.TerraformingCost);
			Change(MoveEventKind.TerraformingCostChanged, before.TempTerraformationSteps ?? 0, after.TempTerraformationSteps ?? 0, true);

			foreach (var _ in after.Gaiaformers.Where(gf => gf.Unlocked && !(before.Gaiaformers.SingleOrDefault(b => b.Id == gf.Id)?.Unlocked ?? false)))
			{
				Add(MoveEventKind.GaiaformerUnlocked);
			}

			// A token keeps its place in the list: tokens are only ever added at the end
			for (var i = 0; i < before.FederationTokens.Count && i < after.FederationTokens.Count; i++)
			{
				if (!before.FederationTokens[i].UsedForTechOrAdvancedTile && after.FederationTokens[i].UsedForTechOrAdvancedTile)
				{
					Add(MoveEventKind.FederationTokenUsed).Token = after.FederationTokens[i].Type;
				}
			}

			var brainstoneFrom = before.Resources.Power.Brainstone;
			var brainstoneTo = after.Resources.Power.Brainstone;
			if (brainstoneFrom != brainstoneTo)
			{
				var moved = Add(MoveEventKind.BrainstoneMoved);
				moved.From = brainstoneFrom;
				moved.To = brainstoneTo;
			}
			return events;
		}
	}
}
