using System.Windows;
using System.Windows.Controls;
using System.Xml;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;
using SharpPractice.ViewModels;

namespace SharpPractice;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        // Setup code editor
        SetupCodeEditor();
        
        // Bind code changes
        CodeEditor.TextChanged += (s, e) => _viewModel.UserCode = CodeEditor.Text;
        
        // Update editor when UserCode changes
        _viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.UserCode) && CodeEditor.Text != _viewModel.UserCode)
            {
                CodeEditor.Text = _viewModel.UserCode;
            }
        };

        // Handle TreeView selection
        ProblemTree.SelectedItemChanged += ProblemTree_SelectedItemChanged;

        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
    }

    private void ProblemTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is ProblemListItem problemItem)
        {
            _viewModel.SelectedProblemItem = problemItem;
        }
    }

    private void SetupCodeEditor()
    {
        // Load C# syntax highlighting from embedded resource
        var assembly = typeof(MainWindow).Assembly;
        
        // Try both possible resource names
        var stream = assembly.GetManifestResourceStream("SharpPractice.Resources.CSharp-Dark.xshd")
                  ?? assembly.GetManifestResourceStream("SharpPractice.CSharp-Dark.xshd");
        
        if (stream != null)
        {
            using (stream)
            using (var reader = new XmlTextReader(stream))
            {
                CodeEditor.SyntaxHighlighting = HighlightingLoader.Load(reader, HighlightingManager.Instance);
            }
        }
        else
        {
            // Fallback to built-in C# highlighting
            CodeEditor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C#");
        }

        // Editor settings
        CodeEditor.Options.EnableHyperlinks = false;
        CodeEditor.Options.EnableEmailHyperlinks = false;
        CodeEditor.Options.ShowSpaces = false;
        CodeEditor.Options.ShowTabs = false;
        CodeEditor.Options.ConvertTabsToSpaces = true;
        CodeEditor.Options.IndentationSize = 4;
        CodeEditor.Options.HighlightCurrentLine = true;
    }
}
