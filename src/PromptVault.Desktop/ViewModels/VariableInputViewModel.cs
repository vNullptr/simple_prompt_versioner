using CommunityToolkit.Mvvm.ComponentModel;

namespace PromptVault.Desktop.ViewModels;

public partial class VariableInputViewModel : ObservableObject
{
    private readonly Action _onValueChanged;

    [ObservableProperty]
    private string _value;

    public VariableInputViewModel(string name, string value, Action onValueChanged)
    {
        Name = name;
        _value = value;
        _onValueChanged = onValueChanged;
    }

    public string Name { get; }

    partial void OnValueChanged(string value)
    {
        _onValueChanged();
    }
}
