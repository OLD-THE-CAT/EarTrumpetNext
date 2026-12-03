using EarTrumpet.Extensions;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace EarTrumpet.UI.Behaviors;

public class TextBoxEx
{
    // DigitsOnly: the box takes only the digits 0-9, typed or pasted (number fields, e.g. the volume steps in
    // Settings > Mouse). The input method editor is off, so a keyboard layout with its own digits can't add others.
    public static bool GetDigitsOnly(DependencyObject obj) => (bool)obj.GetValue(DigitsOnlyProperty);
    public static void SetDigitsOnly(DependencyObject obj, bool value) => obj.SetValue(DigitsOnlyProperty, value);
    public static readonly DependencyProperty DigitsOnlyProperty =
    DependencyProperty.RegisterAttached("DigitsOnly", typeof(bool), typeof(TextBoxEx), new PropertyMetadata(false, DigitsOnlyChanged));

    private static void DigitsOnlyChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is not TextBox textBox)
        {
            return;
        }

        textBox.PreviewTextInput -= OnDigitsOnlyPreviewTextInput;
        DataObject.RemovePastingHandler(textBox, OnDigitsOnlyPasting);
        if ((bool)e.NewValue)
        {
            textBox.PreviewTextInput += OnDigitsOnlyPreviewTextInput;
            DataObject.AddPastingHandler(textBox, OnDigitsOnlyPasting);
            System.Windows.Input.InputMethod.SetIsInputMethodEnabled(textBox, false);
        }
    }

    private static bool IsDigits(string text) => !string.IsNullOrEmpty(text) && text.All(c => c >= '0' && c <= '9');

    private static void OnDigitsOnlyPreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e) => e.Handled = !IsDigits(e.Text);

    private static void OnDigitsOnlyPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText) || !IsDigits(((string)e.DataObject.GetData(DataFormats.UnicodeText)).Trim()))
        {
            e.CancelCommand();
        }
    }

    // ClearText: Clear TextBox or the parent ComboBox.
    public static bool GetClearText(DependencyObject obj) => (bool)obj.GetValue(ClearTextProperty);
    public static void SetClearText(DependencyObject obj, bool value) => obj.SetValue(ClearTextProperty, value);
    public static readonly DependencyProperty ClearTextProperty =
    DependencyProperty.RegisterAttached("ClearText", typeof(bool), typeof(TextBoxEx), new PropertyMetadata(false, ClearTextChanged));

    private static void ClearTextChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.NewValue == true)
        {
            var parent = dependencyObject.FindVisualParent<ComboBox>();
            if (parent != null)
            {
                parent.Text = "";
                parent.SelectedItem = null;
            }
            else
            {
                // Ignore !IsLoaded to cleverly allow IsPressed=False to be our trigger but also
                // don't clear TextBoxes when they are initially created.
                var textBox = ((TextBox)dependencyObject);
                if (textBox.IsLoaded)
                {
                    textBox.Text = "";
                }
            }
        }
    }
}
