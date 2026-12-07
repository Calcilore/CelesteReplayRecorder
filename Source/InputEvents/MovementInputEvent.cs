using System.Collections.Generic;

namespace Celeste.Mod.CelesteReplayRecorder.InputEvents;

public class MovementInputEvent : InputEvent {
    // public Vector2 Value { get; } = Input.Feather.Value;
    public int X { get; } = (int)Input.MoveX;
    public int Y { get; } = (int)Input.MoveY;
    
    public override bool Extends(InputEvent other) {
        if (other is not MovementInputEvent e) {
            return false;
        }

        return X == e.X && Y == e.Y; // TODO: Analog
    }
    
    public override List<string> ToTasInput() {
        // TODO: Analog
        List<string> output = [];
        if (X == 1) output.Add("R");
        else if (X == -1) output.Add("L");
        if (Y == 1) output.Add("D");
        else if (Y == -1) output.Add("U");
        
        return output;
    }
}