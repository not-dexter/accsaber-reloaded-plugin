using AccSaber.Utils;
using Newtonsoft.Json;

namespace AccSaber.Models.Base
{
    internal abstract class CategoryModel : ICategoryModel
    {
        [JsonIgnore]
        CategoryUtils ICategoryModel.CategoryHelper { get => CategoryHelper; set => CategoryHelper = value; }

        [JsonIgnore]
        private protected CategoryUtils CategoryHelper = null!;

        public abstract APCategory? Category { get; set; }

        public CategoryModel() { }

        public CategoryModel(CategoryUtils utils)
        {
            CategoryHelper = utils;
        }
    }
}
