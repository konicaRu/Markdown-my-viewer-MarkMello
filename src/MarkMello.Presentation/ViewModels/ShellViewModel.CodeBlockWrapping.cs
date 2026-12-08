namespace MarkMello.Presentation.ViewModels;

/// <summary>
/// Reading setting: long lines in code blocks either wrap to the column width
/// or stay on one line with horizontal scrolling.
/// </summary>
public partial class ShellViewModel
{
    public string ReadingCodeBlocksLabel => _localization["ReadingCodeBlocksLabel"];
    public string ReadingCodeBlocksHint => _localization["ReadingCodeBlocksHint"];
    public string ReadingCodeBlocksWrap => _localization["ReadingCodeBlocksWrap"];
    public string ReadingCodeBlocksScroll => _localization["ReadingCodeBlocksScroll"];

    public bool IsCodeBlockWrapSelected
    {
        get => ReadingPreferences.WrapCodeBlocks;
        set => SelectCodeBlockWrapping(wrap: true, value, nameof(IsCodeBlockWrapSelected));
    }

    public bool IsCodeBlockScrollSelected
    {
        get => !ReadingPreferences.WrapCodeBlocks;
        set => SelectCodeBlockWrapping(wrap: false, value, nameof(IsCodeBlockScrollSelected));
    }

    private void SelectCodeBlockWrapping(bool wrap, bool isChecked, string propertyName)
    {
        if (!isChecked)
        {
            // A segmented control only moves between options; unchecking the
            // active one must not leave both unchecked.
            OnPropertyChanged(propertyName);
            return;
        }

        ApplyReadingPreferences(ReadingPreferences with { WrapCodeBlocks = wrap });
    }

    private void RaiseCodeBlockWrappingChanged()
    {
        OnPropertyChanged(nameof(IsCodeBlockWrapSelected));
        OnPropertyChanged(nameof(IsCodeBlockScrollSelected));
    }

    private void RefreshCodeBlockWrappingTexts()
    {
        OnPropertyChanged(nameof(ReadingCodeBlocksLabel));
        OnPropertyChanged(nameof(ReadingCodeBlocksHint));
        OnPropertyChanged(nameof(ReadingCodeBlocksWrap));
        OnPropertyChanged(nameof(ReadingCodeBlocksScroll));
    }
}
