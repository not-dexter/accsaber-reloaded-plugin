using AccSaber.Utils;

namespace AccSaber.Models.Base
{
    internal interface ICategoryModel : IModel
    {
        internal CategoryUtils CategoryHelper { private protected get; set; }
        public APCategory? Category { get; set; }
    }
}
