using AccSaber.Utils;
using Newtonsoft.Json;
using Zenject;

namespace AccSaber.Models.Base
{
    internal abstract class CategoryModel : ICategoryModel
    {
        [JsonIgnore, Inject]
        CategoryUtils ICategoryModel.CategoryHelper { get => CategoryHelper; set => CategoryHelper = value; }

        [JsonIgnore]
        private protected CategoryUtils CategoryHelper = null!;

        public abstract APCategory? Category { get; set; }
    }
}
