using Ixen.Core.Language.Xnl;
using Microsoft.VisualStudio.Commanding;
using Microsoft.VisualStudio.Language.Intellisense;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Editor.Commanding;
using Microsoft.VisualStudio.Text.Editor.Commanding.Commands;
using Microsoft.VisualStudio.Utilities;
using System;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.SignatureHelp.Xnl
{
    [Export(typeof(ICommandHandler))]
    [ContentType(XnlInfos.CONTENT_TYPE)]
    [Name("Xnl signature help")]
    internal sealed class XnlSignatureHelpCommandHandler
        : IChainedCommandHandler<TypeCharCommandArgs>, ICommandHandler<InvokeSignatureHelpCommandArgs>
    {
        private readonly ISignatureHelpBroker _broker;

        [ImportingConstructor]
        public XnlSignatureHelpCommandHandler(ISignatureHelpBroker broker)
        {
            _broker = broker;
        }

        public string DisplayName => "Ixen signature help";

        public CommandState GetCommandState(TypeCharCommandArgs args, Func<CommandState> nextCommandHandler)
            => nextCommandHandler();

        public void ExecuteCommand(TypeCharCommandArgs args, Action nextCommandHandler, CommandExecutionContext executionContext)
        {
            nextCommandHandler();

            ITextView view = args.TextView;

            switch (args.TypedChar)
            {
                case '(':
                case ',':
                    Restart(view);
                    break;

                case ')':
                    if (_broker.IsSignatureHelpActive(view))
                    {
                        _broker.DismissAllSessions(view);
                    }
                    break;
            }
        }

        public CommandState GetCommandState(InvokeSignatureHelpCommandArgs args) => CommandState.Available;

        public bool ExecuteCommand(InvokeSignatureHelpCommandArgs args, CommandExecutionContext executionContext)
        {
            Restart(args.TextView);
            return true;
        }

        private void Restart(ITextView view)
        {
            if (_broker.IsSignatureHelpActive(view))
            {
                _broker.DismissAllSessions(view);
            }

            _broker.TriggerSignatureHelp(view);
        }
    }
}
