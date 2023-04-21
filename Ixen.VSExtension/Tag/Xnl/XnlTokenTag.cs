using Ixen.Core.Language.Xnl;
using Microsoft.VisualStudio.Text.Tagging;

namespace Ixen.VSExtension.Tag.Xnl
{
    internal class XnlTokenTag : ITag
    {
        public XnlToken Token { get; private set; }

        public XnlTokenTag(XnlToken token)
        {
            Token = token;
        }
    }
}
