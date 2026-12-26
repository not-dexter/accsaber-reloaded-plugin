using System.Threading;
using System.Threading.Tasks;
using AccSaber.Utils.Misc;
using Zenject;

namespace AccSaber.Utils.Abstract
{
    public abstract class AsyncInit : IInitializable
    {
        private Task? loadTask;
        private readonly AsyncLock loadLock = new();
        private readonly object loadLockObj = new();

        protected bool allowLoad = true;

        public Task LoadTask => LoadInit();

        public async Task LoadInit()
        {
            if (loadTask is null)
                lock (loadLockObj)
                    if (loadTask is null) // check this again after locking, in case it was set while waiting for the lock
                        Monitor.Wait(loadLockObj);

            AsyncLock.Releaser locker = await loadLock.LockAsync();
            using (locker)
                await loadTask!;
        }

        public async Task SetLoadInitTask()
        {
            AsyncLock.Releaser locker = await loadLock.LockAsync();
            using (locker)
            {
                if (!allowLoad || (loadTask is not null && !loadTask.IsCompleted))
                    return;

                loadTask = LoadInitTaskInternal();

                lock (loadLockObj)
                    Monitor.PulseAll(loadLockObj);
            }
        }

        private async Task LoadInitTaskInternal()
        {
            try
            {
                await LoadInitTask();
            }
            catch (System.Exception e)
            {
                Plugin.Log.Error("There was an error!\n" + e);
            }
        }

        protected abstract Task LoadInitTask();

        public virtual void Initialize() => _ = SetLoadInitTask();
    }
}
