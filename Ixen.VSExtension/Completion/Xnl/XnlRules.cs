using Ixen.Core.Language.Xnl;
using Ixen.Core.Language.Xns;
using Ixen.Core.Visual.Classes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Completion.Xnl
{
    internal static class XnlRules
    {
        private const string SHEET_EXTENSION = ".xns";
        private const string VIEW_EXTENSION = ".xnl";

        private static readonly ConditionalWeakTable<SourceText, ClassesSet> _compiled
            = new ConditionalWeakTable<SourceText, ClassesSet>();

        internal static async Task<IReadOnlyList<XnlRule>> UsagesAsync(Solution solution, XnlLocation selector, CancellationToken token)
        {
            var usages = new List<XnlRule>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (Project project in solution.Projects)
            {
                foreach (TextDocument document in project.AdditionalDocuments)
                {
                    if (document.FilePath == null
                        || !document.FilePath.EndsWith(VIEW_EXTENSION, StringComparison.OrdinalIgnoreCase)
                        || !seen.Add(document.FilePath))
                    {
                        continue;
                    }

                    SourceText text = await document.GetTextAsync(token).ConfigureAwait(false);

                    foreach (XnlLocation usage in XnlUsages.In(text.ToString(), selector))
                    {
                        LinePosition position = text.Lines.GetLinePosition(usage.SpanStart);

                        usages.Add(new XnlRule
                        {
                            Path = document.FilePath,
                            Index = usage.SpanStart,
                            Line = position.Line,
                            Column = position.Character,
                            Selector = text.Lines[position.Line].ToString().Trim()
                        });
                    }
                }
            }

            return usages;
        }

        internal static async Task<IReadOnlyList<string>> ClassNamesAsync(Solution solution, CancellationToken token)
        {
            var names = new SortedSet<string>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (Project project in solution.Projects)
            {
                foreach (TextDocument document in project.AdditionalDocuments)
                {
                    if (document.FilePath == null
                        || !document.FilePath.EndsWith(SHEET_EXTENSION, StringComparison.OrdinalIgnoreCase)
                        || !seen.Add(document.FilePath))
                    {
                        continue;
                    }

                    SourceText text = await document.GetTextAsync(token).ConfigureAwait(false);

                    names.UnionWith(XnlLocations.ClassNames(_compiled.GetValue(text, t => new XnsSource(t.ToString()).Compile())));
                }
            }

            return new List<string>(names);
        }

        internal static async Task<IReadOnlyList<XnlRule>> FindAsync(Solution solution, XnlLocation location, CancellationToken token)
        {
            var rules = new List<XnlRule>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (Project project in solution.Projects)
            {
                foreach (TextDocument document in project.AdditionalDocuments)
                {
                    if (document.FilePath == null
                        || !document.FilePath.EndsWith(SHEET_EXTENSION, StringComparison.OrdinalIgnoreCase)
                        || !seen.Add(document.FilePath))
                    {
                        continue;
                    }

                    SourceText text = await document.GetTextAsync(token).ConfigureAwait(false);
                    ClassesSet classes = _compiled.GetValue(text, t => new XnsSource(t.ToString()).Compile());

                    foreach (StyleClass style in XnlLocations.Rules(classes, location))
                    {
                        int index = Math.Min(style.SourceIndex, text.Length);
                        LinePosition position = text.Lines.GetLinePosition(index);

                        rules.Add(new XnlRule
                        {
                            Path = document.FilePath,
                            Index = index,
                            Line = position.Line,
                            Column = position.Character,
                            Selector = text.ToString(new TextSpan(index, Math.Min(style.SourceLength, text.Length - index))).Trim()
                        });
                    }
                }
            }

            return rules;
        }
    }
}
