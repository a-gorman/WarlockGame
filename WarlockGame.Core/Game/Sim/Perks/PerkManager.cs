using System;
using System.Collections.Generic;
using System.Linq;
using WarlockGame.Core.Game.Log;

namespace WarlockGame.Core.Game.Sim.Perks;

class PerkManager {
    public event Action<int, Perk>? PerkChosen;
    
    private readonly Simulation _sim;
    
    private readonly Dictionary<int, Perk> _perks = new();
    private readonly Dictionary<(int forceId, int perkTypeId), bool> _forcePerks = new();
    
    public PerkManager(Simulation sim) {
        _sim = sim;
    }

    public void Update() {
        foreach (var perk in _perks.Values) {
            perk.Update(_sim);
        }
    }

    public void Initialize() {
        AddPerk(new FlameStrikeSpellPerk(_sim.SpellFactory));
        AddPerk(new ReducedBoundsDamagePerk());
        AddPerk(new ReducedAllDamagePerk());
        AddPerk(new PermanentInvisibilityPerk());
        AddPerk(new PermanentRegenerationPerk());
        AddPerk(new PermanentDamageBoostPerk());
        AddPerk(new PowerFromDamagePerk());
        AddPerk(new ExplodeOnHitPerk());
        AddPerk(new AgilityPerk());
    }

    public Perk[] GetAvailablePerks(int forceId) {
        return _perks.Where(x => !HasPerk(forceId, x.Key))
            .Select(x => x.Value)
            .ToArray();
    }

    public Perk? ChoosePerk(int forceId, int perkId) {
        if (_perks.TryGetValue(perkId, out var perk)) {
            _forcePerks[(forceId, perkId)] = true;
            perk.OnAdded(forceId, _sim);
            // TODO Refactor out event
            PerkChosen?.Invoke(forceId, perk);
            _sim.EventManager.PerkPicked.Invoke(forceId, perk);
        } else { 
            Logger.Warning($"Tried to choose perk that does not exist: {perkId}", Logger.LogType.Simulation | Logger.LogType.PlayerAction);
        }
        
        return perk;
    }

    public void Clear() {
        foreach (var perk in _perks.Values) {
            perk.Clear(_sim);
        }
        
        _forcePerks.Clear();
    }
    
    private void AddPerk(Perk perk) {
        _perks.Add(perk.Id, perk);
    }
    
    private bool HasPerk(int forceId, int perkId) {
        return _forcePerks.GetValueOrDefault((forceId, perkId), false);
    }
}