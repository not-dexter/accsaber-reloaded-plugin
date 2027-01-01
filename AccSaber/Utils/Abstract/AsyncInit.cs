using System;
using System.Threading.Tasks;
using Zenject;

namespace AccSaber.Utils.Abstract
{
    public abstract class AsyncInit : IInitializable
    {
        private readonly object gate = new();

        private TaskCompletionSource<bool> load = NewLoad();
        private bool started;
        private bool allowLoad = true;

        protected bool AllowLoad
        {
            get { lock (gate) return allowLoad; }
            set { lock (gate) allowLoad = value; }
        }

        public Task LoadTask => LoadInit();

        public Task LoadInit()
        {
            lock (gate)
                return load.Task;
        }

        public Task SetLoadInitTask()
        {
            TaskCompletionSource<bool> current;

            lock (gate)
            {
                if (!allowLoad)
                    return Task.CompletedTask;

                if (started && !load.Task.IsCompleted)
                    return load.Task;

                if (started)
                    load = NewLoad();

                started = true;
                current = load;
            }

            _ = RunLoadAsync(current);
            return current.Task;
        }

        private async Task RunLoadAsync(TaskCompletionSource<bool> completion)
        {
            try
            {
                await LoadInitTask();
                completion.TrySetResult(true);
            }
            catch (OperationCanceledException)
            {
                completion.TrySetCanceled();
            }
            catch (Exception e)
            {
                completion.TrySetException(e);
            }
        }

        private static TaskCompletionSource<bool> NewLoad() =>
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected abstract Task LoadInitTask();

        public virtual void Initialize() => _ = InitializeAndLogAsync();

        private async Task InitializeAndLogAsync()
        {
            try
            {
                await SetLoadInitTask();
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error!\n" + e);
            }
        }
    }
}
