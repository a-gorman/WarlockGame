using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace WarlockGame.Core.Game.Util.Collection;

/// <summary>
/// Provides a map that utilizes stable references and maximizes memory locality.
/// This collection is optimized for iteration speed, but provides O(1) insertions, removals and retrievals
/// at the cost of higher overhead and memory footprint.
///
/// It is very important this class owns its own handles. Therefore, handles can only be issued by the DenseHandleMap
/// and never inserted from the outside.
///
/// Technically handles are reused, but only have 2^15 usages of the same slot, so realistically they are never reused.
///
/// Inspired by SlotMap Rust crate https://github.com/orlp/slotmap/tree/master
/// </summary>
class DenseHandleMap<T>: IEnumerable<T> {
    // We keep the values list densely packed to maximize iteration speed
    private readonly List<T> _values = new();
    
    // Dense, size = _values.Count.
    private readonly List<ushort> _idxToSlot = new();
    
    // Sparse: some slots can be empty
    private readonly List<Slot> _slots = new();

    private ushort? _firstFreeSlot;
    
    public int Count => _values.Count;
    
    public Handle Add(T item) {
        if (_values.Count >= ushort.MaxValue) {
            throw new Exception("Too many items in DenseHandleMap");
        }

        ushort valueIdx = (ushort)_values.Count;
        ushort slotIdx;
        ushort generation;
        if (_firstFreeSlot != null) {
            slotIdx = _firstFreeSlot.Value;
            (Slot newSlot, ushort freeIdx) = _slots[slotIdx].ToNextOccupiedGen(valueIdx);
            _slots[slotIdx] = newSlot;

            if (freeIdx == 0) { // This works because the *next* free slot can't be the first slot
                _firstFreeSlot = null;
            } else {
                _firstFreeSlot = freeIdx;
            }
            
            generation = newSlot.Generation;
        } else {
            slotIdx = (ushort)_slots.Count;
            _slots.Add(Slot.NewlyOccupied(valueIdx));
            generation = 0;
        }
        
        _values.Add(item);
        _idxToSlot.Add(slotIdx);
        
        return new Handle(index: slotIdx, generation: generation);
    }
    
    public T Get(Handle handle) {
        if (!Contains(handle)) throw new Exception("Tried to get item that does not exist");
        
        var valIdx = _slots[handle.Index].Index;
        return _values[valIdx];
    }

    public T GetAt(int index) {
        return _values[index];
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(Handle handle) {
        if (handle.Index >= _slots.Count) return false;
        // We can omit a separate occupied check because the handle lacks the MSB occupied flag.
        return _slots[handle.Index].Generation == handle.Generation;
    }
    
    public void RemoveAt(int index) {
        var slotIdx = _idxToSlot[index];
        RemoveInner((ushort)index, slotIdx);
    }

    public bool Remove(Handle handle) {
        if (Contains(handle)) {
            var valueIdx = _slots[handle.Index].Index;
            RemoveInner(valueIdx, handle.Index);
            return true;
        }

        return false;
    }
    
    public void RemoveWhere(Func<T, bool> matchingFunc) {
        for (var i = _values.Count - 1; i >= 0; i--) {
            if (matchingFunc.Invoke(_values[i])) {
                RemoveAt(i);
            }
        }
    }
    
    public void RemoveAll() {
        _values.Clear();
        _idxToSlot.Clear();
        for (var i = 0; i < _slots.Count; i++) {
            _slots[i] = _slots[i].ToClearedSlot((ushort)i);
        }
        _firstFreeSlot = _slots.Count > 0 ? 0 : null;
    }
    
    public void Reset() {
        _values.Clear();
        _idxToSlot.Clear();
        _slots.Clear();
        _firstFreeSlot = null;
    }

    private void RemoveInner(ushort valueIdx, ushort slotIdx) {
        _values.SwapRemoveAt(valueIdx);
        _idxToSlot.SwapRemoveAt(valueIdx);
        _slots[slotIdx] = _slots[slotIdx].ToClearedSlot(_firstFreeSlot);
        // Because we did a swap remove, the last item moved to where the removed item was
        _slots[^1] = _slots[^1].WithMovedValue(valueIdx);
        _firstFreeSlot = slotIdx;
    }

    #region InterfaceImplementations
    
    List<T>.Enumerator GetEnumerator() {
        return _values.GetEnumerator();
    }
    
    IEnumerator<T> IEnumerable<T>.GetEnumerator() {
        return _values.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() {
        return _values.GetEnumerator();
    }
    
    #endregion
    
    
    private readonly struct Slot {
        // MSB overloaded to indicate if occupied: 1 = free; 0 = occupied
        public readonly ushort Generation;
        // Indicates index of next free 
        public readonly ushort Index;
        
        
        public bool IsOccupied => (Generation & 0x8000) == 0;
        
        private Slot(ushort index, ushort generation) {
            Generation = generation;
            Index = index;
        }

        public static Slot NewlyOccupied(ushort index) {
            return new Slot(index: index, generation: 0);
        }
        
        public (Slot, ushort) ToNextOccupiedGen(ushort valueIndex) {
#if DEBUG // Skip this check normally, but throw in debug to fail loudly
            if (IsOccupied) {
                throw new Exception("DenseHandleMap tried reassigning to occupied slot");
            }
#endif
            Slot newSlot;
            if ((Generation & 0x7fff) + 1 <= 0x7fff) {
                // Add 1, but also unset the free bit
                newSlot = new Slot(generation: (ushort)(Generation + 1 - 0x8000), index: valueIndex);
            } else {
                // Rare case: wrap the generation counter.
                // Technically this could cause aliasing (and thus a use-after-free), but realistically won't happen.
                newSlot = new Slot(generation: 0, index: valueIndex);
            }

            return (newSlot, Index);
        }
        
        public Slot WithMovedValue(ushort newValueIndex) {
            return new Slot(index: newValueIndex, generation: Generation);
        }
        
        public Slot ToClearedSlot(ushort? nextFree) {
#if DEBUG // Skip this check normally, but throw in debug to fail loudly
            if (!IsOccupied) {
                throw new Exception("DenseHandleMap tried to double free a slot");
            }
#endif
            // This works because the *next* free slot cannot be the first slot. Gotta save every bit! 
            return new Slot(generation: (ushort)(Generation | 0x8000), index: nextFree ?? 0);
        }
    }
}