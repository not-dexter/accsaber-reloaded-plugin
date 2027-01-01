using AccSaber.Utils;

namespace AccSaber.Models.Base
{
    internal interface ICategoryModel : IModel
    {
        public APCategory? Category { get; set; }
    }
}
