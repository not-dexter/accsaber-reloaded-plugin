using System.Runtime.Serialization;
using AccSaber.Utils;
using IPA.Utilities.Async;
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

        public CategoryModel() { }

        public CategoryModel(CategoryUtils utils)
        {
            CategoryHelper = utils;
        }

        [OnDeserialized]
        private void OnCategoryDeserialized(StreamingContext context)
        {
            async void LoadThenCall()
            {
                await CategoryHelper.LoadTask;
                CategorySetup(CategoryHelper);
            }

            UnityMainThreadTaskScheduler.Factory.StartNew(LoadThenCall);
        }

        protected virtual void CategorySetup(CategoryUtils categoryHelper)
        {

        }
    }
}
