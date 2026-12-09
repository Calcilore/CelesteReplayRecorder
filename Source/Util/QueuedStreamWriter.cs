using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.CelesteReplayRecorder.Util;

/// <summary>
/// Wrapper around a StreamWriter that queues all writes/flushes and
/// executes each asynchronously. It does this instead of synchronous
/// operations (as we don't want to block the main thread) and
/// asynchronous operations (as those aren't queued).
///
/// Inspired by https://github.com/SpiritsUnite/CelesteInputHistory/blob/master/InputHistory/QueuedStreamWriter.cs
/// </summary>
public class QueuedStreamWriter(string path) : StreamWriter(path) {
    private readonly StringBuilder _buffer = new();
    private Task _currentTask;

    public void WriteLineQueued(string value) {
        _buffer.Append(value);
        _buffer.Append('\n');
    }

    private void DoTask(Func<Task> task) {
        if (_currentTask == null) {
            _currentTask = Task.Run(task);
            return;
        }

        Task current = _currentTask;
        _currentTask = Task.Run(async () => {
            await current;
            await task();
        });
    }

    public void FlushQueued() {
        string value = _buffer.ToString();
        _buffer.Clear();
        
        DoTask(async () => {
            await base.WriteAsync(value);
            await base.FlushAsync();
        });
    }
    
    public void CloseQueued() {
        string value = _buffer.ToString();
        _buffer.Clear();
        
        DoTask(async () => {
            await base.WriteAsync(value);
            await base.FlushAsync();
            base.Close();
        });
    }
}
