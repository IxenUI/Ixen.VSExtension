using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ixen.VSExtension.Rename
{
    internal static class RenameDialog
    {
        private const double WIDTH = 420;

        internal static string Ask(string description, string current, Func<string, bool> isValid)
        {
            var box = new TextBox { Text = current, Margin = new Thickness(0, 6, 0, 10), MinWidth = WIDTH - 40 };
            var ok = new Button { Content = "Rename", IsDefault = true, MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
            var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 80 };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);

            var panel = new StackPanel { Margin = new Thickness(14) };

            panel.Children.Add(new TextBlock { Text = $"New name for {description}:", TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(box);
            panel.Children.Add(buttons);

            var window = new Window
            {
                Title = "Ixen rename",
                Content = panel,
                Width = WIDTH,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false,
                Owner = Application.Current?.MainWindow
            };

            void Sync()
            {
                ok.IsEnabled = isValid(box.Text) && box.Text != current;
            }

            box.TextChanged += (sender, e) => Sync();
            ok.Click += (sender, e) => window.DialogResult = true;
            window.Loaded += (sender, e) =>
            {
                box.SelectAll();
                Keyboard.Focus(box);
            };

            Sync();

            return window.ShowDialog() == true ? box.Text : null;
        }
    }
}
