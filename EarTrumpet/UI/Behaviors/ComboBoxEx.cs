using EarTrumpet.Extensions;
using EarTrumpet.UI.ViewModels;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace EarTrumpet.UI.Behaviors;

public class ComboBoxEx
{
    private static readonly int MaxSearchBoxResultItems = 8;

    // Since we don't use SelectionChanged, this handler makes item click work using mouse events.
    public static bool GetItemClickEnabled(DependencyObject obj) => (bool)obj.GetValue(ItemClickEnabledProperty);
    public static void SetItemClickEnabled(DependencyObject obj, bool value) => obj.SetValue(ItemClickEnabledProperty, value);
    public static readonly DependencyProperty ItemClickEnabledProperty =
    DependencyProperty.RegisterAttached("ItemClickEnabled", typeof(bool), typeof(ComboBoxEx), new PropertyMetadata(false, ItemClickEnabledChanged));

    private static void ItemClickEnabledChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        Debug.Assert((bool)e.NewValue == true);
        var comboBoxItem = ((ComboBoxItem)dependencyObject);
        comboBoxItem.PreviewMouseLeftButtonDown += OnComboBoxItemPreviewMouseLeftButtonDown;
    }

    private static void OnComboBoxItemPreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var comboBoxItem = (ComboBoxItem)sender;

        // The handler is attached by the app-wide implicit ComboBoxItem style, which every item gets before its
        // ItemContainerStyle replaces it. Only search results (style still enabling item clicks) are invoked here.
        if (!GetItemClickEnabled(comboBoxItem) || comboBoxItem.DataContext is not SettingsSearchItemViewModel item)
        {
            return;
        }

        var comboBox = comboBoxItem.FindVisualParent<ComboBox>();
        InvokeSearchItem(item, comboBox);
    }

    // Alternate to ItemsSource that hooks up other event handlers, and also implemenets replacement text search.
    public static object GetSearchItemsSource(DependencyObject obj) => (object)obj.GetValue(SearchItemsSourceProperty);
    public static void SetSearchItemsSource(DependencyObject obj, object value) => obj.SetValue(SearchItemsSourceProperty, value);
    public static readonly DependencyProperty SearchItemsSourceProperty =
    DependencyProperty.RegisterAttached("SearchItemsSource", typeof(object), typeof(ComboBoxEx), new PropertyMetadata(null, SearchItemsSourceChanged));

    private static void SearchItemsSourceChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        var comboBox = ((ComboBox)dependencyObject);
        comboBox.AddHandler(TextBox.TextChangedEvent, new TextChangedEventHandler(OnTextChanged));
        comboBox.PreviewKeyUp += OnPreviewKeyUp;
    }

    private static void OnPreviewKeyUp(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var comboBox = (ComboBox)sender;
        var textBox = comboBox.FindVisualChild<TextBox>();

        if (e.Key == System.Windows.Input.Key.Enter)
        {
            var item = (SettingsSearchItemViewModel)comboBox.SelectedItem;
            if (item == null)
            {
                item = DoSearch((SettingsViewModel)GetSearchItemsSource(comboBox), textBox.Text).FirstOrDefault();
            }

            InvokeSearchItem(item, comboBox);
        }
    }

    private static void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var comboBox = (ComboBox)sender;
        var textBox = comboBox.FindVisualChild<TextBox>();

        if (!string.IsNullOrWhiteSpace(textBox.Text))
        {
            // Save and restore the selection because changing the ItemsSource will select an item, 
            // causing SelectAll behavior which then results in ovewritten/dropped keys.
            var selectionStart = textBox.SelectionStart;
            var selectionLength = textBox.SelectionLength;

            comboBox.ItemsSource = DoSearch((SettingsViewModel)GetSearchItemsSource(comboBox), textBox.Text);
            comboBox.IsDropDownOpen = true;

            textBox.Select(selectionStart, selectionLength);
        }
        else
        {
            ClearComboBox(comboBox);
        }
    }

    // Searches page titles and every setting the pages list in SearchTerms (title, description, choices),
    // plus the Windows links of the navigation pane. All words of the query must match; "ё" counts as "е".
    private static IEnumerable<SettingsSearchItemViewModel> DoSearch(SettingsViewModel viewModel, string text)
    {
        var words = Normalize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool Matches(params string[] fields)
        {
            var haystack = Normalize(string.Join(" ", fields));
            return words.Length > 0 && words.All(haystack.Contains);
        }

        // Rank: a page, then a setting found by its name, then one found by its description or choices.
        var ranked = new List<(int Rank, SettingsSearchItemViewModel Item)>();
        foreach (var cat in viewModel.Categories)
        {
            foreach (var page in cat.Pages)
            {
                if (Matches(page.Title, page.Keywords))
                {
                    ranked.Add((Matches(page.Title) ? 0 : 2, new SettingsSearchItemViewModel
                    {
                        DisplayName = page.Title,
                        Glyph = page.Glyph,
                        Invoke = () => viewModel.InvokeSearchResult(cat, page),
                        SearchText = text,
                    }));
                }

                foreach (var term in page.SearchTerms)
                {
                    if (Matches(term.Title, term.Keywords))
                    {
                        ranked.Add((Matches(term.Title) ? 1 : 2, new SettingsSearchItemViewModel
                        {
                            DisplayName = term.Title,
                            Detail = page.Title,
                            Glyph = page.Glyph,
                            Invoke = () => viewModel.InvokeSearchResult(cat, page, term.Title),
                            SearchText = text,
                        }));
                    }
                }
            }
        }

        foreach (var link in viewModel.WindowsLinks)
        {
            if (Matches(link.Title, Properties.Resources.SettingsWindowsSettingsHeader))
            {
                ranked.Add((Matches(link.Title) ? 1 : 2, new SettingsSearchItemViewModel
                {
                    DisplayName = link.Title,
                    Detail = Properties.Resources.SettingsWindowsSettingsHeader,
                    Glyph = link.Glyph,
                    Invoke = () => link.Command.Execute(null),
                    SearchText = text,
                }));
            }
        }

        var results = ranked.OrderBy(r => r.Rank).Select(r => r.Item).Take(MaxSearchBoxResultItems).ToList();
        if (results.Count == 0)
        {
            results.Add(new SettingsSearchItemViewModel
            {
                DisplayName = Properties.Resources.SearchBoxNoResultsText,
                Invoke = () => { },
            });
        }
        return results;
    }

    private static string Normalize(string value) => (value ?? "").ToLowerInvariant().Replace('ё', 'е');

    private static void InvokeSearchItem(SettingsSearchItemViewModel item, ComboBox comboBox)
    {
        ClearComboBox(comboBox);
        item?.Invoke();
    }

    private static void ClearComboBox(ComboBox comboBox)
    {
        comboBox.Text = null;
        comboBox.ItemsSource = null;
        comboBox.IsDropDownOpen = false;
    }
}
