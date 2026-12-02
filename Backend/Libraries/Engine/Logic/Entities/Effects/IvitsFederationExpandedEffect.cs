using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Board;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
    public class IvitsFederationExpandedEffect : Effect
    {
        public List<Hex> FederatedHexes { get; }

        public IvitsFederationExpandedEffect(List<Hex> federatedHexes)
        {
            FederatedHexes = federatedHexes;
        }

        public override void ApplyTo(GaiaProjectGame game)
        {
            var player = game.GetPlayer(PlayerId);
            var federation = player.State.Federations.Single();
            // Only the hexes the federation does not hold yet: a satellite's hex has no structure, so it adds no power and no building
            var newHexes = FederatedHexes.Where(h => !federation.HexIds.Contains(h.Id)).ToList();
            federation.HexIds.AddRange(newHexes.Select(h => h.Id));
            if (newHexes.Any())
            {
                game.RecordEvent(ActionId, MoveEvent.OfFederation(MoveEventKind.FederationExpanded, PlayerId, newHexes.Select(h => h.Id), game));
            }
            federation.NumBuildings += newHexes.Count(h => h.Buildings.Any(b => b.PlayerId == PlayerId && b.Type != BuildingType.Satellite && b.Type != BuildingType.IvitsSpaceStation));
            federation.TotalPowerValue += newHexes
                .Select(h => h.Buildings.SingleOrDefault(b => b.PlayerId == PlayerId)?.PowerValueInFederation ?? 0)
                .Sum();
        }
    }
}