using System.Windows;

namespace HundredWonArcade;

public partial class InputWindow : Window
{
    InputWindow(string prompt, string initial)
    {
        InitializeComponent();
        Prompt.Text = prompt;
        Answer.Text = initial;
        Loaded += (_, _) => { Answer.Focus(); Answer.SelectAll(); };
    }

    void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    /// <summary>Asks for one line of text; null when cancelled or left empty.</summary>
    public static string? Ask(Window owner, string prompt, string initial = "")
    {
        var w = new InputWindow(prompt, initial) { Owner = owner };
        if (w.ShowDialog() != true) return null;
        var t = w.Answer.Text.Trim();
        return t.Length == 0 ? null : t;
    }
}
