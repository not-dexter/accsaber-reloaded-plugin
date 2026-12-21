using AccSaber.API;
using Newtonsoft.Json;
using Zenject;

namespace AccSaber.Models.Base
{
    internal abstract class CallerModel : IInjectableModel
    {
        [JsonIgnore, Inject(Id = Consts.MiscConsts.ModId)] private protected readonly Throttler throttler = null!;
        [JsonIgnore, Inject] private protected readonly APIHandler api = null!;
    }
}
