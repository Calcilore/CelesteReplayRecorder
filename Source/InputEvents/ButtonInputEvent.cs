using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using Monocle;

namespace Celeste.Mod.CelesteReplayRecorder.InputEvents;

public class ButtonInputEvent : InputEvent {
    private readonly VirtualButton _button;
    private readonly List<int> _values = [];
    private readonly List<string> _tasChars;

    public ButtonInputEvent(VirtualButton button, List<string> tasChars) {
        _button = button;
        _tasChars = tasChars;
        
        // Keyboard Inputs
        int index = 0;
        foreach (Keys key in button.Binding.Keyboard) {
            if (MInput.Keyboard.Check(key)) {
                _values.Add(index);
            }

            index++;
        }
        
        // Hack to deal with Pause and ESC being different.
        if (button == Input.Pause) {
            if (Input.ESC.Check) {
                _values.Add(index);
            }

            index++;
        }
        
        // Mouse inputs (seen as a part of keyboard inputs)
        foreach (MInput.MouseData.MouseButtons mouseButton in button.Binding.Mouse) {
            if (MInput.Mouse.Check(mouseButton)) {
                _values.Add(index);
            }

            index++;
        }

        // Controller inputs (seen as separate, we reset control index)
        index = 0;
        foreach (Buttons padButton in button.Binding.Controller) {
            if (MInput.GamePads[button.GamepadIndex].Check(padButton, button.Threshold)) {
                _values.Add(index);
            }

            index++;
        }
    }

    public override bool Extends(InputEvent other) {
        if (other is not ButtonInputEvent e) {
            return false;
        }

        if (e._button != _button || e._values.Count != _values.Count) {
            return false;
        }

        return _values.Zip(e._values).All(i => i.First == i.Second);
    }

    public override List<string> ToTasInput() {
        return _values.Select(v => v < _tasChars.Count ? _tasChars[v] : _tasChars[^1]).ToList();
    }
}