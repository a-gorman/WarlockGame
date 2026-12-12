using FluentAssertions;
using JetBrains.Annotations;
using Microsoft.Xna.Framework;
using WarlockGame.Core.Game.UI.Components.Basic;
using Xunit;

namespace WarlockGame.Core.Test.Game.UI.Components.Basic;

[TestSubject(typeof(Grid))]
public class GridTest {

    [Fact]
    public void CanComputeAutoAndFixedFieldSizesCorrectly() {
        Grid.FieldDefinition[] rowDefs = [
            Grid.FieldDefinition.AutoSized(weighting: 1, maximumSize: 10),  // 8
            Grid.FieldDefinition.AutoSized(weighting: 1, minimumSize: 0),   // 8
            Grid.FieldDefinition.FixedSize(size: 3),                        // 3
            Grid.FieldDefinition.AutoSized(minimumSize: 10, weighting: 1),  // 10
            Grid.FieldDefinition.AutoSized(weighting: 2),                   // 16
            Grid.FieldDefinition.AutoSized(weighting: 2, maximumSize: 3)    // 3
        ];
        
        Grid.FieldDefinition[] columnDefs = [
            Grid.FieldDefinition.AutoSized(weighting: 1),
            Grid.FieldDefinition.AutoSized(weighting: 4)
        ];
        
        var grid = Grid.FromDefinitions(rows: rowDefs, columns: columnDefs);
        
        grid.RefreshBounds(new Rectangle(0, 0, 10, 48));

        ushort[] expectedRowHeights = [8, 8, 3, 10, 16, 3];
        ushort[] expectedColumnWidths = [2, 8];

        for (var c = 0; c < grid.Cells.GetLength(0); c++) {
            for (var r = 0; r < grid.Cells.GetLength(1); r++) {
                var cell = grid.Cells[c, r];
                cell.Layout.Width.Should().Be(expectedColumnWidths[c]);
                cell.Layout.Height.Should().Be(expectedRowHeights[r]);
            }
        }
    }
}