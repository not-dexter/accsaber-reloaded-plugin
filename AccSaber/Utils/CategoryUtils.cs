using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Counter;
using AccSaber.Models;
using AccSaber.Utils.Abstract;
using Zenject;

namespace AccSaber.Utils
{
    internal sealed class CategoryUtils : AsyncInit, IInitializable
    {
        [Inject] private readonly APIHandler _api = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly Throttler _throttler = null!;
        [Inject] private readonly CalcUtils _calc = null!;

        private readonly Dictionary<string, AccSaberCategory> _categoryCacher = [];
        private readonly Dictionary<APCategory, string> _knownCategoryToCode = [with(4)];
        private readonly Dictionary<string, APCategory> _unknownCodeToCategory = [with(4)];
        private readonly Dictionary<APCategory, APCalc> _calcPerCategory = [with(4)];

        protected override async Task LoadInitTask()
        {
            List<AccSaberCategory>? categories = await _api.CallAPI_Json<List<AccSaberCategory>>(HelpfulPaths.APAPI_CATEGORIES, _throttler);

            if (categories is null)
            {
                Plugin.Log.Critical("Failed to fetch categories.");
                return;
            }

            // Use list here instead of hashSet since we know APCategory contains very few entries, thus list is faster than hashset for small amounts of values.
            List<string> knownCategoryNames = [with(Enum.GetNames(typeof(APCategory)))];

            foreach (AccSaberCategory category in categories)
            {
                _categoryCacher[category.Code] = category;

                string convertedCode = category.Code.Contains('_') ? category.Code[..category.Code.IndexOf('_')] : category.Code;

                if (convertedCode.Length > 1)
                    convertedCode = char.ToUpper(convertedCode[0]) + convertedCode[1..];

                if (knownCategoryNames.Contains(convertedCode))
                {
                    // Enum.Parse is ok here as the code above is confirming that the convertedCode is a name for this enum and will not throw an error.
                    APCategory apCategory = (APCategory)Enum.Parse(typeof(APCategory), convertedCode);
                    _knownCategoryToCode[apCategory] = category.Code;
                    _unknownCodeToCategory[category.Code] = apCategory;
                    knownCategoryNames.Remove(convertedCode);

                    if (category.ScoreCurve is null && category.WeightCurve is null)
                    {
                        Plugin.Log.Debug($"Category \"{apCategory}\" has no scoring or weighting curve, skipping calculator construction.");
                        continue;
                    }

                    try
                    {
                        _calcPerCategory[apCategory] = await _calc.GetAPCalcFromCategory(category);
                    }
                    catch (Exception e)
                    {
                        Plugin.Log.Error($"Cannot create AP calculation for category \"{apCategory}\" (code \"{category.Code}\").\n{e}");
                    }
                }
                else
                {
                    Plugin.Log.Warn($"Unknown curve code \"{category.Code}\".");
                }
            }

            if (knownCategoryNames.Count > 0)
                Plugin.Log.Warn("Some categories could not be mapped to known enum values.\nCategories: " + knownCategoryNames.Print());
        }

        public bool WaitForLoadTask()
        {
            if (LoadTask.IsCompleted)
                return true;

            if (IPA.Utilities.UnityGame.OnMainThread)
            {
                Plugin.Log.Warn("Cannot block the main thread! CategoryUtils call failed.");
                return false;
            }

            LoadTask.GetAwaiter().GetResult();
            return true;
        }

        public AccSaberCategory? GetCategory(string code) => _categoryCacher.TryGetValue(code, out AccSaberCategory category) ? category : null;

        public Guid? GetId(string code) => GetCategory(code)?.Id;

        public APCategory? ReloadedCategoryToCategory(string code)
        {
            if (!WaitForLoadTask())
                return null;

            AccSaberCategory? category = GetCategory(code);

            if (category is null)
                return null;

            return _unknownCodeToCategory[category.Code];
        }

        public CategoryId CategoryToCategoryId(string? category)
        {
            if (!Enum.TryParse(category, out APCategory apCategory))
                apCategory = APCategory.Overall;

            return CategoryToCategoryId(apCategory);
        }

        public CategoryId CategoryToCategoryId(APCategory category)
        {
            if (!WaitForLoadTask())
                throw new Exception("Cannot get category when load task has not finished.");

            return _knownCategoryToCode.TryGetValue(category, out string? code) ? (CategoryId)_categoryCacher[code] :
                throw new ArgumentException($"Category not found and backup is not known: {category}");
        }

        public Guid CategoryIdToReloadedCategoryId(string? category) => CategoryToCategoryId(category).Id;

        public Guid CategoryToReloadedCategoryId(APCategory category) => CategoryToCategoryId(category).Id;

        public APCategory? ReloadedCategoryIdToCategoryNullable(Guid? categoryId)
        {
            if (!WaitForLoadTask())
                return null;

            if (categoryId is null)
                return APCategory.Overall;

            AccSaberCategory? category = _categoryCacher.Values.FirstOrDefault(category => category.Id == categoryId.Value);

            if (category is null)
                return null;

            return _unknownCodeToCategory[category.Code];
        }

        public APCategory ReloadedCategoryIdToCategory(Guid? categoryId) => ReloadedCategoryIdToCategoryNullable(categoryId) ??
    throw new ArgumentException($"The given category id \"{categoryId}\" cannot be converted to an {nameof(APCategory)} enum.");

        public APCalc? GetCalc(APCategory? category)
        {
            if (!WaitForLoadTask())
                return null;

            return category is null ? null : _calcPerCategory[category.Value];
        }

        public APCalc? GetCalc(string categoryCode)
        {
            if (!WaitForLoadTask())
                return null;

            APCategory? category = _unknownCodeToCategory[categoryCode];

            if (category is null)
                return null;

            return _calcPerCategory[category.Value];
        }

        public readonly struct CategoryId(Guid id, string code)
        {
            public readonly Guid Id = id;
            public readonly string Code = code;
        }
    }
}
