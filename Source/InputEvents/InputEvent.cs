using System.Collections.Generic;

namespace Celeste.Mod.CelesteReplayRecorder.InputEvents;

public abstract class InputEvent {
    public abstract bool Extends(InputEvent other);
    public abstract List<string> ToTasInput();
}