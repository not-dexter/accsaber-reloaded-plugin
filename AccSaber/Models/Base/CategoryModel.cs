using System.Runtime.Serialization;
using AccSaber.Utils;
using Newtonsoft.Json;

namespace AccSaber.Models.Base
{
    internal abstract class CategoryModel : ICategoryHelperModel
    {
        [JsonIgnore]
        CategoryUtils ICategoryHelperModel.CategoryHelper { get => CategoryHelper; set => CategoryHelper = value; }

        [JsonIgnore]
        private CategoryUtils CategoryHelper = null!;

        public abstract APCategory? Category { get; set; }

        public CategoryModel()
        {
        }

        public CategoryModel(CategoryUtils utils)
        {
            CategoryHelper = utils;
        }

        [OnDeserialized]
        private void OnCategoryDeserialized(StreamingContext context)
        {
            if (CategoryHelper.LoadTask.IsCompleted)
            {
                CategorySetup(CategoryHelper);
            }
            else
            {
                CategoryHelper.LoadTask.ContinueWith(_ => CategorySetup(CategoryHelper), System.Threading.Tasks.TaskContinuationOptions.OnlyOnRanToCompletion);
            }
        }

        protected virtual void CategorySetup(CategoryUtils categoryHelper) { }
    }
}
