using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Board.Map;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Players;

namespace GaiaProject.Engine.Logic.FederationRules
{
	/// <summary>Buildings: structure hexes in ordinal order (Ivits expansion: only those added). Satellites: hex ids, ordinal order.</summary>
	public sealed record FederationSuggestion(IReadOnlyList<string> Buildings, IReadOnlyList<string> Satellites, int PowerValue);

	public sealed record FederationSuggestions(IReadOnlyList<FederationSuggestion> Suggestions, bool MoreExist, bool Complete)
	{
		/// <summary>Whether the action has something to offer (the token supply is the caller's check).</summary>
		public bool Offers(bool canTakeTokenWithoutExpanding) => Suggestions.Count > 0 || !Complete || canTakeTokenWithoutExpanding;
	}

	/// <summary>
	/// Buildings: the structure hexes of the federation after closure (Ivits expansion: only those added). Filled as far
	/// as the selection can be read even when IsLegal is false. Error: null when legal.
	/// </summary>
	public sealed record FederationSelection(bool IsLegal, string Error, IReadOnlyList<string> Buildings, IReadOnlyList<string> Satellites, int PowerValue);

	/// <summary>
	/// The federation rules (spec R1 to R9) for one player in one game: which groups of structures and which spaces can
	/// take part, what is suggested, and whether a selection is legal. The search itself is <see cref="FederationSearch"/>.
	/// </summary>
	public sealed class FederationFinder
	{
		public const int MaxSuggestions = 6;
		public const int SatellitesInGame = 23;

		private readonly GaiaProjectGame _game;
		private readonly PlayerInGame _player;
		private readonly bool _isIvits;
		private readonly Dictionary<string, Hex> _hexes;
		private readonly Dictionary<string, IReadOnlyList<string>> _neighbours;
		private readonly HashSet<string> _federated;
		private readonly IReadOnlyList<string> _root;
		private readonly HashSet<string> _rootSet;
		private readonly List<FederationGroup> _looseGroups = new List<FederationGroup>();
		private readonly Dictionary<string, int> _looseGroupOf = new Dictionary<string, int>();
		private readonly int[] _usableIndexOf;
		private readonly FederationProblem _problem;

		public int NeededPower { get; }

		/// <summary>The Ivits, needed power 0.</summary>
		public bool CanTakeTokenWithoutExpanding { get; }

		/// <summary>The largest n up to the satellites left for which the cost check accepts n.</summary>
		public int MaxSatellites { get; }

		/// <summary>Usable groups (R3), hexes in ordinal order, groups by first hex.</summary>
		public IReadOnlyList<FederationGroup> Groups { get; }

		/// <summary>Spaces of R2 and R3, not next to an unusable group; ordinal order.</summary>
		public IReadOnlyList<string> SatelliteHexes { get; }

		public FederationFinder(GaiaProjectGame game, string playerId)
		{
			_game = game;
			_player = game.GetPlayer(playerId);
			_isIvits = _player.RaceId == Race.Ivits;
			var map = new MapService(game.BoardState.Map);
			_hexes = game.BoardState.Map.Hexes.ToDictionary(h => h.Id);
			_neighbours = _hexes.Values.ToDictionary(h => h.Id, h => (IReadOnlyList<string>)map.GetAdjacentHexes(h).Select(a => a.Id).ToList());
			_federated = _player.State.Federations.SelectMany(f => f.HexIds).ToHashSet();

			var ivitsFederation = _isIvits ? _player.State.Federations.SingleOrDefault(f => f.HexIds.Any()) : null;
			_root = ivitsFederation?.HexIds.OrderBy(h => h, StringComparer.Ordinal).ToList() ?? (IReadOnlyList<string>)Array.Empty<string>();
			_rootSet = _root.ToHashSet();
			if (ivitsFederation == null)
			{
				NeededPower = _player.RaceId == Race.Xenos && _player.State.Buildings.PlanetaryInstitute ? 6 : 7;
			}
			else
			{
				var (canTakeMoreTokens, excessPower) = FederationTokenUtils.CanIvitsTakeMoreTokens(_player, ivitsFederation);
				CanTakeTokenWithoutExpanding = canTakeMoreTokens;
				NeededPower = canTakeMoreTokens ? 0 : 7 - excessPower;
			}

			BuildLooseGroups();
			var usable = new List<FederationGroup>();
			_usableIndexOf = new int[_looseGroups.Count];
			for (var i = 0; i < _looseGroups.Count; i++)
			{
				_usableIndexOf[i] = IsUsable(_looseGroups[i]) ? usable.Count : -1;
				if (_usableIndexOf[i] >= 0)
				{
					usable.Add(_looseGroups[i]);
				}
			}
			Groups = usable;

			var unusableHexes = _looseGroups.Where((g, i) => _usableIndexOf[i] < 0).SelectMany(g => g.HexIds).ToHashSet();
			SatelliteHexes = _hexes.Values
				.Where(h => h.IsSpace
					&& !HoldsOwnSatellite(h)
					&& (_isIvits || !NextToFederation(h.Id))
					&& !_neighbours[h.Id].Any(unusableHexes.Contains))
				.Select(h => h.Id)
				.OrderBy(h => h, StringComparer.Ordinal)
				.ToList();

			MaxSatellites = ComputeMaxSatellites();
			_problem = new FederationProblem
			{
				Groups = Groups,
				RootHexIds = _root,
				Spaces = SatelliteHexes.ToHashSet(),
				Neighbours = _neighbours,
				NeededPower = NeededPower,
				MaxSatellites = MaxSatellites,
			};
		}

		public FederationSuggestions Suggest(int workLimit = FederationSearch.DefaultWorkLimit)
		{
			var result = FederationSearch.Find(_problem, workLimit);
			// An Ivits federation that needs nothing is found as the empty selection: CanTakeTokenWithoutExpanding says it
			var found = result.Federations.Where(f => f.Groups.Count > 0).ToList();
			var suggestions = found
				.Take(MaxSuggestions)
				.Select(f => new FederationSuggestion(HexIdsOf(f.Groups), f.Satellites, f.PowerValue))
				.ToList();
			return new FederationSuggestions(suggestions, found.Count > MaxSuggestions, result.Complete);
		}

		/// <summary>Judges a selection by the steps of the spec's table; never throws on bad input.</summary>
		public FederationSelection Judge(IEnumerable<string> selectedBuildings, IEnumerable<string> selectedSatellites)
		{
			var structureHexIds = (selectedBuildings ?? Array.Empty<string>()).Select(id => id ?? "").Distinct().ToList();
			var satelliteIds = (selectedSatellites ?? Array.Empty<string>()).Select(id => id ?? "").ToList();
			var distinctSatelliteIds = satelliteIds.Distinct().ToList();
			// The Ivits' federation is part of every expansion: its hexes need no selecting
			var chosen = structureHexIds.Where(id => !_rootSet.Contains(id)).ToList();

			// 1
			foreach (var id in chosen)
			{
				if (!_hexes.TryGetValue(id, out var hex) || StructureOf(hex) == null)
				{
					return Refuse($"The hex {id} doesn't hold one of your buildings.", chosen, distinctSatelliteIds);
				}
			}
			// 2
			if (!_isIvits && chosen.Any(_federated.Contains))
			{
				return Refuse("Some of the selected buildings are already part of another federation.", chosen, distinctSatelliteIds);
			}
			// 3
			var seen = new HashSet<string>();
			foreach (var id in satelliteIds)
			{
				var error = !_hexes.TryGetValue(id, out var hex) ? $"The hex {id} doesn't exist."
					: hex.PlanetType != null ? $"A satellite cannot go on {id}: it is a planet."
					: hex.Spaceship != null ? "A spaceship is on this space."
					: !seen.Add(id) ? $"The satellite on {id} is selected twice."
					: HoldsOwnSatellite(hex) ? $"You already have a satellite or a space station on {id}."
					: null;
				if (error != null)
				{
					return Refuse(error, chosen, distinctSatelliteIds);
				}
			}

			// 4: every loose group next to the federation joins it, repeatedly
			var groups = chosen.Select(id => _looseGroupOf[id]).ToHashSet();
			var hexIds = new HashSet<string>(_rootSet);
			hexIds.UnionWith(distinctSatelliteIds);
			hexIds.UnionWith(groups.SelectMany(g => _looseGroups[g].HexIds));
			for (var added = true; added;)
			{
				added = false;
				var next = hexIds.SelectMany(h => _neighbours[h]).Where(_looseGroupOf.ContainsKey).Select(h => _looseGroupOf[h]).Where(g => !groups.Contains(g)).ToList();
				foreach (var g in next.Distinct())
				{
					groups.Add(g);
					hexIds.UnionWith(_looseGroups[g].HexIds);
					added = true;
				}
			}
			var ordered = groups.OrderBy(g => g).ToList();

			// 5
			if (!_isIvits && (ordered.Any(g => _usableIndexOf[g] < 0) || distinctSatelliteIds.Any(id => NextToFederation(id))))
			{
				return Describe("The federation would be next to one of your federations: a new federation must keep away from them.", ordered, distinctSatelliteIds);
			}

			// 6 to 9: the groups are usable and the satellites are spaces from here on
			var judgement = FederationSearch.Judge(_problem, ordered.Select(g => _usableIndexOf[g]).ToList(), distinctSatelliteIds);
			var refusal = judgement.Verdict switch
			{
				FederationVerdict.NotConnected => "Some of the buildings are not connected.",
				FederationVerdict.NotEnoughPower => "The federation doesn't have enough power.",
				FederationVerdict.FewerSatellites => $"The federation can be connected with fewer satellites: {judgement.MinimumSatellites} will do.",
				FederationVerdict.FewerBuildings => "You must create the federation using fewer buildings.",
				_ => null,
			};
			// 10
			if (refusal == null && distinctSatelliteIds.Count > 0)
			{
				var left = SatellitesLeft();
				if (left == 0)
				{
					refusal = "You have no satellites left.";
				}
				else if (distinctSatelliteIds.Count > left)
				{
					refusal = $"You have only {left} satellites left.";
				}
				else if (!CanPay(distinctSatelliteIds.Count, out var reason))
				{
					refusal = reason;
				}
			}
			var buildings = HexIdsOf(judgement.Groups);
			var satellites = distinctSatelliteIds.OrderBy(h => h, StringComparer.Ordinal).ToList();
			return new FederationSelection(refusal == null, refusal, buildings, satellites, judgement.PowerValue);
		}

		private FederationSelection Refuse(string error, IEnumerable<string> structureHexIds, IEnumerable<string> satelliteIds)
		{
			var groups = structureHexIds.Where(id => _looseGroupOf.ContainsKey(id)).Select(id => _looseGroupOf[id]).Distinct();
			return Describe(error, groups, satelliteIds);
		}

		private FederationSelection Describe(string error, IEnumerable<int> looseGroups, IEnumerable<string> satelliteIds)
		{
			var selected = looseGroups.Select(g => _looseGroups[g]).ToList();
			var buildings = selected.SelectMany(g => g.HexIds).OrderBy(h => h, StringComparer.Ordinal).ToList();
			var satellites = satelliteIds.OrderBy(h => h, StringComparer.Ordinal).ToList();
			return new FederationSelection(false, error, buildings, satellites, selected.Sum(g => g.PowerValue));
		}

		private List<string> HexIdsOf(IEnumerable<int> usableGroups) =>
			usableGroups.SelectMany(i => Groups[i].HexIds).OrderBy(h => h, StringComparer.Ordinal).ToList();

		private static bool IsStructure(Building building) =>
			building.Type != BuildingType.Satellite && building.Type != BuildingType.Gaiaformer;

		private Building StructureOf(Hex hex) =>
			hex.Buildings.FirstOrDefault(b => b.PlayerId == _player.Id && IsStructure(b));

		private bool HoldsOwnSatellite(Hex hex) =>
			hex.Buildings.Any(b => b.PlayerId == _player.Id && (b.Type == BuildingType.Satellite || b.Type == BuildingType.IvitsSpaceStation));

		private bool NextToFederation(string hexId) => _neighbours[hexId].Any(_federated.Contains);

		private bool IsUsable(FederationGroup group) => _isIvits || !group.HexIds.Any(NextToFederation);

		/// <summary>The loose structures, joined into groups of adjacent hexes; hexes in ordinal order, groups by first hex.</summary>
		private void BuildLooseGroups()
		{
			var loose = _hexes.Values
				.Where(h => !_federated.Contains(h.Id) && StructureOf(h) != null)
				.ToDictionary(h => h.Id, h => StructureOf(h).PowerValueInFederation);
			var groups = new List<FederationGroup>();
			var visited = new HashSet<string>();
			foreach (var start in loose.Keys.OrderBy(id => id, StringComparer.Ordinal))
			{
				if (!visited.Add(start))
				{
					continue;
				}
				var members = new List<string> { start };
				for (var i = 0; i < members.Count; i++)
				{
					foreach (var neighbour in _neighbours[members[i]].Where(loose.ContainsKey).Where(visited.Add))
					{
						members.Add(neighbour);
					}
				}
				var hexIds = members.OrderBy(id => id, StringComparer.Ordinal).ToList();
				groups.Add(new FederationGroup(hexIds, hexIds.Sum(id => loose[id])));
			}
			foreach (var group in groups.OrderBy(g => g.HexIds[0], StringComparer.Ordinal))
			{
				_looseGroups.Add(group);
				foreach (var id in group.HexIds)
				{
					_looseGroupOf[id] = _looseGroups.Count - 1;
				}
			}
		}

		private int SatellitesLeft() => Math.Max(0, SatellitesInGame - _player.State.Buildings.Satellites);

		private int ComputeMaxSatellites()
		{
			var most = 0;
			while (most < SatellitesLeft() && CanPay(most + 1, out _))
			{
				++most;
			}
			return most;
		}

		private bool CanPay(int satellites, out string reason)
		{
			Cost cost = _isIvits
				? new ResourcesCost(new Resources { Qic = satellites })
				: PowerTokensCost.Remove(satellites, _player);
			return ResourceUtils.CanPayCost(cost, new ActionContext(new NullAction { PlayerId = _player.Id }, _game), out reason);
		}
	}
}
