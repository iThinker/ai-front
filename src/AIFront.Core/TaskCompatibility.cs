#if NETSTANDARD2_1
namespace AIFront.Core;

static class TaskCompatibility
{
    public static async Task WaitAsync(this Task task, CancellationToken token)
    {
        var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using (token.Register(() => cancelled.TrySetCanceled(token)))
        {
            if (await Task.WhenAny(task, cancelled.Task).ConfigureAwait(false) != task)
                await cancelled.Task.ConfigureAwait(false);
            await task.ConfigureAwait(false);
        }
    }

    public static async Task<T> WaitAsync<T>(this Task<T> task, CancellationToken token)
    {
        await ((Task)task).WaitAsync(token).ConfigureAwait(false);
        return await task.ConfigureAwait(false);
    }
}
#endif
