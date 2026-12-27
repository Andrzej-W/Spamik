using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Spamik.Views;

/// <summary>
/// Displays the view of the current page. Views are kept, so returning to a page restores its filters, scroll position
/// and the rule that the user has not finished yet.
/// </summary>
internal sealed class PageHost : ContentControl
{
    public static readonly DependencyProperty PageProperty = DependencyProperty.Register(
        nameof(Page), typeof(object), typeof(PageHost), new PropertyMetadata(null, OnPageChanged));

    private readonly Dictionary<object, FrameworkElement> views = [];

    public object? Page
    {
        get => GetValue(PageProperty);
        set => SetValue(PageProperty, value);
    }

    /// <summary>
    /// The view is created after the binding has updated the property, because WPF hides errors raised during the update.
    /// </summary>
    private static void OnPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        d.Dispatcher.BeginInvoke(((PageHost)d).ShowPage, DispatcherPriority.DataBind);

    private void ShowPage()
    {
        if (Page is null)
        {
            Content = null;
            return;
        }

        if (!views.TryGetValue(Page, out var view))
        {
            var template = (DataTemplate)FindResource(new DataTemplateKey(Page.GetType()));
            view = (FrameworkElement)template.LoadContent();
            view.DataContext = Page;
            views[Page] = view;
        }

        Content = view;
    }
}
