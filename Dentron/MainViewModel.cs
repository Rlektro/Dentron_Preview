using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dentron.Navigation;
using Dentron.Workspace;

namespace Dentron
{
    internal partial class MainViewModel : ObservableObject
    {
        public MainViewModel(WorkspaceViewModel workspace)
        {
            Workspace = workspace;
        }

        public WorkspaceViewModel Workspace { get; }

        public bool IsDarkTheme => AppTheme.IsDark;

        [RelayCommand]
        private void ToggleTheme()
        {
            AppTheme.Toggle();
            OnPropertyChanged(nameof(IsDarkTheme));
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOrdersSelected))]
        [NotifyPropertyChangedFor(nameof(IsCatalogsSelected))]
        [NotifyPropertyChangedFor(nameof(IsWarehouseSelected))]
        [NotifyPropertyChangedFor(nameof(IsReportsSelected))]
        private MainSection selectedSection = MainSection.Orders;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOrdersSelected))]
        [NotifyPropertyChangedFor(nameof(IsCatalogsSelected))]
        [NotifyPropertyChangedFor(nameof(IsWarehouseSelected))]
        [NotifyPropertyChangedFor(nameof(IsReportsSelected))]
        private bool isSidebarVisible = true;

        public bool IsOrdersSelected =>
            IsSidebarVisible && SelectedSection == MainSection.Orders;

        public bool IsCatalogsSelected =>
            IsSidebarVisible && SelectedSection == MainSection.Catalogs;

        public bool IsWarehouseSelected =>
            IsSidebarVisible && SelectedSection == MainSection.Warehouse;

        public bool IsReportsSelected =>
            IsSidebarVisible && SelectedSection == MainSection.Reports;

        [RelayCommand]
        private void ToggleSidebar() => IsSidebarVisible = !IsSidebarVisible;

        [RelayCommand]
        private void ToggleSection(MainSection section)
        {
            if (SelectedSection == section)
            {
                IsSidebarVisible = !IsSidebarVisible;
                return;
            }

            SelectedSection = section;
            IsSidebarVisible = true;
        }
    }
}
