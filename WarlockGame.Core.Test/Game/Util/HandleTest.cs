using FluentAssertions;
using JetBrains.Annotations;
using WarlockGame.Core.Game.Util;
using WarlockGame.Core.Game.Util.Collection;
using Xunit;

namespace WarlockGame.Core.Test.Game.Util;

[TestSubject(typeof(Handle))]
public class HandleTest {

    [Fact]
    public void DoesAliasMemory() {
        var id = new Handle(7, 2).Id;

        id.Should().Be((2 << 16) + 7);
    }
}