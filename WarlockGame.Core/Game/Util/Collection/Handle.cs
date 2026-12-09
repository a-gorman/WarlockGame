using System;
using System.Runtime.InteropServices;

namespace WarlockGame.Core.Game.Util.Collection;

/// <summary>
/// A handle to some resource. Used so that we don't need to pass references around.
/// You can think of it sort of like an enhanced-id that allows for super-fast and safe array lookups.
/// You can use it as an id; a unique number that identifies the object.
/// 
/// The first part is which index this object lives at in its owners list. The second part is how many objects have
/// lived at that same index in the past, so we can detect if we have an old reference to a slot that used to be used
/// for something else.
/// Note that solution isn't foolproof, but it will catch the overwhelming majority of accidental reuses
/// </summary>
/// 
/// <remarks>
/// Note that the short parameters alias the same memory as the Id. That means changing the Id changes the other two
/// values and vis-versa.
/// </remarks>
[StructLayout(LayoutKind.Explicit)]
internal readonly struct Handle : IEquatable<Handle> {
    [FieldOffset(0)] public readonly uint Id;
    [FieldOffset(0)] public readonly ushort Index;
    [FieldOffset(2)] public readonly ushort Generation;

    public Handle(ushort index, ushort generation) {
        Generation = generation;
        Index = index;
    }
    
    public Handle(uint id) {
        Id = id;
    }

    public bool Equals(Handle other) {
        return Id == other.Id;
    }

    public override bool Equals(object? obj) {
        return obj is Handle other && Equals(other);
    }

    public override int GetHashCode() {
        return (int)Id;
    }
}