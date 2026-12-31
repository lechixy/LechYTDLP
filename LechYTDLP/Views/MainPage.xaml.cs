using LechYTDLP.Classes;
using LechYTDLP.Components;
using LechYTDLP.Controllers;
using LechYTDLP.Core;
using LechYTDLP.Services;
using LechYTDLP.Util;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using Sentry;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.Resources;
using Windows.Foundation;
using Windows.Storage;
using Windows.System;
using Windows.UI;
using Windows.UI.ViewManagement;
using static LechYTDLP.Views.SettingsPage;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace LechYTDLP.Views;

/// <summary>One link in the summary under the text box.</summary>
public sealed record LinkRow(string Link, string Name, string RemoveLabel);

/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class MainPage : Page
{
    // Base
    private bool _initialized = false;
    // Text
    private string _textboxText = "";
    public string Text => _textboxText;
    public string SetText(string text) => _textboxText = text;

    public ObservableCollection<SearchRequest> ActiveSearchRequests { get; } = [];

    // Link summary
    private const int MaxShownLinks = 3;
    private readonly ObservableCollection<LinkRow> _linkRows = [];
    private string[] _links = [];
    /// <summary>Where the links came from and what was left out. It is shown while the text box has only these links.</summary>
    private string _linkNote = string.Empty;
    private string[] _notedLinks = [];

    // Animations
    private static readonly TimeSpan SlideTime = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan WipeTime = TimeSpan.FromMilliseconds(600);
    private static readonly Vector2 EaseStart = new(0.2f, 0);
    private static readonly Vector2 EaseEnd = new(0, 1);
    private const float SummaryGap = 16;
    // Letters can be a little wider than the text block.
    private const float TextOverhang = 8;
    private readonly bool _animationsEnabled = new UISettings().AnimationsEnabled;
    private InsetClip _nameClip = null!;
    private InsetClip _siteClip = null!;
    private InsetClip _summaryClip = null!;
    private float _summaryHeight;
    private string? _site;

    public MainPage()
    {
        InitializeComponent();
        SetUpAnimations();

        LinkTextBox.PlaceholderText = Main.GetDynamicSearchBoxPlaceholder();
        PresetComboBox.ItemsSource = SettingsService.Presets;
        PresetComboBox.SelectedItem = SettingsService.SelectedPreset;
        ProcessingListView.ItemsSource = ActiveSearchRequests;
        LinkSummaryList.ItemsSource = _linkRows;

        _initialized = true;

        LinkTextBox.Text = Text;
        UpdateTextDependingOnLink(Text);

        App.DownloadController.RequestsChanged += OnRequestsChanged;
        App.DownloadController.SearchStarted += OnSearchStarted;
        App.DownloadController.SearchFinished += OnSearchFinished;
        App.DownloadController.SearchCanceled += OnSearchCanceled;
        App.DownloadController.SearchFailed += OnSearchFailed;

        foreach (var request in App.DownloadController.ActiveRequests)
        {
            ActiveSearchRequests.Add(request);
        }

        //var mockRequests = new[]
        //{
        //    new SearchRequest("aadklşgkrw30ık9-6y0w36b906290690246b90*234069b23klsklşhsklşfh"),
        //    new SearchRequest("blskdfhklşisflşikh35byı0*eı0yıopetohlşkdflkşhe6yı*36o35op63o6"),
        //    new SearchRequest("asklhklşsadklşighaslşdkig30*e56350*ykoetrkye6390*6490*390*630c")
        //};

        //foreach (var request in mockRequests)
        //{
        //    ActiveSearchRequests.Add(request);
        //}

        UpdateGlobalInfoBar();

        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                LinkTextBox.Focus(FocusState.Programmatic);
            }
            catch { }
        });
    }

    /**
     * Controller Events
     */

    private void OnSearchStarted(
        SearchRequest request)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                if (!ActiveSearchRequests.Any(
                    x => x.Id == request.Id))
                {
                    ActiveSearchRequests.Add(request);
                }

                UpdateGlobalInfoBar();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Error adding search request: {ex.Message}");
                SentrySdk.CaptureException(ex);
            }
        });
    }

    private void OnSearchFinished(
        SearchRequest request)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                RemoveRequest(request.Id);
                UpdateGlobalInfoBar();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Error removing search request: {ex.Message}");
                SentrySdk.CaptureException(ex);
            }
        });
    }


    private void OnSearchCanceled(
        SearchRequest request)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                RemoveRequest(request.Id);
                UpdateGlobalInfoBar();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Error removing canceled search request: {ex.Message}");
                SentrySdk.CaptureException(ex);
            }
        });
    }


    private void OnSearchFailed(
        SearchRequest request,
        Exception exception)
    {
        Debug.WriteLine(
            $"Search failed: {request.Url}");

        Debug.WriteLine(
            exception);

        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                RemoveRequest(request.Id);
                UpdateGlobalInfoBar();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Error removing failed search request: {ex.Message}");
                SentrySdk.CaptureException(ex);
            }
        });
    }

    private void OnRequestsChanged()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                var requests = App.DownloadController.ActiveRequests;
                ActiveSearchRequests.Clear();

                foreach (var request in requests)
                {
                    ActiveSearchRequests.Add(request);
                }

                UpdateGlobalInfoBar();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Error updating search requests: {ex.Message}");
                SentrySdk.CaptureException(ex);
            }
        });
    }

    private void RemoveRequest(Guid requestId)
    {
        var request =
            ActiveSearchRequests.FirstOrDefault(
                x => x.Id == requestId);

        if (request != null)
        {
            ActiveSearchRequests.Remove(request);
        }
    }

    private void UpdateGlobalInfoBar()
    {
        int count =
            ActiveSearchRequests.Count;

        if (count <= 0)
        {
            ProcessingButton.Visibility = Visibility.Collapsed;
            ProcessingTeachingTip.IsOpen = false;
            return;
        }

        if (ProcessingButton.Visibility != Visibility.Visible) ProcessingButton.Visibility = Visibility.Visible;

        ProcessingButtonText.Text =
            count == 1
                ? App.LocalizationService.Get("UrlProcessing")
                : App.LocalizationService.Get("UrlsProcessing", count);
    }

    public void CancelSearch(Guid requestId)
    {
        bool canceled =
            App.DownloadController.Cancel(requestId);

        Debug.WriteLine(
            $"Cancel search {requestId}: {canceled}");
    }

    private void CancelAllSearches()
    {
        App.DownloadController.CancelAll();
    }

    /**
     * UI Events
     */

    private void OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.Name == "DownloadButton")
        {
            StartSearch();
            return;
        }
        else if (button.Name == "PasteTextButton")
        {
            _ = PasteAndSearchAsync();
        }
        else if (button.Name == "StarButton")
        {
            _ = StarService.ShowDialogAsync();
        }
        else if (button.Name == "ProcessingButton")
        {
            ProcessingTeachingTip.IsOpen = !ProcessingTeachingTip.IsOpen;
        }
        else if (button.Name == "ProcessingCancelButton")
        {
            CancelSearch(((SearchRequest)button.Tag).Id);
        }
    }

    private void OnClearLinks(object sender, RoutedEventArgs e)
    {
        LinkTextBox.Text = string.Empty;
        LinkTextBox.Focus(FocusState.Programmatic);
    }

    private void OnRemoveLink(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string link }) return;

        LinkTextBox.Text = string.Join(' ', _links.Where(other => other != link));
        LinkTextBox.Focus(FocusState.Programmatic);
    }

    /// <summary>Shows the links under the text box, because the box is too short to show more than one.</summary>
    private void UpdateLinkSummary()
    {
        var links = LinkList.Split(LinkTextBox.Text);
        if (links.Length == 0) SetLinkNote([], 0, string.Empty);

        var many = links.Length > 1;
        // The old rows stay while the summary fades out.
        if (many && !links.SequenceEqual(_links))
        {
            _links = links;
            _linkRows.Clear();
            foreach (var link in links.Take(MaxShownLinks))
            {
                var name = LinkList.ShortName(link);
                _linkRows.Add(new LinkRow(link, name, App.LocalizationService.Get("RemoveLink", name)));
            }
        }

        LinkSummary.Visibility = DownloadCountText.Visibility = many ? Visibility.Visible : Visibility.Collapsed;
        if (!many)
        {
            MovePreset();
            return;
        }

        DownloadCountText.Text = links.Length.ToString();
        LinkSummaryTitle.Text = App.LocalizationService.Get("LinksReady", links.Length);

        LinkSummaryNote.Text = links.All(_notedLinks.Contains) ? _linkNote : string.Empty;
        LinkSummaryNote.Visibility = LinkSummaryNote.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        LinkSummaryMore.Text = App.LocalizationService.Get("LinksMore", links.Length - MaxShownLinks);
        LinkSummaryMore.Visibility = links.Length > MaxShownLinks ? Visibility.Visible : Visibility.Collapsed;

        // The size does not change when the same summary is shown again, so the event alone is not enough.
        LinkSummary.UpdateLayout();
        MovePreset();
    }

    private void SetLinkNote(string[] links, int skipped, string fileNames)
    {
        string[] parts =
        [
            fileNames.Length > 0 ? App.LocalizationService.Get("LinksFromFile", fileNames) : string.Empty,
            skipped > 0 ? App.LocalizationService.Get("LinksSkipped", skipped) : string.Empty
        ];
        _linkNote = string.Join(" • ", parts.Where(part => part.Length > 0));
        _notedLinks = links;
    }

    private void StartSearch()
    {
        var url =
            LinkTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(url))
            return;

        LinkTextBox.Text = string.Empty;

        foreach (var singleUrl in LinkList.Split(url))
        {
            _ = App.DownloadController.SearchAsync(singleUrl);
        }
    }

    // The text box has one line and would drop everything after the first line break.
    private static string ToOneLine(string text) => string.Join(' ', LinkList.Split(text));

    private async void OnLinkPaste(object sender, TextControlPasteEventArgs e)
    {
        try
        {
            var package = Clipboard.GetContent();
            if (!package.Contains(StandardDataFormats.Text)) return;

            e.Handled = true;
            var text = await package.GetTextAsync();
            var before = LinkTextBox.Text[..LinkTextBox.SelectionStart];
            var after = LinkTextBox.Text[(LinkTextBox.SelectionStart + LinkTextBox.SelectionLength)..];
            var pasted = LinkList.Separate(before, ToOneLine(text), after);
            SetLinkNote(LinkList.Split(before + pasted + after), LinkList.CountRepeats($"{before} {after}", text), string.Empty);
            LinkTextBox.SelectedText = pasted;
            LinkTextBox.Select(LinkTextBox.SelectionStart + LinkTextBox.SelectionLength, 0);
            UpdateLinkSummary();
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Error pasting text: " + ex.Message);
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems) && !e.DataView.Contains(StandardDataFormats.Text)) return;

        e.AcceptedOperation = DataPackageOperation.Copy;
        e.DragUIOverride.Caption = App.LocalizationService.Get("DropLinks");
        DropOverlay.Visibility = Visibility.Visible;
    }

    private void OnDragLeave(object sender, DragEventArgs e) => DropOverlay.Visibility = Visibility.Collapsed;

    private async void OnDrop(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
        var deferral = e.GetDeferral();
        try
        {
            var text = new StringBuilder();
            var fileNames = new List<string>();
            if (e.DataView.Contains(StandardDataFormats.StorageItems))
            {
                foreach (var file in (await e.DataView.GetStorageItemsAsync()).OfType<StorageFile>())
                {
                    // A list of links is small. Other files, such as a video, are not read.
                    if (file.FileType.Equals(".txt", StringComparison.OrdinalIgnoreCase) && new FileInfo(file.Path).Length < 1_000_000)
                    {
                        text.AppendLine(await File.ReadAllTextAsync(file.Path));
                        fileNames.Add(file.Name);
                    }
                }
            }
            else
            {
                text.Append(await e.DataView.GetTextAsync());
            }

            AddLinks(text.ToString(), string.Join(", ", fileNames));
        }
        catch (Exception ex)
        {
            LogService.Add($"Error reading the dropped links: {ex.Message}", LogTag.Error);
        }
        finally
        {
            deferral.Complete();
        }
    }

    /// <summary>Puts the links into the text box, or starts them if the user chose that for pasted links.</summary>
    private void AddLinks(string text, string fileNames)
    {
        var links = LinkList.Parse(text);
        if (links.Length == 0)
        {
            App.InfoBarService.Show(new InfoBarMessage
            {
                Title = App.LocalizationService.Get("DropNoLinks"),
                Message = App.LocalizationService.Get("DropNoLinksMsg"),
                Severity = InfoBarSeverity.Warning
            });
            return;
        }

        var old = LinkList.Split(LinkTextBox.Text);
        var all = old.Union(links).ToArray();
        // The file name would be wrong for links that were there before.
        SetLinkNote(all, LinkList.CountRepeats(LinkTextBox.Text, text), old.Length == 0 ? fileNames : string.Empty);
        LinkTextBox.Text = string.Join(' ', all);
        UpdateLinkSummary();
        LinkTextBox.Focus(FocusState.Programmatic);
        if (SettingsService.DownloadAfterPaste) StartSearch();
    }

    private async Task PasteAndSearchAsync()
    {
        try
        {
            var package = Clipboard.GetContent();

            if (!package.Contains(StandardDataFormats.Text))
                return;

            var text = await package.GetTextAsync();

            SetLinkNote(LinkList.Split(text), LinkList.CountRepeats(string.Empty, text), string.Empty);
            LinkTextBox.Text = ToOneLine(text);
            UpdateLinkSummary();

            if (SettingsService.DownloadAfterPaste) StartSearch();
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                "Error pasting text: " + ex.Message);
        }
    }

    private void UpdateTextDependingOnLink(string link)
    {
        string[] sites = ["youtube", "tiktok", "instagram"];
        ShowSite(sites.FirstOrDefault(site => link.Contains(site, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>Wipes the colors of the site over the app name from left to right, and back when there is no site.</summary>
    private void ShowSite(string? site)
    {
        if (site == _site) return;

        var oldSite = _site;
        _site = site;
        var width = (float)YTDLPText.ActualWidth;
        var animate = _animationsEnabled && width > 0;

        // The text that is there now becomes the lower one, and the new colors come in over it.
        if (site != null)
        {
            if (oldSite != null) YTDLPText.Foreground = Util.Main.GetAppGradient(oldSite);
            SiteText.Foreground = Util.Main.GetAppGradient(site);
            SiteText.Visibility = Visibility.Visible;
            if (animate)
            {
                _nameClip.LeftInset = -TextOverhang;
                _siteClip.RightInset = width;
            }
        }
        // Goes back to the color of the style.
        else YTDLPText.ClearValue(TextBlock.ForegroundProperty);

        // Both texts are cut at the same place, so the lower color does not show at the edges of the letters.
        AnimateInset(_nameClip, nameof(InsetClip.LeftInset), site != null ? width + TextOverhang : -TextOverhang, animate, WipeTime);
        AnimateInset(_siteClip, nameof(InsetClip.RightInset), site != null ? -TextOverhang : width + TextOverhang, animate, WipeTime);
    }

    private static void AnimateInset(InsetClip clip, string property, float value, bool animate, TimeSpan duration)
    {
        var compositor = clip.Compositor;
        var animation = compositor.CreateScalarKeyFrameAnimation();
        animation.InsertKeyFrame(1, value, compositor.CreateCubicBezierEasingFunction(EaseStart, EaseEnd));
        animation.Duration = animate ? duration : TimeSpan.FromMilliseconds(1);
        clip.StartAnimation(property, animation);
    }

    private static InsetClip AddClip(UIElement element)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var clip = visual.Compositor.CreateInsetClip();
        visual.Clip = clip;
        return clip;
    }

    private void SetUpAnimations()
    {
        _nameClip = AddClip(YTDLPText);
        _siteClip = AddClip(SiteText);
        _summaryClip = AddClip(LinkSummary);
        foreach (var clip in (InsetClip[])[_nameClip, _siteClip])
            clip.LeftInset = clip.RightInset = clip.TopInset = clip.BottomInset = -TextOverhang;

        if (!_animationsEnabled) return;

        ElementCompositionPreview.SetImplicitShowAnimation(LinkSummary, CreateFade(0, 1, SlideTime));
        ElementCompositionPreview.SetImplicitHideAnimation(LinkSummary, CreateFade(1, 0, SlideTime / 2));
    }

    private ScalarKeyFrameAnimation CreateFade(float from, float to, TimeSpan duration)
    {
        var fade = _summaryClip.Compositor.CreateScalarKeyFrameAnimation();
        fade.Target = nameof(Microsoft.UI.Composition.Visual.Opacity);
        fade.InsertKeyFrame(0, from);
        fade.InsertKeyFrame(1, to);
        fade.Duration = duration;
        return fade;
    }

    private void OnLinkSummaryAreaSizeChanged(object sender, SizeChangedEventArgs e) => LinkSummary.Width = e.NewSize.Width;

    private void OnLinkSummarySizeChanged(object sender, SizeChangedEventArgs e) => MovePreset();

    /// <summary>Makes room for the summary. Nothing else on the page moves.</summary>
    private void MovePreset()
    {
        var height = LinkSummary.Visibility == Visibility.Visible ? (float)LinkSummary.ActualHeight : 0;
        if (height == _summaryHeight) return;

        var from = (float)PresetTransform.Y;
        var to = height > 0 ? height + SummaryGap : 0;

        var slide = new DoubleAnimationUsingKeyFrames();
        slide.KeyFrames.Add(new SplineDoubleKeyFrame
        {
            KeyTime = _animationsEnabled ? SlideTime : TimeSpan.Zero,
            Value = to,
            KeySpline = new KeySpline { ControlPoint1 = new Point(EaseStart.X, EaseStart.Y), ControlPoint2 = new Point(EaseEnd.X, EaseEnd.Y) }
        });
        Storyboard.SetTarget(slide, PresetTransform);
        Storyboard.SetTargetProperty(slide, "Y");
        var storyboard = new Storyboard();
        storyboard.Children.Add(slide);
        storyboard.Begin();

        // The summary is cut above the preset with the same speed, so that they never overlap.
        var bottom = (height > 0 ? height : _summaryHeight) + SummaryGap;
        _summaryClip.BottomInset = bottom - from;
        AnimateInset(_summaryClip, nameof(InsetClip.BottomInset), bottom - to, _animationsEnabled, SlideTime);

        _summaryHeight = height;
    }

    private void TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            if (textBox.Name == "LinkTextBox")
            {
                SetText(textBox.Text);
                UpdateTextDependingOnLink(textBox.Text);
                UpdateLinkSummary();

                if (Text.Length == 0)
                    DownloadButton.IsEnabled = false;
                else
                    DownloadButton.IsEnabled = true;
            }
        }
    }

    private void SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox combo || !_initialized) return;

        if (combo.Name == "PresetComboBox")
        {
            var selection = (Setting)e.AddedItems[0];
            var preset = SettingsService.Presets.FirstOrDefault(p => p.Value.Equals(selection.Value));
            if (preset == null)
            {
                Debug.WriteLine("There is no preset like that");
                return;
            }
            SettingsService.SelectedPreset = preset;
        }
    }

    private void ElementLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            if (textBox.Name == "LinkTextBox")
            {
                textBox.Focus(FocusState.Programmatic);
            }
        }
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            if (textBox.Name == "LinkTextBox" && e.Key == VirtualKey.Enter && DownloadButton.IsEnabled)
            {
                e.Handled = true;
                OnClick(DownloadButton, new RoutedEventArgs());
            }
        }
    }
    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);

        App.DownloadController.RequestsChanged -= OnRequestsChanged;
        App.DownloadController.SearchStarted -= OnSearchStarted;
        App.DownloadController.SearchFinished -= OnSearchFinished;
        App.DownloadController.SearchCanceled -= OnSearchCanceled;
        App.DownloadController.SearchFailed -= OnSearchFailed;
    }
}
