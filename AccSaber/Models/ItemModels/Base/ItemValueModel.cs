using AccSaber.Models.Base;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.ItemModels.Base
{
    [UsedImplicitly]
    internal abstract class ItemValueModel : IModel
    {
        [JsonIgnore]
        public System.Guid ItemId { get; set; }

        public virtual void Propagate() { }
    }
}
