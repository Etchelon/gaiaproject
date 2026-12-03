using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GaiaProject.Engine.Model.Players
{
	public class Gaiaformer
	{
		public int Id { get; set; }
		public bool Unlocked { get; set; }
		public bool Available { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public bool SpentInGaiaArea { get; set; }

		/// <summary>Used up on asteroids (the Lost Fleet): it stays unlocked but never comes back.</summary>
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public bool Retired { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string OnHexId { get; set; }

		internal static List<Gaiaformer> AllToUnlock()
		{
			return new List<Gaiaformer>
			{
				new Gaiaformer { Id = 1 },
				new Gaiaformer { Id = 2 },
				new Gaiaformer { Id = 3 },
			};
		}

		internal Gaiaformer Clone()
		{
			return new Gaiaformer
			{
				Id = Id,
				Unlocked = Unlocked,
				Available = Available,
				SpentInGaiaArea = SpentInGaiaArea,
				Retired = Retired,
				OnHexId = OnHexId
			};
		}
	}
}