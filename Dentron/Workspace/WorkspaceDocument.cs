using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dentron.Workspace
{
    internal partial class WorkspaceDocument : ObservableObject
    {
        public WorkspaceDocument(string key, string title, object content)
        {
            Key = key;
            Content = content;
            this.title = title;
        }
        public string Key { get; }

        public object Content { get; }

        [ObservableProperty]
        private string title;
    }
}
