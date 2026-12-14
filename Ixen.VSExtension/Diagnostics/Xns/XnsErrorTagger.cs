using Ixen.Core.Language.Base;
using Ixen.Core.Language.Xns;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Diagnostics.Xns
{
    internal sealed class XnsErrorTagger : LanguageErrorTagger
    {
        internal XnsErrorTagger(ITextView view, ITextBuffer buffer, IxenErrorList errorList)
            : base(view, buffer, errorList)
        {
            Schedule(0);
        }

        protected override Task<IReadOnlyList<LanguageError>> DiagnoseAsync(ITextSnapshot snapshot, CancellationToken token)
        {
            var source = new XnsSource(snapshot.GetText());

            source.Compile();

            return Task.FromResult<IReadOnlyList<LanguageError>>(new List<LanguageError>(source.Diagnostics));
        }
    }
}
