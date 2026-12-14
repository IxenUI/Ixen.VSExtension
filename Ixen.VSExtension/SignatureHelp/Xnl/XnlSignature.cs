using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace Ixen.VSExtension.SignatureHelp.Xnl
{
    internal sealed class XnlSignature : ISignature
    {
        private const string CALL_PREFIX = "f(";

        private readonly ITextBuffer _buffer;
        private IParameter _current;

        public event EventHandler<CurrentParameterChangedEventArgs> CurrentParameterChanged;

        internal XnlSignature(ITextBuffer buffer, ITrackingSpan applicableTo, IMethodSymbol method, int argument)
        {
            _buffer = buffer;
            ApplicableToSpan = applicableTo;
            Documentation = RoslynXnlSymbols.Summary(method.GetDocumentationCommentXml());

            var sb = new StringBuilder();
            var parameters = new List<IParameter>();

            sb.Append(method.ReturnType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat))
                .Append(' ')
                .Append(method.Name)
                .Append('(');

            for (int i = 0; i < method.Parameters.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }

                IParameterSymbol parameter = method.Parameters[i];
                int start = sb.Length;

                sb.Append(parameter.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
                parameters.Add(new XnlParameter(this, parameter.Name, new Span(start, sb.Length - start)));
            }

            sb.Append(')');

            Content = sb.ToString();
            Parameters = new ReadOnlyCollection<IParameter>(parameters);
            _current = ParameterAt(argument);

            _buffer.Changed += OnBufferChanged;
        }

        public ITrackingSpan ApplicableToSpan { get; }

        public string Content { get; }

        public string PrettyPrintedContent => Content;

        public string Documentation { get; }

        public ReadOnlyCollection<IParameter> Parameters { get; }

        public IParameter CurrentParameter
        {
            get => _current;
            private set
            {
                if (_current == value)
                {
                    return;
                }

                IParameter previous = _current;
                _current = value;
                CurrentParameterChanged?.Invoke(this, new CurrentParameterChangedEventArgs(previous, value));
            }
        }

        internal int Count => Parameters.Count;

        internal void Detach() => _buffer.Changed -= OnBufferChanged;

        private IParameter ParameterAt(int argument)
            => Parameters.Count == 0 ? null : Parameters[Math.Min(Math.Max(argument, 0), Parameters.Count - 1)];

        private void OnBufferChanged(object sender, TextContentChangedEventArgs e)
        {
            string typed = ApplicableToSpan.GetText(e.After);
            XnlCall call = XnlExpressions.CallAt(CALL_PREFIX + typed);

            if (call != null && call.Open == CALL_PREFIX.Length - 1)
            {
                CurrentParameter = ParameterAt(call.Argument);
            }
        }
    }
}
