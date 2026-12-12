using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.Xna.Framework.Input;
using WarlockGame.Core.Game.Input;
using WarlockGame.Core.Game.Log;
using WarlockGame.Core.Game.Util;

namespace WarlockGame.Core.Game;

static class Configuration {
    // Window settings
    public static string WindowName { get; set; } = null!;
    public static ushort ScreenWidth { get; set; }
    public static ushort ScreenHeight { get; set; }
    public static bool BorderlessWindow { get; set; }
    
    // Player Settings
    public static string? PlayerName { get; set; }
    public static Color? PreferredColor { get; set; }
    
    // Interface settings
    public static Dictionary<Keys, InputAction> KeyMappings { get; set; } = null!;
    public static bool LogDisplayVisible { get; set; }
    public static int EdgeScrollWidthTop { get; set; }
    public static int EdgeScrollWidthBottom { get; set; }
    public static int EdgeScrollWidthLeft { get; set; }
    public static int EdgeScrollWidthRight { get; set; }
    public static float EdgeScrollSpeed { get; set; }
    public static float KeyScrollSpeed { get; set; }
    public static float MouseLookSensitivity { get; set; }
    public static int MapEdgeScrollLimitBoundary { get; set; }
    public static bool ColorblindMode { get; set; }
    
    // Sound settings
    public static float Volume { get; set; }
    public static bool MuteWhenNotFocused { get; set; }
    
    // Game settings
    public static float SimSpeedFactor { get; set; }
    
    // Debug settings
    public static bool Server { get; set; }
    public static bool Client { get; set; }
    public static string JoinIp { get; set; } = null!;
    public static bool RestartOnJoin { get; set; }
    public static int[]? StartingSpellIds { get; set; }
    public static Logger.Level LogDisplayLevel { get; set; }
    public static Logger.Level LogDedupeLevel { get; set; }
    public static bool DebugBoundingBoxVisualize { get; set; }
    public static bool DebugAoeVisualize { get; set; }
    public static string LogFileName { get; set; } = "logs";


    public static void ParseArgs(IConfigurationRoot args) {
        WindowName = args["windowName"] ?? "WarlockGame";
        ScreenHeight = args["screenHeight"]?.Let(ushort.Parse) ?? 1080;
        ScreenWidth = args["screenWidth"]?.Let(ushort.Parse) ?? 1920;
        BorderlessWindow = args["borderlessWindow"]?.Let(bool.Parse) ?? true;
        
        SimSpeedFactor = args["simulationSpeedFactor"]?.Let(float.Parse) ?? 1.0f;
        
        PlayerName = args["player:name"];
        PreferredColor = args["player:color"]?.Let(s => System.Drawing.Color.FromName(s).Let(c => new Color(c.R, c.G, c.B, c.A)));
        
        Volume = args["audio:masterVolume"]?.Let(x => Math.Clamp(float.Parse(x), 0f, 1f)) ?? 1.0f;
        MuteWhenNotFocused = args.BoolKey("audio:muteWhenNotFocused");
        
        MapEdgeScrollLimitBoundary = args["interface:mapEdgeScrollLimitBoundary"]?.Let(int.Parse) ?? 0;
        EdgeScrollWidthTop = args["interface:edgeScrollWidthTop"]?.Let(int.Parse) ?? 20;
        EdgeScrollWidthBottom = args["interface:edgeScrollWidthBottom"]?.Let(int.Parse) ?? 20;
        EdgeScrollWidthLeft = args["interface:edgeScrollWidthLeft"]?.Let(int.Parse) ?? 20;
        EdgeScrollWidthRight = args["interface:edgeScrollWidthRight"]?.Let(int.Parse) ?? 20;
        
        EdgeScrollSpeed = args["interface:edgeScrollSpeed"]?.Let(int.Parse) ?? 7;
        KeyScrollSpeed = args["interface:keyScrollSpeed"]?.Let(int.Parse) ?? 6;
        
        MouseLookSensitivity = args["interface:middleMouseLookSensitivity"]?.Let(int.Parse) ?? 1;
        ColorblindMode = args["accessibility:colorblindMode"]?.Let(bool.Parse) ?? false;
        
        KeyMappings = new Dictionary<Keys, InputAction> {
            { ParseKey(args["keymap:spell1"], Keys.Q), InputAction.Spell1 },
            { ParseKey(args["keymap:spell2"], Keys.W), InputAction.Spell2 },
            { ParseKey(args["keymap:spell3"], Keys.E), InputAction.Spell3 },
            { ParseKey(args["keymap:spell4"], Keys.R), InputAction.Spell4 },
            { ParseKey(args["keymap:spell5"], Keys.T), InputAction.Spell5 },
            { ParseKey(args["keymap:spell6"], Keys.D), InputAction.Spell6 },
            { ParseKey(args["keymap:spell7"], Keys.F), InputAction.Spell7 },
            { ParseKey(args["keymap:spell8"], Keys.G), InputAction.Spell8 },
            { ParseKey(args["keymap:spell9"], Keys.C), InputAction.Spell9 },
            { ParseKey(args["keymap:spell10"], Keys.V), InputAction.Spell10 },
            { ParseKey(args["keymap:centerCamera"], Keys.Space), InputAction.CenterCamera },
            { ParseKey(args["keymap:moveUp"], Keys.Up), InputAction.MoveUp },
            { ParseKey(args["keymap:moveDown"], Keys.Down), InputAction.MoveDown },
            { ParseKey(args["keymap:moveLeft"], Keys.Left), InputAction.MoveLeft },
            { ParseKey(args["keymap:moveRight"], Keys.Right), InputAction.MoveRight },
            { ParseKey(args["keymap:exit"], Keys.Escape), InputAction.Exit },
            { ParseKey(args["keymap:pause"], Keys.P), InputAction.Pause },
            { ParseKey(args["keymap:openCommandInput"], Keys.Enter), InputAction.OpenCommandInput },
        };
        
        LogDisplayLevel = args["debug:logDisplayLevel"]?.Let(x => Logger.Level.ParseOrNull(x, true)) ?? Logger.Level.ERROR;
        LogDisplayVisible = args["debug:logDisplayVisible"]?.Let(bool.Parse) ?? true;
        LogDedupeLevel = args["debug:logDedupeLevel"]?.Let(x => Logger.Level.ParseOrNull(x, true)) ?? Logger.Level.ERROR;
        
        Client = args["debug:autoStartClient"]?.Let(bool.Parse) ?? false;
        Server = args["debug:autoStartServer"]?.Let(bool.Parse) ?? false;
        RestartOnJoin = args["debug:autoRestartOnJoin"]?.Let(bool.Parse) ?? false;
        JoinIp = args["debug:joinIp"] ?? "localhost";
        DebugBoundingBoxVisualize = args["debug:boundingBoxVisualize"]?.Let(bool.Parse) ?? false;
        DebugAoeVisualize = args["debug:aoeVisualize"]?.Let(bool.Parse) ?? false;
        LogFileName = args["debug:logFileName"] ?? LogFileName;

#if DEBUG
        StartingSpellIds = args["debug:startingSpellIds"]?.Split(",").Select(int.Parse).ToArray();
#endif
    }

    private static Keys ParseKey(string? str, Keys defaultValue) {
        return Enum.TryParse(str, true, out Keys key) ? key : defaultValue;
    }

    private static bool BoolKey(this IConfigurationRoot config, string key, bool defaultValue = false) {
        var value = config[key];
        return value == null ? defaultValue : bool.Parse(value);
    }
}