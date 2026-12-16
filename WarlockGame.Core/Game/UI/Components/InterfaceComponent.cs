using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using WarlockGame.Core.Game.Log;
using WarlockGame.Core.Game.Util;

namespace WarlockGame.Core.Game.UI.Components;

class InterfaceComponent {
    public ZLayer ZIndex { get; init; }

    /// <summary>
    /// Determines what is displayed on top of what among siblings in the interface tree.
    /// Higher layers are displayed on top of lower numbered layers.
    /// </summary>
    public int SiblingLayer { get; init; }

    public bool IsExpired { get; set; }

    public bool Disabled {
        get;
        set {
            if (value != field) {
                RequiresReindexing = true;
                field = value;
            }
        }
    }

    public ClickableState Clickable { get; set; } = ClickableState.Ignore;

    public bool Visible {
        get;
        set {
            if (value != field) {
                IsVisibilityDirty = true;
                DirtyIndexing();
                field = value;
            }
        }
    } = true;

    /// <summary>
    /// The bounding box for determining if the component was clicked.
    /// Higher layers obscure clicks from lower layers.
    /// </summary>
    public Rectangle BoundingBox {
        get;
        private set {
            if (value != field) {
                DirtyIndexing();
                field = value;
            }
        }
    }

    public Layout Layout {
        get;
        set {
            if (field != value) {
                DirtyIndexing();
                IsLayoutDirty = true;
                field = value;
            }
        }
    } = Layout.Fill();

    public bool RequiresReindexing { get; set; }
    public bool IsLayoutDirty { get; private set; } = true;
    protected bool IsVisibilityDirty { get; private set; } = true;

    protected bool WasMadeVisible => IsVisibilityDirty && Visible;

    public Vector2 RelativeLocation => BoundingBox.Location.ToVector2();

    private readonly List<InterfaceComponent> _components = [];
    public IReadOnlyList<InterfaceComponent> Components => _components;

    public virtual void OnLeftClick(Vector2 location) { }
    public virtual void OnRightClick(Vector2 location) { }

    public void DrawComponent(Vector2 location, SpriteBatch spriteBatch) {
        Draw(location, spriteBatch);
    }

    protected virtual void Draw(Vector2 location, SpriteBatch spriteBatch) { }

    protected virtual void OnUpdate(in UIManager.UpdateArgs args) { }

    /// <summary>
    /// Update function called each frame before drawing any components.
    /// </summary>
    public void Update(ref readonly UIManager.UpdateArgs args) {
        OnUpdate(args);
        IsVisibilityDirty = false;
    }

    public void AddComponent(InterfaceComponent component) {
        var originX = Math.Min(Math.Max(component.BoundingBox.X, 0), BoundingBox.Width);
        var originY = Math.Min(Math.Max(component.BoundingBox.Y, 0), BoundingBox.Height);
        var oppositeX = Math.Max(Math.Min(component.BoundingBox.Right, BoundingBox.Width), 0);
        var oppositeY = Math.Max(Math.Min(component.BoundingBox.Bottom, BoundingBox.Height), 0);

        var newBounds = new Rectangle(originX, originY, oppositeX - originX, oppositeY - originY);

        if (newBounds != component.BoundingBox) {
            Logger.Warning(
                $"Nested component bounds are outside parent bounds. Adjusted '{component.BoundingBox}' to '{newBounds}'.",
                Logger.LogType.Interface);
            component.BoundingBox = newBounds;
        }

        _components.Add(component);
        _components.Sort((first, second) => second.SiblingLayer.CompareTo(first.SiblingLayer));
        component.OnAdd();
        DirtyIndexing();
    }

    public void RemoveComponent(InterfaceComponent component) {
        _components.Remove(component);
        component.OnRemove();
        DirtyIndexing();
    }

    public void RemoveAllComponents() {
        if (_components.Count == 0) return;
        
        foreach (var component in _components) {
            component.OnRemove();
        }

        _components.Clear();
        DirtyIndexing();
    }

    public void RemoveAllComponents(Predicate<InterfaceComponent> predicate) {
        foreach (var component in _components) {
            if (predicate(component)) {
                component.OnRemove();
            }
        }

        var elementsRemoved = _components.RemoveAll(predicate);

        if (elementsRemoved != 0) {
            DirtyIndexing();
        }
    }

    public virtual void RefreshBounds(Rectangle parentBounds) {
        int width = Layout.Type.HasFlag(Layout.LayoutType.AutoWidth)
            ? parentBounds.Width - 2 * Layout.Width // Interpret layout width as margin
            : Layout.Width;

        int height = Layout.Type.HasFlag(Layout.LayoutType.AutoHeight)
            ? parentBounds.Height - 2 * Layout.Height // Interpret layout height as margin
            : Layout.Height;

        if (Layout.Type.HasFlag(Layout.LayoutType.LockAspectRatio)) {
            var lockedWidth = height / Layout.AspectRatio;
            var lockedHeight = width * Layout.AspectRatio;

            width = Math.Min(width, (int)lockedWidth);
            height = Math.Min(height, (int)lockedHeight);
        }

        int xOffset = GetBaseXOffset(Layout, width, parentBounds) + Layout.OffsetX;
        int yOffset = GetBaseYOffset(Layout, height, parentBounds) + Layout.OffsetY;

        var bounds = new Rectangle(xOffset, yOffset, width, height);

        if (Layout.Type.HasFlag(Layout.LayoutType.RestrictBounds)) {
            bounds = parentBounds.AtOrigin().GetRelativeRectangle(bounds);
        }

        BoundingBox = bounds;
        IsLayoutDirty = false;
    }

    private static int GetBaseXOffset(in Layout layout, int width, Rectangle parentBounds) {
        if (!layout.Type.HasFlag(Layout.LayoutType.OutsideParent)) {
            if (layout.HasAlignmentFlags(AlignmentFlags.HorizontalCenter)) {
                return (parentBounds.Width - width) / 2;
            }

            if (layout.HasAlignmentFlags(AlignmentFlags.Left)) {
                return 0;
            }

            if (layout.HasAlignmentFlags(AlignmentFlags.Right)) {
                return parentBounds.Width - width;
            }
        } else {
            if (layout.HasAlignmentFlags(AlignmentFlags.HorizontalCenter)) {
                return (parentBounds.Width - width) / 2;
            }

            if (layout.HasAlignmentFlags(AlignmentFlags.Left)) {
                return -width;
            }

            if (layout.HasAlignmentFlags(AlignmentFlags.Right)) {
                return parentBounds.Width;
            }
        }

        throw new Exception("Invalid horizontal flags");
    }

    private static int GetBaseYOffset(in Layout layout, int height, Rectangle parentBounds) {
        if (!layout.Type.HasFlag(Layout.LayoutType.OutsideParent)) {
            if (layout.HasAlignmentFlags(AlignmentFlags.VerticalCenter)) {
                return (parentBounds.Height - height) / 2;
            }
            if (layout.HasAlignmentFlags(AlignmentFlags.Top)) {
                return 0;
            }
            if (layout.HasAlignmentFlags(AlignmentFlags.Bottom)) {
                return parentBounds.Height - height;
            }
        } else {
            if (layout.HasAlignmentFlags(AlignmentFlags.VerticalCenter)) {
                return (parentBounds.Height) / 2;
            }
            if (layout.HasAlignmentFlags(AlignmentFlags.Top)) {
                return -height;
            }
            if (layout.HasAlignmentFlags(AlignmentFlags.Bottom)) {
                return parentBounds.Height;
            }
        }
        throw new Exception("Invalid vertical flags");
    }

    private void DirtyIndexing() {
        RequiresReindexing |= !Disabled;
    }

    public virtual void OnHover() { }

    public virtual void OnStopHover() { }

    public virtual void OnLostFocus() { }

    protected virtual void OnAdd() { }

    protected virtual void OnRemove() { }
    
    public enum ZLayer {
        Default,
        Tooltip
    }
}

[StructLayout(LayoutKind.Auto)]
readonly record struct Layout {
    public LayoutType Type { get; }
    public Alignment Alignment { get; }
    public short OffsetX { get; }
    public short OffsetY { get; }
    public ushort Width { get; }
    public ushort Height { get; }
    public float AspectRatio { get; }
    
    private Layout(
        LayoutType type, 
        Alignment alignment = Alignment.TopLeft, 
        int offsetX = 0,
        int offsetY = 0,
        int width = 0, 
        int height = 0,
        float aspectRatio = 1f) {
        Debug.Assert(offsetX is <= short.MaxValue  and >= short.MinValue  && offsetY is <= short.MaxValue and >= short.MinValue 
                    && width is <= ushort.MaxValue and >= ushort.MinValue && height is <= ushort.MaxValue and >= ushort.MinValue);
        Debug.Assert(aspectRatio > 0);
        
        Type = type;
        Alignment = alignment;
        Width = (ushort)width;
        Height = (ushort)height;
        OffsetX = (short)offsetX;
        OffsetY = (short)offsetY;
        AspectRatio = aspectRatio;
    }
    
    public Layout() {
        // By default, fill the parent
        Type = LayoutType.Margin;
        Alignment = Alignment.TopLeft;
    }
    
    public static Layout Fill() {
        return new Layout();
    }
    
    public static Layout WithAspectRatio(float aspectRatio, int widthMargin = 0, int heightMargin = 0, Alignment alignment = Alignment.Center) {
        return new Layout(LayoutType.Margin | LayoutType.LockAspectRatio,
            width: widthMargin,
            height: heightMargin,
            aspectRatio: aspectRatio, 
            alignment: alignment);
    }
    
    public static Layout WithMargin(int margin) {
        return new Layout(LayoutType.Margin, alignment: Alignment.Center, width: margin, height: margin);
    }
    
    public static Layout WithMargin(int widthMargin, int heightMargin) {
        return new Layout(LayoutType.Margin, alignment: Alignment.Center, width: widthMargin, height: heightMargin);
    }

    public static Layout WithHeight(int height, int heightOffset = 0, int widthMargin = 0, Alignment alignment = Alignment.TopCenter) {
        return new Layout(LayoutType.WidthMargin,
            alignment: alignment,
            height: height,
            width: widthMargin,
            offsetY: heightOffset
        );
    }

    public static Layout WithWidth(int width, int widthOffset = 0, int heightMargin = 0, Alignment alignment = Alignment.CenterLeft) {
        return new Layout(LayoutType.WidthMargin,
            alignment: alignment,
            height: heightMargin,
            width: width,
            offsetX: widthOffset
        );
    }
    
    public static Layout WithSize(int width, int height, Alignment alignment = Alignment.TopLeft) {
        return new Layout(LayoutType.ManualSize,
            alignment: alignment,
            width: width,
            height: height);
    }

    public static Layout WithBoundingBox(int x, int y, int width, int height, Alignment alignment = Alignment.TopLeft) {
        return new Layout(LayoutType.ManualSize,
            alignment: alignment,
            offsetX: x,
            offsetY: y,
            width: width,
            height: height);
    }
    
    public static Layout WithUnrestrictedBounds(int x, int y, int width, int height, Alignment alignment = Alignment.TopLeft) {
        return new Layout(LayoutType.Unrestricted,
            alignment: alignment,
            offsetX: x,
            offsetY: y,
            width: width,
            height: height);
    }

    public static Layout OutsideParent(int x, int y, int width, int height, Alignment alignment = Alignment.TopLeft) {
        return new Layout(LayoutType.Outside,
            alignment: alignment,
            offsetX: x,
            offsetY: y,
            width: width,
            height: height);
    }
    
    public bool HasAlignmentFlags(AlignmentFlags flags) {
        return ((int)Alignment & (int)flags) == (int)flags;
    }
    
    [Flags]
    public enum LayoutType: byte {
        // Flags
        AutoWidth      = 0b0001,
        AutoHeight     = 0b0010,
        OutsideParent  = 0b0100,
        RestrictBounds = 0b1000,
        LockAspectRatio = 0b0001_0000,
        
        Margin           = AutoHeight | AutoWidth | RestrictBounds,
        HeightMargin     = AutoHeight | RestrictBounds,
        WidthMargin      = AutoWidth | RestrictBounds,
        ManualSize       = RestrictBounds,
        Unrestricted     = 0,
        Outside          = OutsideParent,
        OutsideNoOverlap = OutsideParent | RestrictBounds
    }
}

/// <summary>
/// Defines what happens when a click lands in this elment's bounding box and is checked while looking for
/// a valid interface element to handle a click.
/// </summary>
public enum ClickableState {
    /// <summary> Stop looking for clickable elements </summary>
    Unclickable,
    /// <summary> Check for a valid clickable sub-element, and if none found, call this element's onClick function and stop </summary>
    Clickable,
    /// <summary> Call this element's onClick function and then keep looking for a click handler in this element's sub-elements </summary>
    Notify,
    /// <summary> Skip this element and keep looking for a click handler in this element's sub-elements </summary>
    PassThrough,
    /// <summary> Skip this element entirely, including sub-elements </summary>
    Ignore
}