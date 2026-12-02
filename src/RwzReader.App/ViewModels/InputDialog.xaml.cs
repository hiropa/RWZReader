using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace RwzReader.App.ViewModels;

public partial class InputDialog : INotifyPropertyChanged
{
    private string _answer;

    public InputDialog(string title, string prompt, string initialAnswer)
    {
        InitializeComponent();
        Title = title;
        Prompt = prompt;
        _answer = initialAnswer;
        DataContext = this;
        Loaded += (_, _) =>
        {
            AnswerBox.SelectAll();
            AnswerBox.Focus();
        };
    }

    public string DialogTitle { get; }

    public string Prompt { get; }

    public string Answer
    {
        get => _answer;
        set
        {
            _answer = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private void OnOk(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
