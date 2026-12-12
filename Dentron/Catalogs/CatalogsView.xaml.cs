using Dentron.Data.Catalogs;
using System.Windows;
using System.Windows.Controls;

namespace Dentron.Catalogs;

public partial class CatalogsView : UserControl
{
    public CatalogsView() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not CatalogsViewModel catalog)
            return;

        NameColumn.Header = catalog.NameLabel;
        DiscountColumn.Visibility = catalog.Kind == CatalogKind.Clients ? Visibility.Visible : Visibility.Collapsed;
        TagColumn.Visibility = catalog.IsWork ? Visibility.Visible : Visibility.Collapsed;
        PriceColumn.Visibility = TagColumn.Visibility;
    }
}
