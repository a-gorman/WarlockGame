using System;
using System.Collections.Generic;
using WarlockGame.Core.Game.Sim.Perks;
using WarlockGame.Core.Game.Util;
using WarlockGame.Core.Game.Util.Collection;

namespace WarlockGame.Core.Game.Sim;

class EventManager {

    public readonly UnkeyedArglessEvent SimRestarted = new();
    public readonly KeyedEvent<int, Perk> PerkPicked = new();
    public readonly KeyedEvent<int, int[]> SpellsPicked = new();
    
    public void OnSimRestarted() {
        foreach (var subscription in SimRestarted.Subscriptions) {
            subscription.Invoke();
        }
    }
    
    public class KeyedEvent<TKey, TEvent> where TKey: notnull where TEvent: notnull {
        private DenseHandleMap<Action<TKey, TEvent>> UnkeyedSubscriptions { get; } = [];
        private Dictionary<TKey, DenseHandleMap<Action<TKey, TEvent>>> KeyedSubscriptions { get; } = new();
        
        public Handle SubscribeToAll(Action<TKey, TEvent> action) {
            return UnkeyedSubscriptions.Add(action);
        }

        public bool UnsubscribeFromAll(Handle handle) {
            return UnkeyedSubscriptions.Remove(handle);
        }
        
        public Handle SubscribeToKey(TKey key, Action<TKey, TEvent> action) {
            var actions = KeyedSubscriptions.GetOrAdd(key, _ => new DenseHandleMap<Action<TKey, TEvent>>());
            return actions.Add(action);
        }
    
        public bool UnsubscribeFromKey(TKey key, Handle handle) {
            if (KeyedSubscriptions.TryGetValue(key, out var actions)) {
                return actions.Remove(handle);
            }

            return false;
        }
        
        public void Invoke(TKey key, TEvent eventValue) {
            foreach (var action in UnkeyedSubscriptions) {
                action.Invoke(key, eventValue);
            }

            if (KeyedSubscriptions.TryGetValue(key, out var keySubscriptions)) {
                foreach (var action in keySubscriptions) {
                    action.Invoke(key, eventValue);
                }
            }
        }
    }
    
    public class UnkeyedEvent<T> where T: notnull {
        public List<Action<T>> Subscriptions { get; } = [];
    }
    
    public class UnkeyedArglessEvent {
        public DenseHandleMap<Action> Subscriptions { get; } = new();
        
        public Handle Subscribe(Action action) {
            return Subscriptions.Add(action);
        }
    
        public bool Unsubscribe(Handle handle) {
            return Subscriptions.Remove(handle);
        }
    }
}