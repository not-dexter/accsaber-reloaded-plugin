using AccSaber.Utils;

namespace AccSaber.Models.Base
{
    internal interface ICategoryHelperModel : ICategoryModel
    {
#if NEW_VERSION
        internal CategoryUtils CategoryHelper { private protected get; set; }
#else
        internal CategoryUtils CategoryHelper { get; set; }
#endif
    }
}
