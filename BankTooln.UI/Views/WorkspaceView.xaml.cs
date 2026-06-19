using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml;

using BankTool.Application.Formatting;
using BankTool.Application.Compression;
using BankTool.Application.Comparison;
using BankTool.Application.Models.TreeNodes;
using BankTool.Application.Parsing;
using BankTooln.UI.Models;
using ICSharpCode.AvalonEdit;

namespace BankTooln.UI.Views
{
    public partial class WorkspaceView : UserControl
    {
        private readonly JsonFormatter _jsonFormatter;
        private readonly XmlFormatter _xmlFormatter;
        private readonly DecompressService _decompressService;
        private readonly CompareService _compareService;
        private readonly SearchTracker<ResultLine> _resultListSearchTracker = new SearchTracker<ResultLine>();
        private readonly SearchTracker<object> _resultTreeSearchTracker = new SearchTracker<object>();
        private readonly SearchTracker<int> _textViewSearchTracker = new SearchTracker<int>();
        private bool _suppressCopy = false;

        private readonly ObservableCollection<UnifiedDiffRow> _unifiedRows = new ObservableCollection<UnifiedDiffRow>();
        private readonly ObservableCollection<DetailedDiffRow> _detailedRows = new ObservableCollection<DetailedDiffRow>();
        private readonly ObservableCollection<SideBySideDiffRow> _sideBySideRows = new ObservableCollection<SideBySideDiffRow>();

        private readonly List<UnifiedDiffRow> _allUnifiedRows = new List<UnifiedDiffRow>();
        private readonly List<DetailedDiffRow> _allDetailedRows = new List<DetailedDiffRow>();
        private readonly List<SideBySideDiffRow> _allSideBySideRows = new List<SideBySideDiffRow>();

        private bool _isSyncingScroll = false;
        private readonly List<ResultLine> _allResultLines = new List<ResultLine>();

        private List<DiffLocation> _diffLocations = new List<DiffLocation>();
        private int _currentChangeIndex = -1;

        public WorkspaceView()
        {
            InitializeComponent();

            _jsonFormatter = new JsonFormatter();
            _xmlFormatter = new XmlFormatter();
            _decompressService = new DecompressService();
            _compareService = new CompareService();

            UnifiedDiffList.ItemsSource = _unifiedRows;
            DetailedDiffList.ItemsSource = _detailedRows;
            SideBySideDiffList.ItemsSource = _sideBySideRows;

            // Wire up text box scroll sync
            LeftCompareBox.TextChanged += CompareBox_TextChanged;
            RightCompareBox.TextChanged += CompareBox_TextChanged;

            LeftCompareBox.Loaded += LeftCompareBox_Loaded;
            RightCompareBox.Loaded += RightCompareBox_Loaded;

            Loaded += (s, e) =>
            {
                Dispatcher.BeginInvoke(
                    new Action(() =>
                    {
                        AttachScrollEvents();
                    }),
                    DispatcherPriority.Loaded
                );
            };
        }

        private void LeftCompareBox_Loaded(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                var leftViewer = GetScrollViewer(LeftCompareBox);
                if (leftViewer != null)
                {
                    leftViewer.ScrollChanged -= LeftViewer_ScrollChanged;
                    leftViewer.ScrollChanged += LeftViewer_ScrollChanged;
                }
            }), DispatcherPriority.Loaded);
        }

        private void RightCompareBox_Loaded(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                var rightViewer = GetScrollViewer(RightCompareBox);
                if (rightViewer != null)
                {
                    rightViewer.ScrollChanged -= RightViewer_ScrollChanged;
                    rightViewer.ScrollChanged += RightViewer_ScrollChanged;
                }
            }), DispatcherPriority.Loaded);
        }

        //-----------------------------------
        // TAB 1: FORMAT IN-PLACE
        //-----------------------------------
        private void FormatButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string input = InputTextBox.Text;
                if (string.IsNullOrWhiteSpace(input)) return;

                string result = input;

                if (IsJson(input))
                {
                    result = _jsonFormatter.Format(input);
                }
                else if (IsXml(input))
                {
                    result = _xmlFormatter.Format(input);
                }
                else if (IsHtml(input))
                {
                    var htmlFormatter = new HtmlFormatter();
                    result = htmlFormatter.Format(input);
                }

                // Show formatted text directly inside the SAME input textbox
                InputTextBox.Text = result;

                // Send formatted to Tab 2 and switch
                PopulateResultTab(result);
                WorkspaceTabs.SelectedIndex = 0;
                InputTabControl.SelectedIndex = 1;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearInputButton_Click(object sender, RoutedEventArgs e)
        {
            InputTextBox.Text = string.Empty;
            _allResultLines.Clear();
            ResultLinesList.ItemsSource = null;
            if (PathIndicatorText != null)
            {
                PathIndicatorText.Text = "The selected line's XML path and root information will be shown here.";
            }
            if (StatusText != null)
            {
                StatusText.Text = "0 lines loaded.";
            }
            if (ResolveTextTextBox != null) ResolveTextTextBox.Text = string.Empty;
            if (ResolveSearchTextBox != null) ResolveSearchTextBox.Text = string.Empty;
            if (SearchTextBox != null) SearchTextBox.Text = string.Empty;

            _resultListSearchTracker.Clear();
            _resultTreeSearchTracker.Clear();
            _textViewSearchTracker.Clear();
            UpdateResultSearchUI();
            UpdateTextViewSearchUI();
        }

        //-----------------------------------
        // TAB 1: DECOMPRESS, FORMAT & SEND TO TAB 2
        //-----------------------------------
        private void DecompressButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string rawInput = InputTextBox.Text;
                if (string.IsNullOrWhiteSpace(rawInput)) return;

                // Decompress robustly
                string decompressed = _decompressService.Decompress(rawInput);

                // Auto-detect and format content
                string formattedResult = decompressed;
                if (IsJson(decompressed))
                {
                    try { formattedResult = _jsonFormatter.Format(decompressed); } catch { }
                }
                else if (IsXml(decompressed))
                {
                    try { formattedResult = _xmlFormatter.Format(decompressed); } catch { }
                }
                else if (IsHtml(decompressed))
                {
                    try 
                    {
                        var htmlFormatter = new HtmlFormatter();
                        formattedResult = htmlFormatter.Format(decompressed); 
                    } 
                    catch { }
                }

                // Send formatted to Tab 2 and switch
                PopulateResultTab(formattedResult);
                WorkspaceTabs.SelectedIndex = 0;
                InputTabControl.SelectedIndex = 1;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        //-----------------------------------
        // TAB 3: COMPARE
        //-----------------------------------
        private void CompareButton_Click(object sender, RoutedEventArgs e)
        {
            CompareDocuments(LeftCompareBox.Text, RightCompareBox.Text);
        }

        private void ClearCompareButton_Click(object sender, RoutedEventArgs e)
        {
            LeftCompareBox.Text = string.Empty;
            RightCompareBox.Text = string.Empty;

            // Clear Compare Result (Tab 4) outputs as well
            _unifiedRows.Clear();
            _detailedRows.Clear();
            _sideBySideRows.Clear();

            _allUnifiedRows.Clear();
            _allDetailedRows.Clear();
            _allSideBySideRows.Clear();

            if (CompareSearchTextBox != null)
            {
                CompareSearchTextBox.Text = "Search differences...";
                CompareSearchTextBox.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)); // Placeholder color
            }

            UnifiedBtn.IsChecked = false;
            DetailedBtn.IsChecked = false;
            SideBySideBtn.IsChecked = true;
            UnifiedDiffBorder.Visibility = Visibility.Collapsed;
            DetailedDiffBorder.Visibility = Visibility.Collapsed;
            SideBySideBorder.Visibility = Visibility.Visible;
        }

        private void CompareDocuments(string left, string right)
        {
            try
            {
                _unifiedRows.Clear();
                _detailedRows.Clear();
                _sideBySideRows.Clear();

                _allUnifiedRows.Clear();
                _allDetailedRows.Clear();
                _allSideBySideRows.Clear();

                var container = _compareService.Compare(left, right);

                // 1. Map Unified Diff Lines with Light Theme Colors
                foreach (var item in container.UnifiedLines)
                {
                    var row = new UnifiedDiffRow
                    {
                        LeftLineNumber = item.LeftLineNumber?.ToString() ?? "",
                        RightLineNumber = item.RightLineNumber?.ToString() ?? "",
                        Prefix = item.Prefix,
                        Text = item.Text,
                        Status = item.Status
                    };

                    if (item.Status == "Removed")
                    {
                        row.RowBackground = new SolidColorBrush(Color.FromRgb(254, 242, 242)); // Tailwind red-50 (light pink)
                        row.TextColor = new SolidColorBrush(Color.FromRgb(197, 48, 48)); // Dark red
                    }
                    else if (item.Status == "Added")
                    {
                        row.RowBackground = new SolidColorBrush(Color.FromRgb(240, 253, 244)); // Tailwind green-50 (light green)
                        row.TextColor = new SolidColorBrush(Color.FromRgb(22, 163, 74)); // Dark green
                    }
                    else
                    {
                        row.RowBackground = Brushes.Transparent;
                        row.TextColor = new SolidColorBrush(Color.FromRgb(45, 55, 72)); // Dark gray
                    }

                    _allUnifiedRows.Add(row);
                }

                // 2. Map Detailed Analysis Lines
                foreach (var item in container.DetailedLines)
                {
                    _allDetailedRows.Add(new DetailedDiffRow
                    {
                        LineNumber = item.LineNumber,
                        Status = item.Status,
                        LeftText = item.LeftText,
                        RightText = item.RightText
                    });
                }

                // 3. Map Side-by-Side Lines
                foreach (var item in container.SideBySideLines)
                {
                    var row = new SideBySideDiffRow
                    {
                        LeftLineNumber = item.LeftLineNumber?.ToString() ?? "",
                        RightLineNumber = item.RightLineNumber?.ToString() ?? "",
                        LeftText = item.LeftText,
                        RightText = item.RightText
                    };

                    if (item.LeftStatus == "Removed")
                    {
                        row.LeftBackground = new SolidColorBrush(Color.FromRgb(254, 242, 242));
                        row.LeftTextColor = new SolidColorBrush(Color.FromRgb(197, 48, 48));
                    }
                    else if (item.LeftStatus == "Imaginary")
                    {
                        row.LeftBackground = new SolidColorBrush(Color.FromRgb(248, 250, 252));
                    }

                    if (item.RightStatus == "Added")
                    {
                        row.RightBackground = new SolidColorBrush(Color.FromRgb(240, 253, 244));
                        row.RightTextColor = new SolidColorBrush(Color.FromRgb(22, 163, 74));
                    }
                    else if (item.RightStatus == "Imaginary")
                    {
                        row.RightBackground = new SolidColorBrush(Color.FromRgb(248, 250, 252));
                    }

                    _allSideBySideRows.Add(row);
                }

                // Reset search text box
                if (CompareSearchTextBox != null)
                {
                    CompareSearchTextBox.Text = "Search differences...";
                    CompareSearchTextBox.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)); // Placeholder color
                }

                // Populate active list boxes
                FilterCompareResults();

                // 4. Reset Toggle view back to default Side-by-Side
                UnifiedBtn.IsChecked = false;
                DetailedBtn.IsChecked = false;
                SideBySideBtn.IsChecked = true;
                UnifiedDiffBorder.Visibility = Visibility.Collapsed;
                DetailedDiffBorder.Visibility = Visibility.Collapsed;
                SideBySideBorder.Visibility = Visibility.Visible;

                UpdateChangeNavigation(selectFirst: true);

                // 5. Switch to Compare Result tab
                WorkspaceTabs.SelectedIndex = 1;
                CompareTabControl.SelectedIndex = 1;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        //-----------------------------------
        // TAB 3: COMPARE VIEW TOGGLES
        //-----------------------------------
        private void UnifiedBtn_Click(object sender, RoutedEventArgs e)
        {
            UnifiedBtn.IsChecked = true;
            DetailedBtn.IsChecked = false;
            SideBySideBtn.IsChecked = false;

            UnifiedDiffBorder.Visibility = Visibility.Visible;
            DetailedDiffBorder.Visibility = Visibility.Collapsed;
            SideBySideBorder.Visibility = Visibility.Collapsed;

            UpdateChangeNavigation(selectFirst: true);
        }

        private void DetailedBtn_Click(object sender, RoutedEventArgs e)
        {
            UnifiedBtn.IsChecked = false;
            DetailedBtn.IsChecked = true;
            SideBySideBtn.IsChecked = false;

            UnifiedDiffBorder.Visibility = Visibility.Collapsed;
            DetailedDiffBorder.Visibility = Visibility.Visible;
            SideBySideBorder.Visibility = Visibility.Collapsed;

            UpdateChangeNavigation(selectFirst: true);
        }

        private void SideBySideBtn_Click(object sender, RoutedEventArgs e)
        {
            UnifiedBtn.IsChecked = false;
            DetailedBtn.IsChecked = false;
            SideBySideBtn.IsChecked = true;

            UnifiedDiffBorder.Visibility = Visibility.Collapsed;
            DetailedDiffBorder.Visibility = Visibility.Collapsed;
            SideBySideBorder.Visibility = Visibility.Visible;

            UpdateChangeNavigation(selectFirst: true);
        }

        private void ResultLinesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressCopy) return;

            var selectedLine = ResultLinesList.SelectedItem as ResultLine;
            if (selectedLine != null)
            {
                PathIndicatorText.Text = string.IsNullOrWhiteSpace(selectedLine.XmlPath)
                    ? "Root Node (Root)"
                    : selectedLine.XmlPath;
            }
        }

        private void PopulateResultTab(string formatted)
        {
            _suppressCopy = true;
            try
            {
                _allResultLines.Clear();
                var lines = formatted.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                var paths = ParseXmlPaths(formatted);

                for (int i = 0; i < lines.Length; i++)
                {
                    _allResultLines.Add(new ResultLine
                    {
                        LineNumber = i + 1,
                        Text = lines[i],
                        XmlPath = i < paths.Count ? paths[i] : ""
                    });
                }

                _resultListSearchTracker.Clear();
                _resultTreeSearchTracker.Clear();
                _textViewSearchTracker.Clear();
                SearchTextBox.Text = string.Empty;
                if (ResolveSearchTextBox != null)
                {
                    ResolveSearchTextBox.Text = string.Empty;
                }
                AnalyzeCollapsibleBlocks();
                FilterResultLines();

                PathIndicatorText.Text = "The selected line's XML path and root information will be shown here.";
                StatusText.Text = string.Format("{0} lines loaded.", _allResultLines.Count);

                bool hasTree = false;
                ResultTreeView.ItemsSource = null;
                try
                {
                    if (IsJson(formatted))
                    {
                        var rootNode = new JsonParserService().Parse(formatted);
                        ResultTreeView.ItemsSource = new List<JsonTreeNode> { rootNode };
                        hasTree = true;
                    }
                    else if (IsXml(formatted))
                    {
                        var rootNode = new XmlParserService().Parse(formatted);
                        ResultTreeView.ItemsSource = new List<XmlTreeNode> { rootNode };
                        hasTree = true;
                    }
                }
                catch
                {
                }

                if (hasTree)
                {
                    TreeViewToggleBtn.Visibility = Visibility.Visible;
                }
                else
                {
                    TreeViewToggleBtn.Visibility = Visibility.Collapsed;
                    TreeViewToggleBtn.IsChecked = false;
                    ResultLinesList.Visibility = Visibility.Visible;
                    ResultTreeView.Visibility = Visibility.Collapsed;
                }

                try
                {
                    ResolveTextTextBox.Text = formatted;
                }
                catch
                {
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                Dispatcher.BeginInvoke(new Action(() => { _suppressCopy = false; }), DispatcherPriority.Background);
            }
        }

        private List<string> ParseXmlPaths(string xml)
        {
            var paths = new List<string>();
            var lines = xml.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            var stack = new Stack<string>();

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("<!--") || line.StartsWith("<?xml"))
                {
                    paths.Add(stack.Count > 0 ? string.Join(" > ", stack.ToArray().Reverse()) : "");
                    continue;
                }

                var tagRegex = new Regex(@"<(/?([a-zA-Z0-9_\-\:\.]+))(?:\s+[^>]*?)?(/)?>");
                var matches = tagRegex.Matches(line);

                string maxPath = "";
                int maxDepth = -1;

                foreach (Match m in matches)
                {
                    string tag = m.Groups[1].Value;
                    bool isSelfClosing = m.Groups[3].Success || m.Value.EndsWith("/>");
                    bool isClosing = tag.StartsWith("/");

                    if (isSelfClosing)
                    {
                        continue;
                    }
                    else if (isClosing)
                    {
                        string tagName = tag.Substring(1);
                        if (stack.Count > 0 && stack.Peek() == tagName)
                        {
                            stack.Pop();
                        }
                    }
                    else
                    {
                        stack.Push(tag);
                    }

                    if (stack.Count > maxDepth)
                    {
                        maxDepth = stack.Count;
                        var list = new List<string>(stack);
                        list.Reverse();
                        maxPath = string.Join(" > ", list);
                    }
                }

                if (maxDepth == -1)
                {
                    if (stack.Count > 0)
                    {
                        var list = new List<string>(stack);
                        list.Reverse();
                        maxPath = string.Join(" > ", list);
                    }
                }

                paths.Add(maxPath);
            }
            return paths;
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            PerformResultSearch(SearchTextBox.Text);
        }

        private void SearchTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                bool isShiftPressed = System.Windows.Input.Keyboard.IsKeyDown(System.Windows.Input.Key.LeftShift) || 
                                      System.Windows.Input.Keyboard.IsKeyDown(System.Windows.Input.Key.RightShift);
                PerformResultSearch(SearchTextBox.Text, isNext: !isShiftPressed, isPrev: isShiftPressed);
                e.Handled = true;
            }
        }

        private void ResultSearchPrevBtn_Click(object sender, RoutedEventArgs e)
        {
            PerformResultSearch(SearchTextBox.Text, isPrev: true);
        }

        private void ResultSearchNextBtn_Click(object sender, RoutedEventArgs e)
        {
            PerformResultSearch(SearchTextBox.Text, isNext: true);
        }

        private void FilterResultLines()
        {
            var visibleLines = new List<ResultLine>();
            int collapsedEndLine = -1;

            foreach (var line in _allResultLines)
            {
                if (collapsedEndLine != -1)
                {
                    if (line.LineNumber <= collapsedEndLine)
                    {
                        continue;
                    }
                    collapsedEndLine = -1;
                }

                visibleLines.Add(line);

                if (line.IsCollapsible && line.IsCollapsed)
                {
                    collapsedEndLine = line.EndLineNumber;
                }
            }

            ResultLinesList.ItemsSource = visibleLines;
            UpdateResultSearchUI();
        }

        private void DisplayTextTextBlock_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is TextBlock tb)
            {
                UpdateResultLineHighlight(tb, tb.Tag as ResultLine);
            }
        }

        private void DisplayTextTextBlock_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (sender is TextBlock tb)
            {
                tb.Tag = e.NewValue;
                UpdateResultLineHighlight(tb, e.NewValue as ResultLine);
            }
        }

        private void UpdateResultLineHighlight(TextBlock textBlock, ResultLine? line)
        {
            if (textBlock == null || line == null) return;

            textBlock.Inlines.Clear();
            string text = line.DisplayText;
            string query = SearchTextBox != null ? SearchTextBox.Text : string.Empty;

            if (string.IsNullOrEmpty(query) || text.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
            {
                textBlock.Inlines.Add(new Run(text));
                return;
            }

            int lastIndex = 0;
            int queryLength = query.Length;

            while (true)
            {
                int index = text.IndexOf(query, lastIndex, StringComparison.OrdinalIgnoreCase);
                if (index < 0)
                {
                    if (lastIndex < text.Length)
                    {
                        textBlock.Inlines.Add(new Run(text.Substring(lastIndex)));
                    }
                    break;
                }

                if (index > lastIndex)
                {
                    textBlock.Inlines.Add(new Run(text.Substring(lastIndex, index - lastIndex)));
                }

                var matchRun = new Run(text.Substring(index, queryLength));
                
                bool isCurrentMatch = false;
                if (_resultListSearchTracker != null && _resultListSearchTracker.HasMatches)
                {
                    var currentMatch = _resultListSearchTracker.GetCurrentMatch();
                    if (currentMatch == line && currentMatch.LineNumber == line.LineNumber)
                    {
                        isCurrentMatch = true;
                    }
                }

                if (isCurrentMatch)
                {
                    matchRun.Background = new SolidColorBrush(Color.FromRgb(251, 146, 60)); // orange-400
                    matchRun.Foreground = Brushes.White;
                    matchRun.FontWeight = FontWeights.Bold;
                }
                else
                {
                    matchRun.Background = new SolidColorBrush(Color.FromRgb(254, 240, 138)); // yellow-200
                    matchRun.Foreground = Brushes.Black;
                }

                textBlock.Inlines.Add(matchRun);
                lastIndex = index + queryLength;
            }
        }

        private void TreeTextBlock_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is TextBlock tb)
            {
                UpdateTreeTextBlockHighlight(tb, tb.DataContext, tb.Tag as string ?? string.Empty);
            }
        }

        private void TreeTextBlock_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (sender is TextBlock tb)
            {
                UpdateTreeTextBlockHighlight(tb, e.NewValue, tb.Tag as string ?? string.Empty);
            }
        }

        private void UpdateTreeTextBlockHighlight(TextBlock textBlock, object dataContext, string part)
        {
            if (textBlock == null || dataContext == null) return;

            textBlock.Inlines.Clear();
            string text = string.Empty;

            if (dataContext is XmlTreeNode xNode)
            {
                text = (part == "Key") ? xNode.Key : xNode.Value;
            }
            else if (dataContext is JsonTreeNode jNode)
            {
                text = (part == "Key") ? jNode.Key : jNode.Value;
            }

            text = text ?? string.Empty;

            string query = SearchTextBox != null ? SearchTextBox.Text : string.Empty;

            if (string.IsNullOrEmpty(query) || text.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
            {
                textBlock.Inlines.Add(new Run(text));
                return;
            }

            int lastIndex = 0;
            int queryLength = query.Length;

            while (true)
            {
                int index = text.IndexOf(query, lastIndex, StringComparison.OrdinalIgnoreCase);
                if (index < 0)
                {
                    if (lastIndex < text.Length)
                    {
                        textBlock.Inlines.Add(new Run(text.Substring(lastIndex)));
                    }
                    break;
                }

                if (index > lastIndex)
                {
                    textBlock.Inlines.Add(new Run(text.Substring(lastIndex, index - lastIndex)));
                }

                var matchRun = new Run(text.Substring(index, queryLength));

                bool isCurrentMatch = false;
                if (_resultTreeSearchTracker != null && _resultTreeSearchTracker.HasMatches)
                {
                    var currentMatch = _resultTreeSearchTracker.GetCurrentMatch();
                    if (currentMatch == dataContext)
                    {
                        isCurrentMatch = true;
                    }
                }

                if (isCurrentMatch)
                {
                    matchRun.Background = new SolidColorBrush(Color.FromRgb(251, 146, 60)); // orange-400
                    matchRun.Foreground = Brushes.White;
                    matchRun.FontWeight = FontWeights.Bold;
                }
                else
                {
                    matchRun.Background = new SolidColorBrush(Color.FromRgb(254, 240, 138)); // yellow-200
                    matchRun.Foreground = Brushes.Black;
                }

                textBlock.Inlines.Add(matchRun);
                lastIndex = index + queryLength;
            }
        }

        private void CollectXmlTreeMatches(XmlTreeNode node, string query, List<object> matches)
        {
            if (node == null) return;

            if (node.Key != null && node.Key.Equals("SerializedData", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            bool matchesKey = node.Key != null && node.Key.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            bool matchesValue = node.Value != null && node.Value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

            if (matchesKey || matchesValue)
            {
                matches.Add(node);
            }

            foreach (var child in node.Children)
            {
                CollectXmlTreeMatches(child, query, matches);
            }
        }

        private void CollectJsonTreeMatches(JsonTreeNode node, string query, List<object> matches)
        {
            if (node == null) return;

            if (node.Key != null && node.Key.Equals("SerializedData", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            bool matchesKey = node.Key != null && node.Key.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            bool matchesValue = node.Value != null && node.Value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

            if (matchesKey || matchesValue)
            {
                matches.Add(node);
            }

            foreach (var child in node.Children)
            {
                CollectJsonTreeMatches(child, query, matches);
            }
        }

        private void EnsureLineVisible(ResultLine matchLine)
        {
            if (matchLine == null) return;

            bool expandedAny = false;
            foreach (var line in _allResultLines)
            {
                if (line.IsCollapsible && line.IsCollapsed)
                {
                    if (line.LineNumber < matchLine.LineNumber && matchLine.LineNumber <= line.EndLineNumber)
                    {
                        line.IsCollapsed = false;
                        expandedAny = true;
                    }
                }
            }

            if (expandedAny)
            {
                FilterResultLines();
            }
        }

        private void PerformResultSearch(string query, bool isNext = false, bool isPrev = false)
        {
            bool isTreeView = TreeViewToggleBtn.IsChecked == true;

            if (isTreeView)
            {
                if (_resultTreeSearchTracker.Query != query)
                {
                    var matches = new List<object>();
                    if (ResultTreeView.ItemsSource != null)
                    {
                        foreach (var root in ResultTreeView.ItemsSource)
                        {
                            if (root is XmlTreeNode xn) CollectXmlTreeMatches(xn, query, matches);
                            else if (root is JsonTreeNode jn) CollectJsonTreeMatches(jn, query, matches);
                        }
                    }
                    _resultTreeSearchTracker.Initialize(query, matches);
                }
                else if (isNext)
                {
                    _resultTreeSearchTracker.NavigateNext();
                }
                else if (isPrev)
                {
                    _resultTreeSearchTracker.NavigatePrev();
                }

                UpdateResultSearchUI();

                if (_resultTreeSearchTracker.HasMatches)
                {
                    var match = _resultTreeSearchTracker.GetCurrentMatch();
                    _suppressCopy = true;
                    try
                    {
                        NavigateToTreeMatch(match);
                    }
                    finally
                    {
                        _suppressCopy = false;
                    }
                }
            }
            else
            {
                if (_resultListSearchTracker.Query != query)
                {
                    _resultListSearchTracker.Initialize(query, _allResultLines, (line, q) =>
                        line.Text != null && 
                        line.Text.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 && 
                        !line.Text.TrimStart().StartsWith("\"SerializedData\"", StringComparison.OrdinalIgnoreCase));
                }
                else if (isNext)
                {
                    _resultListSearchTracker.NavigateNext();
                }
                else if (isPrev)
                {
                    _resultListSearchTracker.NavigatePrev();
                }

                UpdateResultSearchUI();

                if (_resultListSearchTracker.HasMatches)
                {
                    var match = _resultListSearchTracker.GetCurrentMatch();
                    EnsureLineVisible(match);

                    _suppressCopy = true;
                    try
                    {
                        ResultLinesList.SelectedItem = match;
                        ResultLinesList.ScrollIntoView(match);
                    }
                    finally
                    {
                        _suppressCopy = false;
                    }
                }
            }
        }

        private void UpdateResultSearchUI()
        {
            bool isTreeView = TreeViewToggleBtn.IsChecked == true;
            string query = SearchTextBox != null ? SearchTextBox.Text.Trim() : string.Empty;

            if (string.IsNullOrWhiteSpace(query))
            {
                if (ResultSearchCounterText != null) ResultSearchCounterText.Visibility = Visibility.Collapsed;
                if (ResultSearchPrevBtn != null) ResultSearchPrevBtn.Visibility = Visibility.Collapsed;
                if (ResultSearchNextBtn != null) ResultSearchNextBtn.Visibility = Visibility.Collapsed;
                if (StatusText != null)
                {
                    if (isTreeView)
                    {
                        StatusText.Text = "Tree view loaded.";
                    }
                    else
                    {
                        StatusText.Text = $"{ResultLinesList.Items.Count} lines listed.";
                    }
                }

                if (isTreeView) RefreshTreeHighlights(ResultTreeView);
                else ResultLinesList.Items.Refresh();
                return;
            }

            if (isTreeView)
            {
                if (ResultSearchCounterText != null)
                {
                    ResultSearchCounterText.Text = _resultTreeSearchTracker.CounterText;
                    ResultSearchCounterText.Visibility = Visibility.Visible;
                }
                if (StatusText != null)
                {
                    StatusText.Text = $"{_resultTreeSearchTracker.Matches.Count} matches found.";
                }
                
                RefreshTreeHighlights(ResultTreeView);
            }
            else
            {
                if (ResultSearchCounterText != null)
                {
                    ResultSearchCounterText.Text = _resultListSearchTracker.CounterText;
                    ResultSearchCounterText.Visibility = Visibility.Visible;
                }
                if (StatusText != null)
                {
                    StatusText.Text = $"{_resultListSearchTracker.Matches.Count} / {_allResultLines.Count} matches found.";
                }

                ResultLinesList.Items.Refresh();
            }

            if (ResultSearchPrevBtn != null) ResultSearchPrevBtn.Visibility = Visibility.Visible;
            if (ResultSearchNextBtn != null) ResultSearchNextBtn.Visibility = Visibility.Visible;
        }

        private void RefreshTreeHighlights(DependencyObject parent)
        {
            if (parent == null) return;

            int childCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is TextBlock tb && (tb.Tag as string == "Key" || tb.Tag as string == "Value"))
                {
                    UpdateTreeTextBlockHighlight(tb, tb.DataContext, tb.Tag as string ?? string.Empty);
                }
                else
                {
                    RefreshTreeHighlights(child);
                }
            }
        }

        private void NavigateToTreeMatch(object? targetNode)
        {
            if (targetNode == null) return;

            var path = new List<object>();
            object? current = targetNode;
            while (current != null)
            {
                path.Add(current);
                if (current is XmlTreeNode xn)
                {
                    current = xn.Parent;
                }
                else if (current is JsonTreeNode jn)
                {
                    current = jn.Parent;
                }
                else
                {
                    current = null;
                }
            }
            path.Reverse();

            ExpandAndSelectNodePath(ResultTreeView, path, 0);
        }

        private void ExpandAndSelectNodePath(ItemsControl parentContainer, List<object> path, int index)
        {
            if (parentContainer == null || path == null || index >= path.Count) return;

            var currentItem = path[index];
            var generator = parentContainer.ItemContainerGenerator;

            var container = generator.ContainerFromItem(currentItem) as TreeViewItem;
            if (container == null)
            {
                if (parentContainer is TreeViewItem tvi && !tvi.IsExpanded)
                {
                    tvi.IsExpanded = true;
                }
                
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    container = generator.ContainerFromItem(currentItem) as TreeViewItem;
                    if (container != null)
                    {
                        ProcessContainer(container, path, index);
                    }
                }), DispatcherPriority.Background);
            }
            else
            {
                ProcessContainer(container, path, index);
            }
        }

        private void ProcessContainer(TreeViewItem container, List<object> path, int index)
        {
            if (index == path.Count - 1)
            {
                container.IsSelected = true;
                container.Focus();
                container.BringIntoView();
            }
            else
            {
                container.IsExpanded = true;
                ExpandAndSelectNodePath(container, path, index + 1);
            }
        }

        private void UnifiedDiffText_Loaded(object sender, RoutedEventArgs e)
        {
            var textBlock = sender as TextBlock;
            if (textBlock != null)
            {
                var row = textBlock.Tag as UnifiedDiffRow;
                if (row != null)
                {
                    FillDiffTextBlock(textBlock, row.Text, row.TextColor);
                }
            }
        }

        private void DetailedRemovedText_Loaded(object sender, RoutedEventArgs e)
        {
            var textBlock = sender as TextBlock;
            if (textBlock != null)
            {
                var row = textBlock.Tag as DetailedDiffRow;
                if (row != null)
                {
                    var brush = new SolidColorBrush(Color.FromRgb(197, 48, 48));
                    FillDiffTextBlock(textBlock, row.LeftText, brush);
                }
            }
        }

        private void DetailedAddedText_Loaded(object sender, RoutedEventArgs e)
        {
            var textBlock = sender as TextBlock;
            if (textBlock != null)
            {
                var row = textBlock.Tag as DetailedDiffRow;
                if (row != null)
                {
                    var brush = new SolidColorBrush(Color.FromRgb(22, 163, 74));
                    FillDiffTextBlock(textBlock, row.RightText, brush);
                }
            }
        }

        private void FillDiffTextBlock(TextBlock textBlock, string text, Brush defaultForeground)
        {
            textBlock.Inlines.Clear();
            var regex = new Regex(@"\[\-(.*?)\-\]|\[\+(.*?)\+\]");
            int lastIndex = 0;
            var matches = regex.Matches(text);

            foreach (Match m in matches)
            {
                if (m.Index > lastIndex)
                {
                    var normalRun = new Run(text.Substring(lastIndex, m.Index - lastIndex));
                    normalRun.Foreground = defaultForeground;
                    textBlock.Inlines.Add(normalRun);
                }

                Run diffRun;
                if (m.Value.StartsWith("[-"))
                {
                    diffRun = new Run(m.Groups[1].Value);
                    diffRun.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
                    diffRun.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                    diffRun.FontWeight = FontWeights.Bold;
                }
                else
                {
                    diffRun = new Run(m.Groups[2].Value);
                    diffRun.Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
                    diffRun.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                    diffRun.FontWeight = FontWeights.Bold;
                }

                textBlock.Inlines.Add(diffRun);
                lastIndex = m.Index + m.Length;
            }

            if (lastIndex < text.Length)
            {
                var remainingRun = new Run(text.Substring(lastIndex));
                remainingRun.Foreground = defaultForeground;
                textBlock.Inlines.Add(remainingRun);
            }
        }

        private void CompareBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Empty
        }

        private void AttachScrollEvents()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                var leftViewer = GetScrollViewer(LeftCompareBox);
                var rightViewer = GetScrollViewer(RightCompareBox);
                if (leftViewer != null)
                {
                    leftViewer.ScrollChanged -= LeftViewer_ScrollChanged;
                    leftViewer.ScrollChanged += LeftViewer_ScrollChanged;
                }
                if (rightViewer != null)
                {
                    rightViewer.ScrollChanged -= RightViewer_ScrollChanged;
                    rightViewer.ScrollChanged += RightViewer_ScrollChanged;
                }
            }), DispatcherPriority.Loaded);
        }

        private void LeftViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (sender is ScrollViewer leftViewer)
            {
                if (SyncScrollButton.IsChecked == true && !_isSyncingScroll)
                {
                    _isSyncingScroll = true;
                    try
                    {
                        var rightViewer = GetScrollViewer(RightCompareBox);
                        if (rightViewer != null)
                        {
                            rightViewer.ScrollToVerticalOffset(leftViewer.VerticalOffset);
                            rightViewer.ScrollToHorizontalOffset(leftViewer.HorizontalOffset);
                        }
                    }
                    finally
                    {
                        _isSyncingScroll = false;
                    }
                }
            }
        }

        private void RightViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (sender is ScrollViewer rightViewer)
            {
                if (SyncScrollButton.IsChecked == true && !_isSyncingScroll)
                {
                    _isSyncingScroll = true;
                    try
                    {
                        var leftViewer = GetScrollViewer(LeftCompareBox);
                        if (leftViewer != null)
                        {
                            leftViewer.ScrollToVerticalOffset(rightViewer.VerticalOffset);
                            leftViewer.ScrollToHorizontalOffset(rightViewer.HorizontalOffset);
                        }
                    }
                    finally
                    {
                        _isSyncingScroll = false;
                    }
                }
            }
        }

        private void SyncScrollButton_Click(object sender, RoutedEventArgs e)
        {
            if (SyncScrollButton.IsChecked == true)
            {
                var leftViewer = GetScrollViewer(LeftCompareBox);
                var rightViewer = GetScrollViewer(RightCompareBox);
                if (leftViewer != null && rightViewer != null)
                {
                    rightViewer.ScrollToVerticalOffset(leftViewer.VerticalOffset);
                    rightViewer.ScrollToHorizontalOffset(leftViewer.HorizontalOffset);
                }
            }
        }

        private ScrollViewer GetScrollViewer(DependencyObject obj)
        {
            if (obj == null) return null;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
            {
                var child = VisualTreeHelper.GetChild(obj, i);
                var viewer = child as ScrollViewer;
                if (viewer != null)
                {
                    return viewer;
                }
                var subViewer = GetScrollViewer(child);
                if (subViewer != null)
                {
                    return subViewer;
                }
            }
            return null;
        }

        private bool IsJson(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            if ((text.StartsWith("{") && text.EndsWith("}")) || (text.StartsWith("[") && text.EndsWith("]")))
            {
                return true;
            }
            return false;
        }

        private bool IsXml(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            try
            {
                var xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(text);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private bool IsHtml(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string trimmed = text.Trim();
            if (!trimmed.StartsWith("<")) return false;
            string lower = trimmed.ToLowerInvariant();
            if (lower.StartsWith("<!doctype html") ||
                lower.Contains("<html") ||
                lower.Contains("<body") ||
                lower.Contains("<meta") ||
                lower.Contains("<table") ||
                lower.Contains("<div") ||
                lower.Contains("<br") ||
                lower.Contains("<span") ||
                lower.Contains("<p ") ||
                lower.Contains("<p>"))
            {
                return true;
            }
            return false;
        }

        private void SideBySideLeftText_Loaded(object sender, RoutedEventArgs e)
        {
            var textBlock = sender as TextBlock;
            if (textBlock != null)
            {
                var row = textBlock.Tag as SideBySideDiffRow;
                if (row != null)
                {
                    FillDiffTextBlock(textBlock, row.LeftText, row.LeftTextColor);
                }
            }
        }

        private void SideBySideRightText_Loaded(object sender, RoutedEventArgs e)
        {
            var textBlock = sender as TextBlock;
            if (textBlock != null)
            {
                var row = textBlock.Tag as SideBySideDiffRow;
                if (row != null)
                {
                    FillDiffTextBlock(textBlock, row.RightText, row.RightTextColor);
                }
            }
        }

        private void TreeViewToggleBtn_Click(object sender, RoutedEventArgs e)
        {
            bool showTree = TreeViewToggleBtn.IsChecked == true;
            ResultLinesList.Visibility = showTree ? Visibility.Collapsed : Visibility.Visible;
            ResultTreeView.Visibility = showTree ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ResultTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue == null) return;
            if (_suppressCopy) return;
        }

        private void ToggleBlock_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ResultLine line)
            {
                line.IsCollapsed = !line.IsCollapsed;
                FilterResultLines();
            }
        }

        private void AnalyzeCollapsibleBlocks()
        {
            foreach (var line in _allResultLines)
            {
                line.IsCollapsible = false;
                line.EndLineNumber = 0;
            }

            bool isXml = false;
            bool isJson = false;
            foreach (var line in _allResultLines)
            {
                string t = line.Text.Trim();
                if (string.IsNullOrEmpty(t)) continue;
                if (t.StartsWith("<")) { isXml = true; break; }
                if (t.StartsWith("{") || t.StartsWith("[")) { isJson = true; break; }
            }

            if (isXml)
            {
                var stack = new Stack<ResultLine>();
                for (int i = 0; i < _allResultLines.Count; i++)
                {
                    var line = _allResultLines[i];
                    string trimmed = line.Text.Trim();
                    
                    if (trimmed.StartsWith("<?") || trimmed.StartsWith("<!--") || trimmed.EndsWith("/>"))
                        continue;

                    var startMatch = Regex.Match(trimmed, @"^<([a-zA-Z0-9_\-\:\.]+)(?:\s+[^>]*?)?>");
                    var endMatch = Regex.Match(trimmed, @"^</([a-zA-Z0-9_\-\:\.]+)>");

                    if (startMatch.Success && !trimmed.StartsWith("</"))
                    {
                        string tagName = startMatch.Groups[1].Value;
                        if (trimmed.Contains($"</{tagName}>"))
                        {
                            continue;
                        }
                        
                        line.IsCollapsible = true;
                        stack.Push(line);
                    }
                    else if (endMatch.Success)
                    {
                        string tagName = endMatch.Groups[1].Value;
                        if (stack.Count > 0)
                        {
                            var matchingStart = stack.Pop();
                            matchingStart.EndLineNumber = line.LineNumber;
                        }
                    }
                }
            }
            else if (isJson)
            {
                var stack = new Stack<ResultLine>();
                for (int i = 0; i < _allResultLines.Count; i++)
                {
                    var line = _allResultLines[i];
                    string trimmed = line.Text.Trim();

                    bool isOpening = trimmed.EndsWith("{") || trimmed.EndsWith("[") || trimmed.EndsWith("{,") || trimmed.EndsWith("[,") || trimmed == "{" || trimmed == "[";
                    bool isClosing = trimmed.StartsWith("}") || trimmed.StartsWith("]") || trimmed.EndsWith("}") || trimmed.EndsWith("]") || trimmed.EndsWith("},") || trimmed.EndsWith("],") || trimmed == "}" || trimmed == "]" || trimmed == "}," || trimmed == "],";

                    if (isOpening && !isClosing)
                    {
                        line.IsCollapsible = true;
                        stack.Push(line);
                    }
                    else if (isClosing && !isOpening)
                    {
                        if (stack.Count > 0)
                        {
                            var matchingStart = stack.Pop();
                            matchingStart.EndLineNumber = line.LineNumber;
                        }
                    }
                }
            }
        }

        //-----------------------------------
        // TEXT VIEW TAB LOGIC
        //-----------------------------------
        private void ResolveSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            PerformResolveSearch(ResolveSearchTextBox.Text);
        }

        private void ResolveSearchTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                bool isShiftPressed = System.Windows.Input.Keyboard.IsKeyDown(System.Windows.Input.Key.LeftShift) || 
                                      System.Windows.Input.Keyboard.IsKeyDown(System.Windows.Input.Key.RightShift);
                PerformResolveSearch(ResolveSearchTextBox.Text, isNext: !isShiftPressed, isPrev: isShiftPressed);
                e.Handled = true;
            }
        }

        private void ResolveSearchButton_Click(object sender, RoutedEventArgs e)
        {
            PerformResolveSearch(ResolveSearchTextBox.Text, isNext: true);
            ResolveSearchTextBox.Focus();
        }

        private void TextViewSearchPrevBtn_Click(object sender, RoutedEventArgs e)
        {
            PerformResolveSearch(ResolveSearchTextBox.Text, isPrev: true);
        }


        private void TextViewSearchNextBtn_Click(object sender, RoutedEventArgs e)
        {
            PerformResolveSearch(ResolveSearchTextBox.Text, isNext: true);
        }

        private void CopyTextBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(ResolveTextTextBox.Text))
            {
                CopyText(ResolveTextTextBox.Text);
            }
        }

        private void PerformResolveSearch(string query, bool isNext = false, bool isPrev = false)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                _textViewSearchTracker.Clear();
                ResolveTextTextBox.SelectionStart = 0;
                ResolveTextTextBox.SelectionLength = 0;
                UpdateTextViewSearchUI();
                return;
            }

            string metaText = ResolveTextTextBox.Text;

            if (_textViewSearchTracker.Query != query)
            {
                // Shared log path for all three diagnostic checkpoints
                const string _diagLog = @"C:\Users\sabiha\.gemini\antigravity-ide\brain\2844687f-d906-4b38-8bb4-16e8586bd0d5\scratch\resolve_diag.log";
                System.IO.File.WriteAllText(_diagLog,
                    $"=== New search: '{query}' at {DateTime.Now:HH:mm:ss.fff} ===\r\n");

                var matches = new List<int>();
                string[] lines = metaText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                int currentOffset = 0;

                for (int i = 0; i < lines.Length; i++)
                {
                    string lineText = lines[i];
                    
                    if (!lineText.TrimStart().StartsWith("\"SerializedData\"", StringComparison.OrdinalIgnoreCase))
                    {
                        int lastIndex = 0;
                        while (true)
                        {
                            int index = lineText.IndexOf(query, lastIndex, StringComparison.OrdinalIgnoreCase);
                            if (index < 0) break;
                            
                            matches.Add(currentOffset + index);
                            lastIndex = index + query.Length;
                        }
                    }
                    
                    currentOffset += lineText.Length;
                    if (currentOffset < metaText.Length && metaText[currentOffset] == '\r')
                    {
                        currentOffset++;
                    }
                    if (currentOffset < metaText.Length && metaText[currentOffset] == '\n')
                    {
                        currentOffset++;
                    }
                }
                // ── DIAGNOSTIC CHECKPOINT 1 ──────────────────────────────────────
                // If these two lengths differ, TextBox.Text normalised line endings,
                // making all match indices wrong relative to SelectionStart space.
                System.IO.File.AppendAllText(_diagLog,
                    $"[CP1] query='{query}' " +
                    $"metaText.Length={metaText.Length} " +
                    $"TextBox.Text.Length={ResolveTextTextBox.Text.Length} " +
                    $"lines.Count={lines.Length} " +
                    $"matches.Count={matches.Count}\r\n");

                // ── DIAGNOSTIC CHECKPOINT 2 ──────────────────────────────────────
                // SubstringAtIdx MUST equal query for every entry.
                // If it does not, cumulative offset calculation is wrong.
                for (int mIdx = 0; mIdx < matches.Count; mIdx++)
                {
                    int idx = matches[mIdx];
                    bool inBounds = idx >= 0 && idx + query.Length <= metaText.Length;
                    string sub = inBounds ? metaText.Substring(idx, query.Length) : "[OUT_OF_BOUNDS]";
                    int ctxStart = Math.Max(0, idx - 30);
                    int ctxLen   = Math.Min(metaText.Length - ctxStart, query.Length + 60);
                    string ctx   = inBounds ? metaText.Substring(ctxStart, ctxLen).Replace("\r", "\\r").Replace("\n", "\\n") : "";
                    System.IO.File.AppendAllText(_diagLog,
                        $"[CP2 Match {mIdx + 1}/{matches.Count}] " +
                        $"idx={idx} Sub='{sub}' Ctx=\"...{ctx}...\"\r\n");
                }

                _textViewSearchTracker.Initialize(query, matches);
            }
            else if (isNext)
            {
                _textViewSearchTracker.NavigateNext();
            }
            else if (isPrev)
            {
                _textViewSearchTracker.NavigatePrev();
            }

            UpdateTextViewSearchUI();

            if (_textViewSearchTracker.HasMatches)
            {
                int matchIndex = _textViewSearchTracker.GetCurrentMatch();

                // Get the currently focused element
                var window = System.Windows.Window.GetWindow(this);
                var focusedElement = window != null ? System.Windows.Input.FocusManager.GetFocusedElement(window) : null;

                _suppressCopy = true;
                try
                {
                    // Temporarily focus ResolveTextTextBox to realize visual selection and layout updates
                    ResolveTextTextBox.Focus();
                    ResolveTextTextBox.Select(matchIndex, query.Length);
                }
                finally
                {
                    _suppressCopy = false;
                }

                var line = ResolveTextTextBox.Document.GetLineByOffset(matchIndex);
                if (line != null)
                {
                    ResolveTextTextBox.ScrollToLine(line.LineNumber);
                }

                // ── DIAGNOSTIC CHECKPOINT 3 ──────────────────────────────────────
                // After Select(): SelectionStart MUST equal matchIndex.
                // SelectedText MUST equal query.
                // If they differ, the TextBox uses a different index space.
                string subAtIdx = (matchIndex >= 0 && matchIndex + query.Length <= ResolveTextTextBox.Text.Length)
                    ? ResolveTextTextBox.Text.Substring(matchIndex, query.Length)
                    : "[OUT_OF_BOUNDS]";
                System.IO.File.AppendAllText(
                    @"C:\Users\sabiha\.gemini\antigravity-ide\brain\2844687f-d906-4b38-8bb4-16e8586bd0d5\scratch\resolve_diag.log",
                    $"[CP3] matchIndex={matchIndex} " +
                    $"SelectionStart={ResolveTextTextBox.SelectionStart} " +
                    $"SelectionLength={ResolveTextTextBox.SelectionLength} " +
                    $"SelectedText='{ResolveTextTextBox.SelectedText}' " +
                    $"SubstringAtMatchIndex='{subAtIdx}' " +
                    $"TextBox.Text.Length={ResolveTextTextBox.Text.Length} " +
                    $"lineIndex={(line != null ? line.LineNumber : -1)}\r\n");

                // Restore previous focus to preserve user cursor and flow
                if (focusedElement is System.Windows.IInputElement inputElement)
                {
                    inputElement.Focus();
                }
            }
        }

        private void UpdateTextViewSearchUI()
        {
            string query = ResolveSearchTextBox != null ? ResolveSearchTextBox.Text : string.Empty;

            if (string.IsNullOrWhiteSpace(query) || !_textViewSearchTracker.HasMatches)
            {
                if (TextViewSearchCounterText != null) TextViewSearchCounterText.Visibility = Visibility.Collapsed;
                if (TextViewSearchPrevBtn != null) TextViewSearchPrevBtn.Visibility = Visibility.Collapsed;
                if (TextViewSearchNextBtn != null) TextViewSearchNextBtn.Visibility = Visibility.Collapsed;
                return;
            }

            if (TextViewSearchCounterText != null)
            {
                TextViewSearchCounterText.Text = _textViewSearchTracker.CounterText;
                TextViewSearchCounterText.Visibility = Visibility.Visible;
            }

            if (TextViewSearchPrevBtn != null) TextViewSearchPrevBtn.Visibility = Visibility.Visible;
            if (TextViewSearchNextBtn != null) TextViewSearchNextBtn.Visibility = Visibility.Visible;
        }

        private void CompareSearchTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (CompareSearchTextBox.Text == "Search differences...")
            {
                CompareSearchTextBox.Text = string.Empty;
                CompareSearchTextBox.Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59));
            }
        }

        private void CompareSearchTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(CompareSearchTextBox.Text))
            {
                CompareSearchTextBox.Text = "Search differences...";
                CompareSearchTextBox.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
            }
        }

        private void CompareSearchTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                FilterCompareResults();
            }
        }

        private void CompareSearchButton_Click(object sender, RoutedEventArgs e)
        {
            FilterCompareResults();
        }

        private void CompareClearSearchButton_Click(object sender, RoutedEventArgs e)
        {
            CompareSearchTextBox.Text = "Search differences...";
            CompareSearchTextBox.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
            FilterCompareResults();
        }

        private void FilterCompareResults()
        {
            string query = CompareSearchTextBox.Text;
            if (query == "Search differences...")
            {
                query = string.Empty;
            }
            query = query.Trim();

            // Filter Unified
            _unifiedRows.Clear();
            foreach (var row in _allUnifiedRows)
            {
                if (string.IsNullOrEmpty(query) || (row.Text != null && row.Text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    _unifiedRows.Add(row);
                }
            }

            // Filter Detailed
            _detailedRows.Clear();
            foreach (var row in _allDetailedRows)
            {
                bool matchesLeft = row.LeftText != null && row.LeftText.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                bool matchesRight = row.RightText != null && row.RightText.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                if (string.IsNullOrEmpty(query) || matchesLeft || matchesRight)
                {
                    _detailedRows.Add(row);
                }
            }

            // Filter Side-by-Side
            _sideBySideRows.Clear();
            foreach (var row in _allSideBySideRows)
            {
                bool matchesLeft = row.LeftText != null && row.LeftText.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                bool matchesRight = row.RightText != null && row.RightText.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                if (string.IsNullOrEmpty(query) || matchesLeft || matchesRight)
                {
                    _sideBySideRows.Add(row);
                }
            }

            UpdateChangeNavigation(selectFirst: true);
        }

        private string FormatCopiedStatusText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return "Copied!";
            }
            string trimmed = text.Trim();
            trimmed = trimmed.Replace("\r\n", " ").Replace("\n", " ").Replace("\t", " ");
            trimmed = System.Text.RegularExpressions.Regex.Replace(trimmed, @"\s+", " ");
            if (trimmed.Length > 15)
            {
                trimmed = trimmed.Substring(0, 15) + "...";
            }
            return $"“{trimmed}” Copied!";
        }

        private void LinkedInLink_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start("explorer.exe", "https://www.linkedin.com/in/sabihanurdiler1/");
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Could not open profile: " + ex.Message);
            }
        }

        // ── SHARED COPY & FEEDBACK SERVICE ──────────────────────────────────────
        private System.Windows.Threading.DispatcherTimer _copyResetTimer;

        private void CopyText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            try
            {
                Clipboard.SetText(text);
                ShowCopyFeedback(text);
            }
            catch (Exception)
            {
                ShowCopyFeedback("Copy error!");
            }
        }

        private void ShowCopyFeedback(string text)
        {
            if (text == "Copy error!")
            {
                GlobalStatusText.Text = "Copy error!";
            }
            else
            {
                string trimmed = text.Trim();
                trimmed = trimmed.Replace("\r\n", " ").Replace("\n", " ").Replace("\t", " ");
                trimmed = System.Text.RegularExpressions.Regex.Replace(trimmed, @"\s+", " ");
                
                if (trimmed.Length > 20)
                {
                    trimmed = trimmed.Substring(0, 20) + "...";
                }
                GlobalStatusText.Text = $"Copied: \"{trimmed}\"";
            }

            if (_copyResetTimer == null)
            {
                _copyResetTimer = new System.Windows.Threading.DispatcherTimer();
                _copyResetTimer.Interval = TimeSpan.FromSeconds(10);
                _copyResetTimer.Tick += (s, e) =>
                {
                    GlobalStatusText.Text = "Ready";
                    _copyResetTimer.Stop();
                };
            }
            else
            {
                _copyResetTimer.Stop();
            }
            _copyResetTimer.Start();
        }

        // ── RESULT & TREE VIEW INTERACTIVE HANDLERS ─────────────────────────────
        private void ResultLineTextBlock_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (CopyAtClickCheckBox?.IsChecked == true && sender is TextBlock tb && tb.DataContext is ResultLine line)
            {
                if (!string.IsNullOrEmpty(line.Text))
                {
                    CopyText(line.Text);
                }
            }
        }

        private void ResultLineCopy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Parent is ContextMenu contextMenu && contextMenu.PlacementTarget is TextBlock tb && tb.DataContext is ResultLine line)
            {
                if (!string.IsNullOrEmpty(line.Text))
                {
                    CopyText(line.Text);
                }
            }
        }

        private void TreeTextBlock_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2 && sender is TextBlock tb && tb.DataContext != null)
            {
                string part = tb.Tag as string ?? string.Empty;
                string textToCopy = string.Empty;
                if (tb.DataContext is XmlTreeNode xNode)
                {
                    textToCopy = (part == "Key") ? xNode.Key : xNode.Value;
                }
                else if (tb.DataContext is JsonTreeNode jNode)
                {
                    textToCopy = (part == "Key") ? jNode.Key : jNode.Value;
                }

                if (!string.IsNullOrEmpty(textToCopy))
                {
                    CopyText(textToCopy);
                }
            }
        }

        private void TreeTextCopy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Parent is ContextMenu contextMenu && contextMenu.PlacementTarget is TextBlock tb)
            {
                string part = tb.Tag as string ?? string.Empty;
                string textToCopy = string.Empty;
                if (tb.DataContext is XmlTreeNode xNode)
                {
                    textToCopy = (part == "Key") ? xNode.Key : xNode.Value;
                }
                else if (tb.DataContext is JsonTreeNode jNode)
                {
                    textToCopy = (part == "Key") ? jNode.Key : jNode.Value;
                }
                if (!string.IsNullOrEmpty(textToCopy))
                {
                    CopyText(textToCopy);
                }
            }
        }

        // ── TEXT VIEW INTERACTIVE HANDLERS ──────────────────────────────────────
        private void TextEditorCopy_Click(object sender, RoutedEventArgs e)
        {
            if (ResolveTextTextBox.SelectionLength > 0)
            {
                CopyText(ResolveTextTextBox.SelectedText);
            }
        }

        // ── COMPARE RESULT INTERACTIVE HANDLERS ─────────────────────────────────
        private void UnifiedDiffText_Click(object sender, MouseButtonEventArgs e)
        {
            if (CopyAtClickCheckBox?.IsChecked == true && sender is TextBlock tb && tb.DataContext is UnifiedDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.Text))
                {
                    CopyText(row.Text);
                }
            }
        }

        private void UnifiedDiffCopy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Parent is ContextMenu contextMenu && contextMenu.PlacementTarget is TextBlock tb && tb.DataContext is UnifiedDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.Text))
                {
                    CopyText(row.Text);
                }
            }
        }

        private void UnifiedDiffListContextMenu_Click(object sender, RoutedEventArgs e)
        {
            if (UnifiedDiffList.SelectedItem is UnifiedDiffRow row && !string.IsNullOrEmpty(row.Text))
            {
                CopyText(row.Text);
            }
        }

        private void SideBySideLeftText_Click(object sender, MouseButtonEventArgs e)
        {
            if (CopyAtClickCheckBox?.IsChecked == true && sender is TextBlock tb && tb.DataContext is SideBySideDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.LeftText))
                {
                    CopyText(row.LeftText);
                }
            }
        }

        private void SideBySideLeftCopy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Parent is ContextMenu contextMenu && contextMenu.PlacementTarget is TextBlock tb && tb.DataContext is SideBySideDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.LeftText))
                {
                    CopyText(row.LeftText);
                }
            }
        }

        private void SideBySideRightText_Click(object sender, MouseButtonEventArgs e)
        {
            if (CopyAtClickCheckBox?.IsChecked == true && sender is TextBlock tb && tb.DataContext is SideBySideDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.RightText))
                {
                    CopyText(row.RightText);
                }
            }
        }

        private void SideBySideRightCopy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Parent is ContextMenu contextMenu && contextMenu.PlacementTarget is TextBlock tb && tb.DataContext is SideBySideDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.RightText))
                {
                    CopyText(row.RightText);
                }
            }
        }

        private void SideBySideDiffListContextMenu_Click(object sender, RoutedEventArgs e)
        {
            if (SideBySideDiffList.SelectedItem is SideBySideDiffRow row)
            {
                string text = !string.IsNullOrEmpty(row.RightText) ? row.RightText : row.LeftText;
                CopyText(text);
            }
        }

        private void DetailedRemovedText_Click(object sender, MouseButtonEventArgs e)
        {
            if (CopyAtClickCheckBox?.IsChecked == true && sender is TextBlock tb && tb.DataContext is DetailedDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.LeftText))
                {
                    CopyText(row.LeftText);
                }
            }
        }

        private void DetailedRemovedCopy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Parent is ContextMenu contextMenu && contextMenu.PlacementTarget is TextBlock tb && tb.DataContext is DetailedDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.LeftText))
                {
                    CopyText(row.LeftText);
                }
            }
        }

        private void DetailedAddedText_Click(object sender, MouseButtonEventArgs e)
        {
            if (CopyAtClickCheckBox?.IsChecked == true && sender is TextBlock tb && tb.DataContext is DetailedDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.RightText))
                {
                    CopyText(row.RightText);
                }
            }
        }

        private void DetailedAddedCopy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Parent is ContextMenu contextMenu && contextMenu.PlacementTarget is TextBlock tb && tb.DataContext is DetailedDiffRow row)
            {
                if (!string.IsNullOrEmpty(row.RightText))
                {
                    CopyText(row.RightText);
                }
            }
        }

        private void DetailedDiffListContextMenu_Click(object sender, RoutedEventArgs e)
        {
            if (DetailedDiffList.SelectedItem is DetailedDiffRow row)
            {
                string text = !string.IsNullOrEmpty(row.RightText) ? row.RightText : row.LeftText;
                CopyText(text);
            }
        }

        private void TreeViewContextMenuCopy_Click(object sender, RoutedEventArgs e)
        {
            if (ResultTreeView.SelectedItem != null)
            {
                string textToCopy = string.Empty;
                if (ResultTreeView.SelectedItem is XmlTreeNode xNode)
                {
                    textToCopy = !string.IsNullOrEmpty(xNode.Value) ? $"{xNode.Key} : {xNode.Value}" : xNode.Key;
                }
                else if (ResultTreeView.SelectedItem is JsonTreeNode jNode)
                {
                    textToCopy = !string.IsNullOrEmpty(jNode.Value) ? $"{jNode.Key} : {jNode.Value}" : jNode.Key;
                }

                if (!string.IsNullOrEmpty(textToCopy))
                {
                    CopyText(textToCopy);
                }
            }
        }

        // ── COMPARE CHANGE NAVIGATION (VISUAL STUDIO GIT CHANGES STYLE) ──────────────────────
        private List<DiffLocation> GetCurrentDiffLocations()
        {
            var locations = new List<DiffLocation>();
            
            if (SideBySideBtn.IsChecked == true)
            {
                int start = -1;
                for (int i = 0; i < _sideBySideRows.Count; i++)
                {
                    var row = _sideBySideRows[i];
                    bool isDiff = row.LeftBackground != Brushes.Transparent || row.RightBackground != Brushes.Transparent;
                    if (isDiff)
                    {
                        if (start == -1) start = i;
                    }
                    else
                    {
                        if (start != -1)
                        {
                            locations.Add(new DiffLocation { FirstRowIndex = start, LastRowIndex = i - 1 });
                            start = -1;
                        }
                    }
                }
                if (start != -1)
                {
                    locations.Add(new DiffLocation { FirstRowIndex = start, LastRowIndex = _sideBySideRows.Count - 1 });
                }
            }
            else if (UnifiedBtn.IsChecked == true)
            {
                int start = -1;
                for (int i = 0; i < _unifiedRows.Count; i++)
                {
                    var row = _unifiedRows[i];
                    bool isDiff = row.Status != "Same";
                    if (isDiff)
                    {
                        if (start == -1) start = i;
                    }
                    else
                    {
                        if (start != -1)
                        {
                            locations.Add(new DiffLocation { FirstRowIndex = start, LastRowIndex = i - 1 });
                            start = -1;
                        }
                    }
                }
                if (start != -1)
                {
                    locations.Add(new DiffLocation { FirstRowIndex = start, LastRowIndex = _unifiedRows.Count - 1 });
                }
            }
            else if (DetailedBtn.IsChecked == true)
            {
                int start = -1;
                for (int i = 0; i < _detailedRows.Count; i++)
                {
                    if (start == -1)
                    {
                        start = i;
                    }
                    else
                    {
                        if (_detailedRows[i].LineNumber != _detailedRows[i - 1].LineNumber + 1)
                        {
                            locations.Add(new DiffLocation { FirstRowIndex = start, LastRowIndex = i - 1 });
                            start = i;
                        }
                    }
                }
                if (start != -1)
                {
                    locations.Add(new DiffLocation { FirstRowIndex = start, LastRowIndex = _detailedRows.Count - 1 });
                }
            }
            
            return locations;
        }

        private void UpdateChangeNavigation(bool selectFirst = true)
        {
            _diffLocations = GetCurrentDiffLocations();
            
            if (_diffLocations.Count > 0)
            {
                if (selectFirst || _currentChangeIndex < 0 || _currentChangeIndex >= _diffLocations.Count)
                {
                    _currentChangeIndex = 0;
                }
                UpdateChangeCounterUI();
                if (selectFirst)
                {
                    NavigateToCurrentChange(); // NavigateToCurrentChange already calls UpdateActiveDiffHighlight.
                }
                else
                {
                    UpdateActiveDiffHighlight(); // Ensure highlight is applied even when not scrolling.
                }
            }
            else
            {
                _currentChangeIndex = -1;
                UpdateChangeCounterUI();
                UpdateActiveDiffHighlight(); // Clear all highlights when no diffs exist.
            }
        }

        private void UpdateChangeCounterUI()
        {
            if (ChangeCounterText == null) return;
            
            int displayIndex = _currentChangeIndex + 1;
            int totalCount = _diffLocations.Count;
            
            if (totalCount == 0)
            {
                ChangeCounterText.Text = "0 / 0";
                PrevChangeBtn.IsEnabled = false;
                NextChangeBtn.IsEnabled = false;
            }
            else
            {
                ChangeCounterText.Text = $"{displayIndex} / {totalCount}";
                PrevChangeBtn.IsEnabled = _currentChangeIndex > 0;
                NextChangeBtn.IsEnabled = _currentChangeIndex < totalCount - 1;
            }
        }

        private void NavigateToCurrentChange()
        {
            if (_currentChangeIndex < 0 || _currentChangeIndex >= _diffLocations.Count) return;
            
            var loc = _diffLocations[_currentChangeIndex];
            int indexToSelect = loc.FirstRowIndex;
            
            // Update active highlight BEFORE scrolling so the bar renders at the correct row.
            UpdateActiveDiffHighlight();

            if (SideBySideBtn.IsChecked == true)
            {
                if (indexToSelect >= 0 && indexToSelect < SideBySideDiffList.Items.Count)
                {
                    SideBySideDiffList.SelectedIndex = indexToSelect;
                    SideBySideDiffList.ScrollIntoView(SideBySideDiffList.Items[indexToSelect]);
                }
            }
            else if (UnifiedBtn.IsChecked == true)
            {
                if (indexToSelect >= 0 && indexToSelect < UnifiedDiffList.Items.Count)
                {
                    UnifiedDiffList.SelectedIndex = indexToSelect;
                    UnifiedDiffList.ScrollIntoView(UnifiedDiffList.Items[indexToSelect]);
                }
            }
            else if (DetailedBtn.IsChecked == true)
            {
                if (indexToSelect >= 0 && indexToSelect < DetailedDiffList.Items.Count)
                {
                    DetailedDiffList.SelectedIndex = indexToSelect;
                    DetailedDiffList.ScrollIntoView(DetailedDiffList.Items[indexToSelect]);
                }
            }
        }

        // ── ACTIVE CHANGE HIGHLIGHT ──────────────────────────────────────────────────────────
        /// <summary>
        /// Sets IsActiveDiff=true on every row that belongs to the currently active DiffLocation
        /// and clears it on all other rows. This drives the accent bar and brightness overlay in
        /// the XAML templates. No navigation, search, or rendering logic is touched.
        /// </summary>
        private void UpdateActiveDiffHighlight()
        {
            // Determine active index range (inclusive).
            int first = -1, last = -1;
            if (_currentChangeIndex >= 0 && _currentChangeIndex < _diffLocations.Count)
            {
                var loc = _diffLocations[_currentChangeIndex];
                first = loc.FirstRowIndex;
                last  = loc.LastRowIndex;
            }

            // Apply to whichever collection is currently visible.
            if (SideBySideBtn.IsChecked == true)
            {
                for (int i = 0; i < _sideBySideRows.Count; i++)
                    _sideBySideRows[i].IsActiveDiff = (i >= first && i <= last);
            }
            else if (UnifiedBtn.IsChecked == true)
            {
                for (int i = 0; i < _unifiedRows.Count; i++)
                    _unifiedRows[i].IsActiveDiff = (i >= first && i <= last);
            }
            else if (DetailedBtn.IsChecked == true)
            {
                for (int i = 0; i < _detailedRows.Count; i++)
                    _detailedRows[i].IsActiveDiff = (i >= first && i <= last);
            }
        }

        private void PrevChangeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentChangeIndex > 0)
            {
                _currentChangeIndex--;
                UpdateChangeCounterUI();
                NavigateToCurrentChange();
            }
        }

        private void NextChangeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentChangeIndex < _diffLocations.Count - 1)
            {
                _currentChangeIndex++;
                UpdateChangeCounterUI();
                NavigateToCurrentChange();
            }
        }
    }

    //-----------------------------------
    // MODEL CLASS DECLARATIONS
    //-----------------------------------
    public class UnifiedDiffRow : System.ComponentModel.INotifyPropertyChanged
    {
        public string LeftLineNumber { get; set; } = "";
        public string RightLineNumber { get; set; } = "";
        public string Prefix { get; set; } = "  ";
        public string Text { get; set; } = "";
        public string Status { get; set; } = "Same";
        
        public Brush RowBackground { get; set; } = Brushes.Transparent;
        public Brush TextColor { get; set; } = Brushes.LightGray;

        // ── Active change highlight (purely visual, does not affect diff logic) ──
        private static readonly Brush _activeOverlay = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255)); // ~15% white overlay
        private bool _isActiveDiff;
        public bool IsActiveDiff
        {
            get => _isActiveDiff;
            set
            {
                if (_isActiveDiff != value)
                {
                    _isActiveDiff = value;
                    OnPropertyChanged(nameof(IsActiveDiff));
                    OnPropertyChanged(nameof(ActiveBarWidth));
                    OnPropertyChanged(nameof(ActiveOverlayBrush));
                }
            }
        }
        public double ActiveBarWidth => _isActiveDiff ? 3d : 0d;
        public Brush  ActiveOverlayBrush => _isActiveDiff ? _activeOverlay : Brushes.Transparent;

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }

    public class DetailedDiffRow : System.ComponentModel.INotifyPropertyChanged
    {
        public int LineNumber { get; set; }
        public string Status { get; set; } = "";
        public string LeftText { get; set; } = "";
        public string RightText { get; set; } = "";

        public Visibility ShowRemovedBadge => (Status == "REMOVED" || Status == "REMOVED / ADDED") ? Visibility.Visible : Visibility.Collapsed;
        public Visibility ShowAddedBadge => (Status == "ADDED" || Status == "REMOVED / ADDED") ? Visibility.Visible : Visibility.Collapsed;

        // ── Active change highlight (purely visual) ──
        private static readonly Brush _activeOverlay = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255));
        private bool _isActiveDiff;
        public bool IsActiveDiff
        {
            get => _isActiveDiff;
            set
            {
                if (_isActiveDiff != value)
                {
                    _isActiveDiff = value;
                    OnPropertyChanged(nameof(IsActiveDiff));
                    OnPropertyChanged(nameof(ActiveBarWidth));
                    OnPropertyChanged(nameof(ActiveOverlayBrush));
                }
            }
        }
        public double ActiveBarWidth => _isActiveDiff ? 3d : 0d;
        public Brush  ActiveOverlayBrush => _isActiveDiff ? _activeOverlay : Brushes.Transparent;

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }

    public class SideBySideDiffRow : System.ComponentModel.INotifyPropertyChanged
    {
        public string LeftLineNumber { get; set; } = "";
        public string RightLineNumber { get; set; } = "";
        public string LeftText { get; set; } = "";
        public string RightText { get; set; } = "";
        public Brush LeftBackground { get; set; } = Brushes.Transparent;
        public Brush LeftTextColor { get; set; } = new SolidColorBrush(Color.FromRgb(45, 55, 72));
        public Brush RightBackground { get; set; } = Brushes.Transparent;
        public Brush RightTextColor { get; set; } = new SolidColorBrush(Color.FromRgb(45, 55, 72));

        // ── Active change highlight (purely visual) ──
        private static readonly Brush _activeOverlay = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255));
        private bool _isActiveDiff;
        public bool IsActiveDiff
        {
            get => _isActiveDiff;
            set
            {
                if (_isActiveDiff != value)
                {
                    _isActiveDiff = value;
                    OnPropertyChanged(nameof(IsActiveDiff));
                    OnPropertyChanged(nameof(ActiveBarWidth));
                    OnPropertyChanged(nameof(ActiveOverlayBrush));
                }
            }
        }
        public double ActiveBarWidth => _isActiveDiff ? 3d : 0d;
        public Brush  ActiveOverlayBrush => _isActiveDiff ? _activeOverlay : Brushes.Transparent;

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }

    public class ResultLine : System.ComponentModel.INotifyPropertyChanged
    {
        private bool _isCollapsed = false;
        public int LineNumber { get; set; }
        public string Text { get; set; } = "";
        public string XmlPath { get; set; } = "";
        
        public bool IsCollapsible { get; set; } = false;
        public int EndLineNumber { get; set; } = 0;
        
        public bool IsCollapsed
        {
            get => _isCollapsed;
            set
            {
                if (_isCollapsed != value)
                {
                    _isCollapsed = value;
                    OnPropertyChanged(nameof(IsCollapsed));
                    OnPropertyChanged(nameof(ToggleIcon));
                    OnPropertyChanged(nameof(DisplayText));
                }
            }
        }
        
        public string DisplayText
        {
            get
            {
                if (IsCollapsed)
                {
                    string trimmed = Text.Trim();
                    if (trimmed.StartsWith("<"))
                    {
                        var tagRegex = new Regex(@"^<([a-zA-Z0-9_\-\:\.]+)(?:\s+[^>]*?)?>");
                        var match = tagRegex.Match(trimmed);
                        if (match.Success)
                        {
                            string tagName = match.Groups[1].Value;
                            return Text + " ... </" + tagName + ">";
                        }
                    }
                    else if (trimmed.EndsWith("{") || trimmed == "{")
                    {
                        return Text + " ... }";
                    }
                    else if (trimmed.EndsWith("[") || trimmed == "[")
                    {
                        return Text + " ... ]";
                    }
                    return Text + " ...";
                }
                return Text;
            }
        }

        public string ToggleIcon => IsCollapsed ? "▶" : "▼";

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }

    public class DiffLocation
    {
        public int FirstRowIndex { get; set; }
        public int LastRowIndex { get; set; }
    }
}
