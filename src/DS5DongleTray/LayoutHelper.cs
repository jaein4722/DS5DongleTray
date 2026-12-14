using System.Drawing;
using System.Windows.Forms;

namespace DS5DongleTray;

/// <summary>
/// Sizes controls from their localized text, so the longer languages (ru/fr/es) are not clipped
/// while English and Korean keep the compact layout.
/// </summary>
internal static class LayoutHelper
{
    private const int ButtonPadding = 24;
    private const int CheckBoxGlyphAndPadding = 24;
    private const int ComboArrowAndPadding = 30;

    public static int TextWidth(string text, Font font)
    {
        return TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.SingleLine).Width;
    }

    public static int CheckBoxWidth(CheckBox checkBox)
    {
        return TextWidth(checkBox.Text, checkBox.Font) + CheckBoxGlyphAndPadding;
    }

    public static int ButtonWidth(Button button, int minWidth)
    {
        return Math.Max(minWidth, TextWidth(button.Text, button.Font) + ButtonPadding);
    }

    /// <summary>Width a closed combo box needs to show its longest item without clipping.</summary>
    public static int ComboWidth(ComboBox comboBox)
    {
        return ComboWidth(comboBox.Font, comboBox.Items.Cast<object>().Select(item => item.ToString() ?? ""));
    }

    public static int ComboWidth(Font font, IEnumerable<string> items)
    {
        return items.Select(item => TextWidth(item, font)).DefaultIfEmpty(0).Max() + ComboArrowAndPadding;
    }

    /// <summary>Lets the drop-down list grow past the closed box when an item is wider.</summary>
    public static void FitDropDown(ComboBox comboBox)
    {
        var widest = comboBox.Items.Cast<object>()
            .Select(item => TextWidth(item.ToString() ?? "", comboBox.Font))
            .DefaultIfEmpty(0)
            .Max();
        comboBox.DropDownWidth = Math.Max(comboBox.Width, widest + SystemInformation.VerticalScrollBarWidth + 8);
    }

    /// <summary>Sizes each button to its text (at least <paramref name="minWidth"/>) and lines them up from x; returns the right edge.</summary>
    public static int FlowButtons(int x, int y, int gap, int minWidth, params Button[] buttons)
    {
        var right = x;
        foreach (var button in buttons)
        {
            button.Width = ButtonWidth(button, minWidth);
            button.Location = new Point(x, y);
            right = x + button.Width;
            x = right + gap;
        }

        return right;
    }

    /// <summary>Total width <see cref="FlowButtons"/> would use.</summary>
    public static int FlowWidth(int gap, int minWidth, params Button[] buttons)
    {
        return buttons.Sum(button => ButtonWidth(button, minWidth)) + gap * Math.Max(0, buttons.Length - 1);
    }
}
