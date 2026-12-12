using AvalonDock.Layout;
using Dentron.Orders;

namespace Dentron.Workspace;

public sealed class DocumentPlacement : ILayoutUpdateStrategy
{
    public bool BeforeInsertDocument(LayoutRoot layout, LayoutDocument document, ILayoutContainer destination)
    {
        if (document.Content is not WorkspaceDocument { Content: OrdersListViewModel { SourceKey: string key } })
            return false;

        var source = layout.Descendents().OfType<LayoutDocument>()
            .FirstOrDefault(d => d.Content is WorkspaceDocument item && item.Key == key);
        if (source?.Parent is not LayoutDocumentPane pane) return false;
        pane.Children.Insert(pane.Children.IndexOf(source) + 1, document);
        return true;
    }

    public bool BeforeInsertAnchorable(LayoutRoot layout, LayoutAnchorable item, ILayoutContainer destination) => false;
    public void AfterInsertAnchorable(LayoutRoot layout, LayoutAnchorable item) { }
    public void AfterInsertDocument(LayoutRoot layout, LayoutDocument document) { }
}
