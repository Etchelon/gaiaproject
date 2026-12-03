using System.Text.Json.Serialization;
using GaiaProject.Common.Reflection;

namespace GaiaProject.Engine.Model.Board
{
	public class BoardState
	{
		public Map Map { get; set; }
		public ScoringBoard ScoringBoard { get; set; }
		public ResearchBoard ResearchBoard { get; set; }
		public RoundBoosters RoundBoosters { get; set; }
		public Federations Federations { get; set; }

		/// <summary>The ships in play; null in a base game.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public LostFleetState LostFleet { get; set; }

		public BoardState Clone()
		{
			return ReflectionUtils.Clone(this);
		}
	}
}
