using AvalonDock.Themes;
using System;

namespace Dentron.Workspace;

public partial class DentronDockTheme : Theme
{
    public override Uri GetResourceUri() =>
        new("/Dentron;component/Workspace/DentronDockTheme.xaml", UriKind.Relative);
}