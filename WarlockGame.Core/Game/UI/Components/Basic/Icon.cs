using Microsoft.Xna.Framework.Graphics;
using WarlockGame.Core.Game.Util;

namespace WarlockGame.Core.Game.UI.Components.Basic;

class Icon: InterfaceComponent {

    private readonly Texture2D _icon;
    
    public Icon(Texture2D icon) {
        _icon = icon;
    }

    protected override void Draw(Vector2 location, SpriteBatch spriteBatch) {
        spriteBatch.Draw(_icon, destinationRectangle: BoundingBox.WithOffset(location), Color.White);
    }
}