namespace Celeste.Mod.CelesteReplayRecorder;

public class CelesteReplayRecorderModuleSettings : EverestModuleSettings {
    public bool Enabled {
        get;
        set {
            if (field != value) {
                CelesteReplayRecorderModule.EnabledSet(value);
            }
            
            field = value;
        }
    } = true;

    [SettingMinLength(1)] [SettingMaxLength(64)]
    public string ReplayFolder { get; set; } = "GameReplays";
    
    
}