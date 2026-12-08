using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Celeste.Mod.CelesteReplayRecorder.InputEvents;
using Celeste.Mod.CelesteReplayRecorder.Util;
using Microsoft.Xna.Framework;
using On.Monocle;

namespace Celeste.Mod.CelesteReplayRecorder;

public class CelesteReplayRecorderModule : EverestModule {
    public static CelesteReplayRecorderModule Instance { get; private set; }

    public override Type SettingsType => typeof(CelesteReplayRecorderModuleSettings);
    public static CelesteReplayRecorderModuleSettings Settings => (CelesteReplayRecorderModuleSettings) Instance._Settings;

    public override Type SessionType => typeof(CelesteReplayRecorderModuleSession);
    public static CelesteReplayRecorderModuleSession Session => (CelesteReplayRecorderModuleSession) Instance._Session;

    public override Type SaveDataType => typeof(CelesteReplayRecorderModuleSaveData);
    public static CelesteReplayRecorderModuleSaveData SaveData => (CelesteReplayRecorderModuleSaveData) Instance._SaveData;

    private static int _deathCount;
    private static QueuedStreamWriter _replayWriter;
    private static InputsEvent _lastInputsEvent;
    private static bool _hasEnteredRoom;

    public CelesteReplayRecorderModule() {
        Instance = this;
        
#if DEBUG
        // debug builds use verbose logging
        Logger.SetLogLevel(nameof(CelesteReplayRecorderModule), LogLevel.Verbose);
#else
        // release builds use info logging to reduce spam in log files
        Logger.SetLogLevel(nameof(CelesteReplayRecorderModule), LogLevel.Info);
#endif
    }

    public override void Load() {
        Everest.Events.Level.OnEnter += LevelEntered;
        Everest.Events.Level.OnExit += LevelExited;
        Everest.Events.Level.OnLoadLevel += RoomEntered;
        Everest.Events.Player.OnDie += PlayerDied;
        Engine.Update += Update;
    }
    
    public override void Unload() {
        Everest.Events.Level.OnEnter -= LevelEntered;
        Everest.Events.Level.OnExit -= LevelExited;
        Everest.Events.Level.OnLoadLevel -= RoomEntered;
        Everest.Events.Player.OnDie -= PlayerDied;
        Engine.Update -= Update;
    }

    public static void EnabledSet(bool value) {
        if (value) {
            return;
        }
        
        WriteLastEvent();
        _replayWriter?.CloseQueued();
        _replayWriter = null;
    }

    private void LevelEntered(Session session, bool fromSaveData) {
        if (!Settings.Enabled) {
            return;
        }
        
        WriteLastEvent();
        _replayWriter?.CloseQueued();

        string path = Path.Combine(Everest.PathGame, Settings.ReplayFolder);
        Directory.CreateDirectory(path);
        string mapName = session.Area.SID
            .Replace(Path.DirectorySeparatorChar, '_')
            .Replace(Path.AltDirectorySeparatorChar, '_');

        string loadCommand = "console ";
        if (session.Area.Mode == AreaMode.Normal) {
            loadCommand += "load";
        }
        else if (session.Area.Mode == AreaMode.BSide) {
            loadCommand += "hard";
            mapName += "_B";
        }
        else if (session.Area.Mode == AreaMode.CSide) {
            loadCommand += "rmx2";
            mapName += "_C";
        }

        string fileName = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss_") + mapName + ".tas";

        _deathCount = 0;
        _hasEnteredRoom = false;
        _replayWriter = new QueuedStreamWriter(Path.Combine(path, fileName));
        if (fromSaveData && session.RespawnPoint.HasValue) {
            _replayWriter.WriteLineQueued($"{loadCommand} {session.Area.SID} {session.RespawnPoint.Value.X} {session.RespawnPoint.Value.Y} 0 0");
        }
        else {
            _replayWriter.WriteLineQueued(loadCommand + " " + session.Area.SID);
        }
        
        Logger.Info("ReplayRecorder", $"Starting recording to {fileName}");
    }

    private static void LevelExited(Level level, LevelExit exit, LevelExit.Mode mode, Session session, HiresSnow snow) {
        WriteLastEvent();

        if (mode is LevelExit.Mode.Restart or LevelExit.Mode.GoldenBerryRestart) {
            return;
        }
        
        _replayWriter?.CloseQueued();
        _replayWriter = null;
        
        Logger.Info("ReplayRecorder", "Stopped recording");
    }

    private static void RoomEntered(Level level, Player.IntroTypes playerIntro, bool isFromLoader) {
        _hasEnteredRoom = true;
        
        // Write the currently active inputs so that the comment will split the event in 2
        WriteLastEvent();
        _replayWriter?.WriteLineQueued("# " + level.Session.LevelData.Name);
        _replayWriter?.FlushQueued();
    }

    private static void PlayerDied(Player player) {
        _deathCount++;
        
        // Write the currently active inputs so that the comment will split the event in 2
        WriteLastEvent();
        _replayWriter?.WriteLineQueued($"# Death {_deathCount}");
    }

    private static void Update(Engine.orig_Update orig, Monocle.Engine self, GameTime gameTime) {
        orig(self, gameTime);

        if (!Settings.Enabled || _replayWriter == null || !_hasEnteredRoom) {
            return;
        }

        InputsEvent inputs = GetInputEvents();
        
        // If the inputs are the same as the previous frame, we can keep the state and increment the frame counter.
        // Celeste Studio clamps frame times to 9999, so we have to split them into multiple lines if it exceeds 9999
        // inputs.Extends will always return false if _lastInputsEvent is null
        if (inputs.Extends(_lastInputsEvent) && _lastInputsEvent.Frames < 9999) {
            _lastInputsEvent.Frames++;
            return;
        }
        
        // start a new event, and write the old one
        WriteLastEvent();
        _lastInputsEvent = inputs;
    }

    private static void WriteLastEvent() {
        if (_replayWriter == null || _lastInputsEvent == null) {
            return;
        }
        
        List<string> objects = [$"{_lastInputsEvent.Frames,4}"];
        objects.AddRange(_lastInputsEvent.Events.SelectMany(e => e.ToTasInput()));
        
        _replayWriter.WriteLineQueued(string.Join(",", objects));
        _lastInputsEvent = null;
    }

    private static InputsEvent GetInputEvents() {
        return new InputsEvent([
            new MovementInputEvent(),
            new ButtonInputEvent(Input.Jump, ["J", "K"]),
            new ButtonInputEvent(Input.Dash, ["C", "X"]),
            new ButtonInputEvent(Input.CrouchDash, ["Z", "V"]),
            new ButtonInputEvent(Input.Grab, ["G", "H"]),
            new ButtonInputEvent(Input.Pause, ["S"]),
            new ButtonInputEvent(Input.QuickRestart, ["Q"]),
            new ButtonInputEvent(Input.Talk, ["N"]),
        ]);
    }
}
