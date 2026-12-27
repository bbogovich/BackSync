using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace BackSync;

/// <summary>A column of a table that shows a text, on several lines when it is too long for one.</summary>
internal sealed class TextColumn : GridViewColumn
{
    private BindingBase? _text;

    public BindingBase? Text
    {
        get => _text;
        set
        {
            _text = value;
            var block = new FrameworkElementFactory(typeof(TextBlock));
            block.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
            if (value is not null)
            {
                block.SetBinding(TextBlock.TextProperty, value);
            }

            CellTemplate = new DataTemplate { VisualTree = block };
        }
    }
}
