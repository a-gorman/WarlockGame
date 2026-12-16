using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using WarlockGame.Core.Game.Graphics;
using WarlockGame.Core.Game.Input;
using WarlockGame.Core.Game.Networking.Packet;
using WarlockGame.Core.Game.Sim;
using WarlockGame.Core.Game.Sim.Spell;
using WarlockGame.Core.Game.UI.Components.Basic;
using WarlockGame.Core.Game.Util;
using WarlockGame.Core.Game.Util.Collection;

namespace WarlockGame.Core.Game.UI.Components;

class SpellPicker : InterfaceComponent {
    private readonly Button _confirmButton;
    private Grid? _grid;
    private readonly int _columns = 5;
    private SpellDefinition[]? _spells;
    private readonly HashSet<int> _selections = [];
    private readonly int _maxSelections;
    private readonly Simulation _sim;
    private Handle _gameRestartSubscriptionHandle;

    public SpellPicker(int selections, Simulation sim) {
        Clickable = ClickableState.PassThrough;
        Layout = Layout.WithSize(600, 300, Alignment.Center);
        _maxSelections = selections;
        _sim = sim;
        Visible = false;
        var descriptionText = $"Select {selections} spells";

        var activeTexture = new Texture2D(Art.Pixel.GraphicsDevice, 1, 1);
        activeTexture.SetData([Color.Green]);
        var inactiveTexture = new Texture2D(Art.Pixel.GraphicsDevice, 1, 1);
        inactiveTexture.SetData([Color.DarkGray]);
        
        AddComponent(new TextDisplay(descriptionText) { TextScale = 0.75f });
        _confirmButton = new Button(activeTexture, inactiveTexture) {
            IsActive = false,
            Layout = Layout.WithBoundingBox(-10, -10, 90, 50, Alignment.BottomRight),
            LeftClick = _ => {
                var playerId = PlayerManager.LocalPlayerId;
                if (playerId == null) return;
                
                InputManager.HandlePlayerAction(new SelectSpells { PlayerId = playerId.Value, SpellDefIds = _selections.Select(x => _spells![x].Id).ToArray() });
                Visible = false;
            }
        };
        AddComponent(_confirmButton);
        
        _confirmButton.AddComponent(new TextDisplay("Confirm", Alignment.Center) { TextScale = 0.55f });
    }

    protected override void OnUpdate(in UIManager.UpdateArgs args) {
        var playerId = PlayerManager.LocalPlayerId;
        if (playerId == null || (_sim.Forces.FirstOrDefault(x => x.Id == playerId.Value)?.AreSpellsChosen ?? true)) {
            Visible = false;
        }
    }

    private Grid CreateGrid() {
        var rows = _spells!.Length / _columns + 1;

        var grid = new Grid(_columns, rows) {
            Layout = Layout.WithMargin(20),
            Clickable = ClickableState.PassThrough
        };
        for (var i = 0; i < _spells.Length; i++) {
            var spell = _spells[i];
            var iColumn = i % _columns;
            var iRow = i / _columns;

            var spellIndex = i;
            var selectionBox = new ToggleSelection(spell.SpellIcon, Color.LimeGreen) {
                Layout = Layout.WithSize(80, 80),
                LeftClick = _ => OnLeftClickSelection(spellIndex)
            };
            selectionBox.AddComponent(new ToolTip(
                components: [
                    new Container(
                        new TextDisplay($"{spell.Name}\n\n{spell.Description}\nCooldown: {spell.CooldownTime.Seconds:0.#} seconds") {
                            Layout = Layout.WithMargin(3),
                            TextScale = 0.45f,
                            TextColor = Color.Black
                        }) {
                        BackgroundColor = Color.BurlyWood,
                        BorderColor = Color.Black,
                        Layout = Layout.OutsideParent(4, 30, 170, 170, Alignment.TopRight)
                    }
                ]));
            
            grid.AddComponentToCell(selectionBox, iRow, iColumn);
        }

        return grid;
    }

    private void OnLeftClickSelection(int spellIndex) {
        if (!_selections.Remove(spellIndex)) {
            _selections.Add(spellIndex);
        }

        _confirmButton.IsActive = _selections.Count == _maxSelections;
    }

    protected override void Draw(Vector2 location, SpriteBatch spriteBatch) {
        spriteBatch.Draw(Art.Pixel, BoundingBox.WithOffset(location), Color.Maroon);
    }

    protected override void OnAdd() {
        _gameRestartSubscriptionHandle = _sim.EventManager.SimRestarted.Subscribe(OnGameRestart);
    }

    protected override void OnRemove() {
        _sim.EventManager.SimRestarted.Unsubscribe(_gameRestartSubscriptionHandle);
    }

    private void OnGameRestart() {
        _spells = _sim.GameRules.AvailableSpells
            .Where(x => !_sim.GameRules.StartingSpells.Contains(x))
            .Select(x => _sim.SpellManager.Definitions[x])
            .ToArray();

        if (_grid != null) {
            RemoveComponent(_grid);
        }

        _confirmButton.IsActive = false;
        _selections.Clear();
        _grid = CreateGrid();
        AddComponent(_grid);

        Visible = true;
    }
}