using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using WarlockGame.Core.Game.Log;

namespace WarlockGame.Core.Game.UI.Components.Basic;

sealed class Grid : InterfaceComponent {
    // Columns, rows
    public Cell[,] Cells { get; }
    
    public FieldDefinition[] RowDefinitions { get; }
    public FieldDefinition[] ColumnDefinitions { get; }
    
    public Grid(int x, int y, int columns, int columnWidth, int rows, int rowHeight): this(columns, rows) {
        Layout = Layout.WithBoundingBox(x, y, columns * columnWidth, rows * rowHeight);
        Cells = CreateCells(columns, rows);
        RowDefinitions = CreateUniformDefinitions(rows, FieldDefinition.AutoSized());
        ColumnDefinitions = CreateUniformDefinitions(columns, FieldDefinition.AutoSized());
    }
    
    public Grid(int columns = 1, int rows = 1) {
        Cells = CreateCells(columns, rows);
        RowDefinitions = CreateUniformDefinitions(rows, FieldDefinition.AutoSized());
        ColumnDefinitions = CreateUniformDefinitions(columns, FieldDefinition.AutoSized());
    }

    private Grid(ICollection<FieldDefinition> columns, ICollection<FieldDefinition> rows) {
        Cells = CreateCells(columns.Count, rows.Count);
        RowDefinitions = rows.ToArray();
        ColumnDefinitions = columns.ToArray();
    }

    public static Grid FromDefinitions(ICollection<FieldDefinition> columns, ICollection<FieldDefinition> rows) {
        return new Grid(columns, rows);
    }

    public static Grid WithUniformRows(int rows, ICollection<FieldDefinition> columns) {
        return new Grid(columns, CreateUniformDefinitions(rows, FieldDefinition.AutoSized()));
    }
    
    public static Grid SingleColumn(InterfaceComponent[] components, ClickableState clickable = ClickableState.Ignore, Layout layout = default) {
        var grid = new Grid(rows: components.Length) {
            Clickable = clickable,
            Layout = layout
        };

        for (int r = 0; r < components.Length; r++) {
            grid.AddComponentToCell(components[r], row: r, column: 0);
        }
        return grid;
    }
    
    public static Grid SingleRow(InterfaceComponent[] components, ClickableState clickable = ClickableState.Ignore, Layout layout = default) {
        var grid = new Grid(columns: components.Length) {
            Clickable = clickable,
            Layout = layout
        };
        
        for (int c = 0; c < components.Length; c++) {
            grid.AddComponentToCell(components[c], row: 0, column: c);
        }
        return grid;
    }
    
    private Cell[,] CreateCells(int columns, int rows) {
        if (columns < 1 || rows < 1) {
            Logger.Warning($"Created grid with no cells, Columns: {columns}, Rows: {rows}", Logger.LogType.Interface);
        }
        
        var cells = new Cell[columns, rows];
        for (int c = 0; c < columns; c++) {
            for (int r = 0; r < rows; r++) {
                var cell = new Cell();
                AddComponent(cell);
                cells[c, r] = cell;
            }
        }

        return cells;
    }
    
    private static FieldDefinition[] CreateUniformDefinitions(int number, FieldDefinition definition) {
        var definitions = new FieldDefinition[number];
        for (int i = 0; i < number; i++) {
            // This is safe because field definitions are value types
            definitions[i] = definition;
        }
        return definitions;
    }

    public void AddComponentToCell(InterfaceComponent component, int row, int column) {
        Cells[column, row].AddComponent(component);
    }

    public override void RefreshBounds(Rectangle parentBounds) {
        base.RefreshBounds(parentBounds);
        
        var columns = ColumnDefinitions.Length;
        var rows = RowDefinitions.Length;

        var widthPerWeight = CalculateSizePerWeight(ColumnDefinitions, BoundingBox.Width);
        var heightPerWeight = CalculateSizePerWeight(RowDefinitions, BoundingBox.Height);
        
        int currentWidth = 0;
        for (int c = 0; c < columns; c++) {
            int currentHeight = 0;
            var columnDef = ColumnDefinitions[c];
            int columnWidth = Math.Clamp(columnDef.AutoSizeWeight * widthPerWeight, min: columnDef.MinSize, max: columnDef.MaxSize);
            for (int r = 0; r < rows; r++) {
                var rowDef = RowDefinitions[r];
                int rowHeight = Math.Clamp(rowDef.AutoSizeWeight * heightPerWeight, min: rowDef.MinSize, max: rowDef.MaxSize);
                
                var cell = Cells[c, r];
                cell.Layout = Layout.WithBoundingBox(currentWidth, currentHeight, columnWidth, rowHeight);
                currentHeight += rowHeight;
            }

            currentWidth += columnWidth;
        }
    }
    
    private static int CalculateSizePerWeight(FieldDefinition[] axisDefinitions, int totalAxisSize) {
        Span<ushort?> fixedColumnSizes = stackalloc ushort?[axisDefinitions.Length];
        for (int i = 0; i < axisDefinitions.Length; i++) {
            var axisDef = axisDefinitions[i];
            if (axisDef.AutoSizeWeight == 0) {
                fixedColumnSizes[i] = axisDef.MinSize; // Min and max are the same in this case
            }
        }
        
        int sizePerWeight;
        bool newFixedSizeFields;
        do {
            newFixedSizeFields = false;
            
            // We ignore all columns that have a fixed size, including if they have hit their max size
            var totalAxisWeight = 0;
            var reservedSize = 0;
            for (var i = 0; i < axisDefinitions.Length; i++) {
                totalAxisWeight += fixedColumnSizes[i] == null ? axisDefinitions[i].AutoSizeWeight : 0;
                reservedSize += fixedColumnSizes[i] ?? 0;
            }
            
            // We could optimize this somewhat by finding the least common multiple to help prevent quantization errors.
            if (totalAxisWeight == 0) {
                // This choice is arbitrary. Any number will do, but we don't want a div by 0.
                return 0;
            }
            
            // If we hit 0 or below, then tough, the boxes will get clipped like any other nested interface component.
            var remainingSize = Math.Max(0, totalAxisSize - reservedSize);

            sizePerWeight = remainingSize / totalAxisWeight;

            // Check for columns that violate their min/max constraints. If any do, lock them and try again.
            for (int i = 0; i < axisDefinitions.Length; i++) {
                if (fixedColumnSizes[i] != null) continue;
                var axisDef = axisDefinitions[i];
                if (axisDef.MaxSize < axisDef.AutoSizeWeight * sizePerWeight) {
                    newFixedSizeFields = true;
                    fixedColumnSizes[i] = axisDef.MaxSize;
                } else if (axisDef.MinSize > axisDef.AutoSizeWeight * sizePerWeight) {
                    newFixedSizeFields = true;
                    fixedColumnSizes[i] = axisDef.MinSize;
                }
            }
        } while (newFixedSizeFields);

        return sizePerWeight;
    }

    public sealed class Cell: InterfaceComponent {
        public Cell() {
            // If the parent grid is clickable, assume we want to be able to click all the individual cells as well.
            Clickable = ClickableState.PassThrough;
        }
    }
    
    // Either a column or a row
    public readonly struct FieldDefinition {
        public readonly ushort MinSize;
        public readonly ushort MaxSize;
        // Zero indicates not auto-sized
        public readonly ushort AutoSizeWeight;
        
        private FieldDefinition(ushort minSize, ushort maxSize, ushort autoSizeWeight) {
            Debug.Assert(maxSize >= minSize);
            MinSize = minSize;
            MaxSize = Math.Max(minSize, maxSize);
            AutoSizeWeight = autoSizeWeight;
        }

        public static FieldDefinition FixedSize(ushort size) {
            return new FieldDefinition(minSize: size, maxSize: size, autoSizeWeight: 0);
        }
        
        public static FieldDefinition AutoSized(ushort weighting = 1, ushort minimumSize = 0, ushort maximumSize = ushort.MaxValue) {
            return new FieldDefinition(minSize: minimumSize, maxSize: maximumSize, autoSizeWeight: weighting);
        }
    }
}