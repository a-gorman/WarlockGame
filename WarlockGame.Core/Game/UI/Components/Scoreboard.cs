using System;
using System.Collections.Generic;
using System.Linq;
using WarlockGame.Core.Game.Graphics;
using WarlockGame.Core.Game.Sim;
using WarlockGame.Core.Game.Sim.Perks;
using WarlockGame.Core.Game.Sim.Rule;
using WarlockGame.Core.Game.UI.Components.Basic;
using WarlockGame.Core.Game.Util;
using WarlockGame.Core.Game.Util.Collection;

namespace WarlockGame.Core.Game.UI.Components;

sealed class Scoreboard : InterfaceComponent {
    private readonly Simulation _sim;
    private readonly Container _container;
    private readonly Dictionary<int, PlayerElements> _forceDisplays = new();
    private Handle _perkPickedHandle;
    private Handle _spellsPickedHandle;
    private Handle _simRestartedHandle;

    public Scoreboard(Simulation simulation) {
        _sim = simulation;
        Visible = false;
        _container = new Container { BackgroundColor = Color.Tan, BorderColor = Color.Black, BorderWidth = 2 };
        AddComponent(_container);
    }

    protected override void OnAdd() {
        _sim.GameRules.OnChanged += HandleLivesChanged;
        _perkPickedHandle = _sim.EventManager.PerkPicked.SubscribeToAll(HandlePerkAdded);
        _spellsPickedHandle = _sim.EventManager.SpellsPicked.SubscribeToAll((forceId, _) => RecalculatePlayerLifeDisplay(forceId));
        _simRestartedHandle = _sim.EventManager.SimRestarted.Subscribe(HandleSimRestarted);
    }

    protected override void OnRemove() {
        _sim.GameRules.OnChanged -= HandleLivesChanged;
        _sim.EventManager.PerkPicked.UnsubscribeFromAll(_perkPickedHandle);
        _sim.EventManager.SpellsPicked.UnsubscribeFromAll(_spellsPickedHandle);
        _sim.EventManager.SimRestarted.Unsubscribe(_simRestartedHandle);
    }

    private void HandleLivesChanged(LivesChanged eventArgs) {
        RecalculatePlayerLifeDisplay(eventArgs.PlayerId);
    }

    private void RecalculatePlayerLifeDisplay(int forceId) {
        var lives = _sim.GameRules.Statuses[forceId].Lives;
        if (!_sim.Forces.FirstOrDefault(x => x.Id == forceId)?.AreSpellsChosen ?? false) {
            _forceDisplays[forceId].LivesDisplay.Text = "Picking";
        } else if (lives != 0) {
            _forceDisplays[forceId].LivesDisplay.Text = lives.ToString();
        } else {
            _forceDisplays[forceId].LivesDisplay.Text = "Defeated";
        }
    }
    
    private void HandlePerkAdded(int forceId, Perk perk) {
        var displays = _forceDisplays[forceId];
        displays.PerksDisplay.AddComponentToCell(new Icon(perk.Texture) { Layout = Layout.WithAspectRatio(1f, widthMargin: 1) }, column: displays.PerkIdsPicked.Count, row: 0);
        displays.PerkIdsPicked.Add(perk.Id);
    }
    
    private void HandleSimRestarted() {
        Visible = true;
        
        var rowHeight = 25;

        _container.RemoveAllComponents();
        _forceDisplays.Clear();
        
        var forceIds = _sim.GameRules.Statuses.Keys.ToList();
        var textScale = 0.55f;
        ushort iconDisplayWidth = 70;
        ushort statusDisplayWidth = 70;
        
        var nameColumnWidth = Math.Min(150, forceIds.Max(x => (PlayerManager.GetPlayerByForceId(x)?.Name.Let(n => Art.Font.MeasureString(n)).X ?? 0) * textScale) + 10);
        var grid = Grid.WithUniformRows(forceIds.Count, columns: [Grid.FieldDefinition.AutoSized(), Grid.FieldDefinition.FixedSize(statusDisplayWidth), Grid.FieldDefinition.FixedSize(iconDisplayWidth)]);
        grid.Layout = Layout.WithMargin(2);
        
        for (int i = 0; i < forceIds.Count; i++) {
            var id = forceIds[i];
            var player = PlayerManager.GetPlayerByForceId(id);
            if (player == null) continue;
            grid.AddComponentToCell(new TextDisplay(player.Name) {
                TextColor = player.Color,
                TextScale = textScale,
                TextAlignment = Alignment.CenterRight,
                Layout = Layout.WithMargin(widthMargin: 2, heightMargin: 0)
            }, i, 0);
            
            var lifeDisplay = new TextDisplay {
                TextColor = player.Color,
                TextScale = textScale,
                TextAlignment = Alignment.Center,
            };
            grid.AddComponentToCell(lifeDisplay, i, 1);
            
            var perkDisplay = new Grid(rows: 1, columns: 3);
            grid.AddComponentToCell(perkDisplay, i, 2);
            
            _forceDisplays[id] = new PlayerElements(lifeDisplay, perkDisplay);
        }

        _container.AddComponent(grid);
        
        var totalWidth = (int)nameColumnWidth + iconDisplayWidth + statusDisplayWidth;
        Layout = Layout.WithBoundingBox(-10, 15, totalWidth, rowHeight * forceIds.Count, Alignment.TopRight);

        foreach (var playerId in _forceDisplays.Keys) {
            RecalculatePlayerLifeDisplay(playerId);
        }
    }

    private class PlayerElements {
        public TextDisplay LivesDisplay { get; }
        public Grid PerksDisplay { get; }
        public List<int> PerkIdsPicked { get; } = new();
        
        public PlayerElements(TextDisplay livesDisplay, Grid perksDisplay) {
            LivesDisplay = livesDisplay;
            PerksDisplay = perksDisplay;
        }
    }
}