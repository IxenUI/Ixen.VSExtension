using Ixen.Core.Language.Xns;
using Microsoft.VisualStudio.Text.Tagging;

namespace Ixen.VSExtension.Classification.Xns
{
    internal class XnsTokenTag : ITag
    {
        public XnsToken Token { get; private set; }

        public XnsTokenTag(XnsToken token)
        {
            Token = token;
        }
    }
}
