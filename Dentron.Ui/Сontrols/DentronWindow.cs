using System.Windows;
using System.Windows.Input;
using System.Windows.Shell;

namespace Dentron.Ui
{
    public class DentronWindow : Window
    {
        /// <summary>
        /// Window подключает WindowChrome и обрабатывает системные команды. Он отвечает за перетаскивание за шапку,
        /// изменение размера за края, сворачивание, разворачивание, восстановление и закрытие. В XAML заменяешь корневой
        /// <Window> на <Dp:DentronWindow>, а в .xaml.cs меняешь базовый класс на DentronWindow.
        /// </summary>
        static DentronWindow()
        {
            //подвязка наследуемого стиля 
            DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DentronWindow),
            new FrameworkPropertyMetadata(typeof(DentronWindow)));
        }
        public DentronWindow()
        {
            WindowChrome.SetWindowChrome(this, _chrome);
        }
        #region WindowChrome 
        private readonly WindowChrome _chrome = new()
        {
            CaptionHeight = 34,
            ResizeBorderThickness = new Thickness(6),
            GlassFrameThickness = new Thickness(1),
            NonClientFrameEdges = NonClientFrameEdges.Left
                    | NonClientFrameEdges.Right
                    | NonClientFrameEdges.Bottom

        };
        public double CaptionHeight
        {
            get => _chrome.CaptionHeight;
            set => _chrome.CaptionHeight = value;
        }
        public Thickness ResizeBorderThickness
        {
            get => _chrome.ResizeBorderThickness;
            set => _chrome.ResizeBorderThickness = value;
        }
        public Thickness GlassFrameThickness
        {
            get => _chrome.GlassFrameThickness;
            set => _chrome.GlassFrameThickness = value;
        }
        #endregion WindowChrome 

        public static readonly DependencyProperty CaptionButtonWidthProperty =
        TitleBar.CaptionButtonWidthProperty.AddOwner(typeof(DentronWindow));

        public double CaptionButtonWidth
        {
            get => (double)GetValue(CaptionButtonWidthProperty);
            set => SetValue(CaptionButtonWidthProperty, value);
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.Property == ResizeModeProperty || e.Property == WindowStateProperty)
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }
}

