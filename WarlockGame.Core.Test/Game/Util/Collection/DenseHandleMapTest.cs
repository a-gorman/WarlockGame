using FluentAssertions;
using JetBrains.Annotations;
using WarlockGame.Core.Game.Util.Collection;
using Xunit;

namespace WarlockGame.Core.Test.Game.Util.Collection;

[TestSubject(typeof(DenseHandleMap<>))]
public class DenseHandleMapTest {

    [Fact]
    public void CanRetrieveCorrectItem() {
        var map = new DenseHandleMap<int>();
        var handle1 = map.Add(10);
        var handle2 = map.Add(4);
        map.Get(handle1).Should().Be(10);
        map.Get(handle2).Should().Be(4);
    }
    
    [Fact]
    public void ContainsFalse_When_ItemDoesNotExist() {
        var map = new DenseHandleMap<int>();
        var handle = new Handle(0);
        map.Contains(handle).Should().BeFalse();
    }
    
    [Fact]
    public void IndicesAreReused() {
        var map = new DenseHandleMap<int>();
        var handle1 = map.Add(10);
        map.GetAt(0).Should().Be(10);
        
        map.Remove(handle1);
        var handle2 = map.Add(5);

        handle1.Index.Should().Be(handle2.Index);
        map.GetAt(0).Should().Be(5);
    }
    
    [Fact]
    public void RemovedHandlesDoNotAlias() {
        var map = new DenseHandleMap<int>();
        var handle1 = map.Add(10);
        map.Remove(handle1);
        var handle2 = map.Add(5);

        map.Contains(handle1).Should().BeFalse();
        map.Get(handle2).Should().Be(5);
    }

    [Fact]
    public void CanForeach() {
        var map = new DenseHandleMap<int>();
        var handle1 = map.Add(10);
        var handle2 = map.Add(5);
        var handle3 = map.Add(7);

        int counter = 0;
        foreach (var value in map) {
            counter += value;
        }

        counter.Should().Be(22);
    }
    
    [Fact]
    public void CanRemoveAll() {
        var map = new DenseHandleMap<int>();
        var handle1 = map.Add(10);
        var handle2 = map.Add(5);
        var handle3 = map.Add(7);

        map.Count.Should().Be(3);
        map.RemoveAll();
        map.Count.Should().Be(0);
    }
    
    [Fact]
    public void CanRemoveWhere() {
        var map = new DenseHandleMap<int>();
        var handle1 = map.Add(10);
        var handle2 = map.Add(5);
        var handle3 = map.Add(7);
        var handle4 = map.Add(3);

        map.Count.Should().Be(4);
        map.RemoveWhere(x => x > 6);
        map.Count.Should().Be(2);
        map.Get(handle2).Should().Be(5);
        map.Get(handle4).Should().Be(3);
    }
    
    [Fact]
    public void RemovingItemsKeepsIndicesCompact() {
        var map = new DenseHandleMap<int>();
        var handle1 = map.Add(10);
        var handle2 = map.Add(5);
        var handle3 = map.Add(7);

        map.Count.Should().Be(3);
        map.Remove(handle2);
        map.Count.Should().Be(2);
        
        // Check does not throw
        map.GetAt(0);
        map.GetAt(1);
    }
    
    [Fact]
    public void ComplexCase() {
        var map = new DenseHandleMap<int>();
        var handle1 = map.Add(10);
        var handle2 = map.Add(5);
        var handle3 = map.Add(7);

        map.Count.Should().Be(3);
        map.Remove(handle2);
        map.Count.Should().Be(2);
        
        // Check does not throw
        map.GetAt(0);
        map.GetAt(1);
    }
}