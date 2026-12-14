using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;

namespace Ixen.VSExtension.SignatureHelp.Xnl
{
    internal sealed class XnlParameter : IParameter
    {
        internal XnlParameter(ISignature signature, string name, Span locus)
        {
            Signature = signature;
            Name = name;
            Locus = locus;
        }

        public ISignature Signature { get; }

        public string Name { get; }

        public string Documentation => null;

        public Span Locus { get; }

        public Span PrettyPrintedLocus => Locus;
    }
}
