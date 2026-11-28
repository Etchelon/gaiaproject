using System.Collections.Generic;
using System.Text.Json.Serialization;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Decisions
{
	public class FreeTechnologyStepDecision : PendingDecision
	{
		public override PendingDecisionType Type => PendingDecisionType.FreeTechnologyStep;
		public override string Description => "must decide which technology to research";

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public List<ResearchTrackType> ResearchableTechnologies { get; set; }

		public FreeTechnologyStepDecision() { }

		public FreeTechnologyStepDecision(List<ResearchTrackType> researchableTechnologies = null)
		{
			ResearchableTechnologies = researchableTechnologies;
		}
	}
}