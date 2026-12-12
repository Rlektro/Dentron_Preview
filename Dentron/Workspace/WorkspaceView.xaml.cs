using AvalonDock;
using System.Windows.Controls;

namespace Dentron.Workspace
{
    public partial class WorkspaceView : UserControl
    {
        public WorkspaceView()
        {
            InitializeComponent();
        }
        private void DockingManager_DocumentClosed(
            object? sender,
            DocumentClosedEventArgs e)
        {
            if (DataContext is WorkspaceViewModel workspace &&
                e.Document.Content is WorkspaceDocument document)
            {
                workspace.OnDocumentClosed(document);
            }
        }
    }
}