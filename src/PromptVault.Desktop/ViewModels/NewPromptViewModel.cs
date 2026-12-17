using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using PromptVault.Shared.Dtos;

namespace PromptVault.Desktop.ViewModels;

public partial class NewPromptViewModel : ObservableObject
{
    private static readonly Regex NamePattern = new("^[a-z0-9-]+$");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NameError))]
    [NotifyPropertyChangedFor(nameof(HasNameError))]
    [NotifyPropertyChangedFor(nameof(CanCreate))]
    private string _name = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCreate))]
    private string _title = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCreate))]
    private string _template = "";

    public string NameError
    {
        get
        {
            if (Name.Length > 64)
            {
                return "Name must be 64 characters or less.";
            }
            if (Name.Length > 0 && !NamePattern.IsMatch(Name))
            {
                return "Use only lowercase letters, digits and dashes, e.g. summarize-email.";
            }
            return "";
        }
    }

    public bool HasNameError => NameError.Length > 0;

    public bool CanCreate => Name.Length > 0 && !HasNameError && Title.Trim().Length > 0 && Template.Trim().Length > 0;

    public CreatePromptDto ToDto()
    {
        return new CreatePromptDto(Name, Title.Trim(), null, null, Template, null, null, null);
    }
}
