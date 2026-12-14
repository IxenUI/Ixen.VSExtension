using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xnl.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnlClassificationsTypes.BINDING_DELIMITER)]
    [Name(XnlClassificationsTypes.BINDING_DELIMITER)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnlBindingDelimiterFormatDefinition : ClassificationFormatDefinition
    {
        public XnlBindingDelimiterFormatDefinition()
        {
            DisplayName = "Element binding delimiter";
            ForegroundColor = Color.FromRgb(0xB0, 0x5C, 0xC8);
            IsBold = true;
        }
    }
}
