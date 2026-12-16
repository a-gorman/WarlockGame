using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Collections;
using WarlockGame.Core.Game.Graphics;
using WarlockGame.Core.Game.Input;
using WarlockGame.Core.Game.Log;
using WarlockGame.Core.Game.Networking.Packet;
using WarlockGame.Core.Game.Sim;
using WarlockGame.Core.Game.Sim.Perks;
using WarlockGame.Core.Game.UI.Components.Basic;
using WarlockGame.Core.Game.Util;

namespace WarlockGame.Core.Game.UI.Components;

sealed class PerkPicker: InterfaceComponent {
    private const int PerkSelections = 3;
    
    private readonly Simulation _sim;
    private List<Perk> _perks = new();
    private readonly PrettyTextDisplay _pickingTimeDisplay;
    
    private TimeSpan _pickingEndTime;

    private bool _hasPicked;
    
    private Texture2D? _rainbowTexture;
    
    public PerkPicker(Simulation sim) {
        _sim = sim;
        Layout = Layout.WithSize(600, 200, Alignment.Center);
        _pickingTimeDisplay = new PrettyTextDisplay(PrettyString.Parse("Time remaining: 0 seconds")) {
            Layout = Layout.WithHeight((int)(Art.FontHeight * 0.75f), alignment: Alignment.BottomCenter),
            TextScale = 0.75f,
            TextColor = Color.Black
        };
    }

    protected override void OnUpdate(in UIManager.UpdateArgs args) {
        if (WasMadeVisible) {
            var perks = _sim.PerkManager.GetAvailablePerks(PlayerManager.LocalPlayerId ?? -1);
            if (perks.Length > 0) {
                _hasPicked = false;
                _pickingEndTime = WarlockGame.GameTime.TotalGameTime + TimeSpan.FromSeconds(10);
                perks.Shuffle(Random.Shared);
                SetPerks(perks.Take(PerkSelections));
            } else {
                Logger.Error("Could not get perks for local player!", Logger.LogType.Interface | Logger.LogType.Simulation);
            }
        }

        if (Visible && !_hasPicked) {
            var timeRemaining = _pickingEndTime - WarlockGame.GameTime.TotalGameTime;
            var variables = new Dictionary<string, string>();
            variables.Add("time", Math.Max(timeRemaining.Seconds, 0).ToString());
            _pickingTimeDisplay.Text = PrettyString.Parse("Time remaining: <#c=Red t=$time> seconds", variables);

            if (timeRemaining.Ticks <= 0) {
                var playerId = PlayerManager.LocalPlayerId;
                if (playerId != null) {
                    _hasPicked = true;
                    var randomPerk = _perks[Random.Shared.Next(0, _perks.Count)];
                    Logger.Info($"Perk picking time expired, randomly picked perk: {randomPerk.Name}", Logger.LogType.Interface);
                    InputManager.HandlePlayerAction(new SelectPerk { PlayerId = playerId.Value, PerkId = randomPerk.Id });
                }
            }
        }
    }

    private void SetPerks(IEnumerable<Perk> perks) {
        RemoveAllComponents();
        AddComponent(_pickingTimeDisplay);
        _perks = perks.ToList();
        var grid = Grid.SingleRow(
            layout: Layout.WithMargin(20),
            clickable: ClickableState.PassThrough,
            components: _perks.Select(perk => new Button(perk.Texture) {
                Layout = Layout.WithMargin(15),
                LeftClick = _ => {
                    var playerId = PlayerManager.LocalPlayerId;
                    if (playerId == null || _hasPicked) return;
                    _hasPicked = true;
                    InputManager.HandlePlayerAction(new SelectPerk { PlayerId = playerId.Value, PerkId = perk.Id });
                }
                }.Also(button => {
                        button.AddComponent(new TextDisplay(perk.Name) { TextScale = 0.5f });
                        button.AddComponent(new ToolTip(
                                components: [
                                    new Container(
                                        new TextDisplay(
                                            $"{perk.Name}\n\n{perk.Description}") {
                                            Layout = Layout.WithMargin(3),
                                            TextScale = 0.45f,
                                            TextColor = Color.Black
                                        }) {
                                        BackgroundColor = Color.BurlyWood,
                                        BorderColor = Color.Black,
                                        Layout = Layout.OutsideParent(4, 30, 170, 170, Alignment.TopRight)
                                    }
                                ]))
                            ;
                    }
                )
            ).ToArray<InterfaceComponent>()
        );
        
        AddComponent(grid);
    }

    protected override void Draw(Vector2 location, SpriteBatch spriteBatch) {
        if (_rainbowTexture == null) {
            _rainbowTexture = new Texture2D(spriteBatch.GraphicsDevice, 2, 2);
            _rainbowTexture.SetData([Color.Red, Color.Blue, Color.White, Color.Green]);
        }
        
        spriteBatch.Draw(_rainbowTexture, BoundingBox.WithOffset(location), Color.White);
        UIUitils.DrawHollowRectangle(spriteBatch, Art.Pixel, BoundingBox.WithOffset(location), Color.Black, 2);
    }
}