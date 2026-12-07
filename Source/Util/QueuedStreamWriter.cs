using System.IO;
using System.Threading.Tasks;

namespace Celeste.Mod.CelesteReplayRecorder.Util;

/// <summary>
/// Wrapper around a StreamWriter that queues all writes/flushes and
/// executes each asynchronously. It does this instead of synchronous
/// operations (as we don't want to block the main thread) and
/// asynchronous operations (as those aren't queued).
///
/// Copied from https://github.com/SpiritsUnite/CelesteInputHistory/blob/master/InputHistory/QueuedStreamWriter.cs
/// </summary>
public class QueuedStreamWriter(string path) : StreamWriter(path) {
    private Task _currentTask;

    public void WriteLineQueued(string value) {
        if (_currentTask == null) {
            _currentTask = base.WriteLineAsync(value);
            return;
        }

        Task task = _currentTask;
        _currentTask = Task.Run(async () => {
            await task;
            await base.WriteLineAsync(value);
        });
    }

    public void CloseQueued() {
        if (_currentTask == null) {
            base.Close();
            return;
        }

        Task task = _currentTask;
        _currentTask = Task.Run(async () => {
            await task;
            base.Close();
        });
    }

    public void FlushQueued() {
        if (_currentTask == null) {
            _currentTask = base.FlushAsync();
            return;
        }

        Task task = _currentTask;
        _currentTask = Task.Run(async () => {
            await task;
            await base.FlushAsync();
        });
    }
}
