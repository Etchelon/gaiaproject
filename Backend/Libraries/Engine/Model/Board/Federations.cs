using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Board
{
	public class Federations
	{
		public class FederationTokenPile
		{
			public FederationTokenType Type { get; set; }
			public int InitialQuantity { get; set; }
			public int Remaining { get; set; }
		}

		public List<FederationTokenPile> Tokens { get; set; }
	}
}
