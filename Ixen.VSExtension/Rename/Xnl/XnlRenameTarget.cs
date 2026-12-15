using Ixen.Core.Language.Xnl;
using Microsoft.CodeAnalysis;

namespace Ixen.VSExtension.Rename.Xnl
{
    internal sealed class XnlRenameTarget
    {
        internal XnlRenameTarget(string name, string description, ISymbol symbol, XnlLocation selector, int declaration)
        {
            Name = name;
            Description = description;
            Symbol = symbol;
            Selector = selector;
            Declaration = declaration;
        }

        internal XnlRenameTarget(string refusal)
        {
            Refusal = refusal;
        }

        internal string Name { get; }

        internal string Description { get; }

        internal ISymbol Symbol { get; }

        internal XnlLocation Selector { get; }

        internal int Declaration { get; } = -1;

        internal string Refusal { get; }

        internal bool IsLocal => Declaration >= 0;
    }
}
