using EarTrumpet.Actions.DataModel;
using EarTrumpet.Actions.DataModel.Serialization;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows.Input;

namespace EarTrumpet.Actions.ViewModel;

public class PartViewModel : BindableBase
{
    public Part Part { get; }
    public string AddText => ResolveResource("AddText");
    public virtual string LinkText => ResolveResource("LinkText");

    private string _additionalText;
    public string AdditionalText
    {
        get => _additionalText;
        set
        {
            _additionalText = value;
            RaisePropertyChanged(nameof(AdditionalText));
        }
    }

    public bool IsShowingAdditionalText
    {
        get => !string.IsNullOrWhiteSpace(_additionalText);
        set
        {
            if (value)
            {
                if (Part is BaseTrigger)
                {
                    AdditionalText = Properties.Resources.TriggerAdditionalText;
                }
                else if (Part is BaseCondition)
                {
                    AdditionalText = Properties.Resources.ConditionAdditionalText;
                }
                else
                {
                    AdditionalText = Properties.Resources.ActionAdditionalText;
                }
            }
            else
            {
                AdditionalText = null;
            }
        }
    }

    public ICommand Remove { get; set; }

    public PartViewModel(Part part)
    {
        Part = part;
    }

    protected void Attach(INotifyPropertyChanged obj)
    {
        obj.PropertyChanged += (s, e) =>
        {
            RaisePropertyChanged(e.PropertyName);
            RaisePropertyChanged(nameof(LinkText));
        };
    }

    // LinkText split into its text and its links: "{Option} {App} volume" gives (Option, link), (" ", text),
    // (App, link), (" volume", text). The text is kept as it is, spaces included.
    internal static IEnumerable<(string Text, bool IsLink)> ParseLinkText(string format)
    {
        var start = 0;
        while (start < format.Length)
        {
            var open = format.IndexOf('{', start);
            var close = open < 0 ? -1 : format.IndexOf('}', open + 1);
            if (open < 0 || close < 0)
            {
                yield return (format.Substring(start), false);
                yield break;
            }

            if (open > start)
            {
                yield return (format.Substring(start, open - start), false);
            }

            yield return (format.Substring(open + 1, close - open - 1).Trim(), true);
            start = close + 1;
        }
    }

    // The value a link shows: the ToString of the property it names (a device's name, a hotkey, an option).
    internal string GetLinkValue(string property) => GetType().GetProperty(property)?.GetValue(this)?.ToString();

    // The part as one line of plain text, its links filled in: "Ctrl+Alt+1 is typed" (the list of actions).
    public string ToPlainText()
    {
        var text = new StringBuilder();
        foreach (var (segment, isLink) in ParseLinkText(LinkText))
        {
            text.Append(isLink ? GetLinkValue(segment) : segment);
        }
        return text.ToString().Replace("\u200B", "").Trim();
    }

    private string ResolveResource(string suffix)
    {
        var res = $"{Part.GetType().Name}_{suffix}";
        var ret = Properties.Resources.ResourceManager.GetString(res, CultureInfo.CurrentUICulture);
        if (string.IsNullOrWhiteSpace(ret))
        {
            throw new NotImplementedException($"Missing resource: {res}");
        }
        return ret;
    }
}