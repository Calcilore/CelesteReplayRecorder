using System.Collections.Generic;
using System.Linq;
using Celeste.Mod.CelesteReplayRecorder.InputEvents;

namespace Celeste.Mod.CelesteReplayRecorder;

public class InputsEvent(List<InputEvent> events) {
    public List<InputEvent> Events { get; } = events;
    public int Frames { get; set; } = 1;

    public bool Extends(InputsEvent other) {
        if (other == null || other.Events.Count != Events.Count) {
            return false;
        }

        return Events.Zip(other.Events).All(e => e.First.Extends(e.Second));
    }
}