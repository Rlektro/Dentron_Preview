using System.Drawing;
using System.Runtime.Intrinsics.Arm;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Dentron.Ui
{
    /// <summary>
    /// Control рисует шапку: иконку, текст заголовка, системные кнопки и их состояния 
    /// при наведении и нажатии.При клике кнопка вызывает команду окна.Свои элементы
    /// можно добавить в Header, CenterContent и TrailingContent. <Dp:TitleBar /> размещается в
    /// содержимом DentronWindow, например в верхней строке Grid.
    /// </summary>
    public class TitleBar : Control
    {
        /// <summary>
        /// Создание команд для привязки к кнопке 
        /// </summary>
        static TitleBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TitleBar),
            new FrameworkPropertyMetadata(typeof(TitleBar)));
        }
        public TitleBar()
        {
            AddWindowCommand(SystemCommands.MinimizeWindowCommand, SystemCommands.MinimizeWindow,
        w => w.ResizeMode != ResizeMode.NoResize && w.WindowState != WindowState.Minimized);

            AddWindowCommand(SystemCommands.MaximizeWindowCommand, SystemCommands.MaximizeWindow,
                w => CanResize(w) && w.WindowState == WindowState.Normal);

            AddWindowCommand(SystemCommands.RestoreWindowCommand, SystemCommands.RestoreWindow,
                w => w.WindowState switch
                {
                    WindowState.Minimized => w.ResizeMode != ResizeMode.NoResize,
                    WindowState.Maximized => CanResize(w),
                    _ => false
                });

            AddWindowCommand(SystemCommands.CloseWindowCommand, SystemCommands.CloseWindow,
                _ => true);
        }

        private static bool CanResize(Window window) =>
            window.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip;

        private void AddWindowCommand(
            RoutedCommand command, Action<Window> execute, Predicate<Window> canExecute)
        {
            CommandBindings.Add(new CommandBinding(command,
                (_, _) =>
                {
                    if (Window.GetWindow(this) is Window window && canExecute(window))
                        execute(window);
                },
                (_, e) =>
                {
                    e.CanExecute = Window.GetWindow(this) is Window window && canExecute(window);
                    e.Handled = true;
                }));
        }
        // Свойства
        // Высота кнопок
        public static readonly DependencyProperty CaptionButtonWidthProperty =
        DependencyProperty.Register(
        nameof(CaptionButtonWidth),
        typeof(double),
        typeof(TitleBar),
        new FrameworkPropertyMetadata(47d));

        public double CaptionButtonWidth
        {
            get => (double)GetValue(CaptionButtonWidthProperty);
            set => SetValue(CaptionButtonWidthProperty, value);
        }
        // Тайтл
        public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(TitleBar));

        public string? Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }
        #region Icon
        public static readonly DependencyProperty IconProperty =
        DependencyProperty.RegisterAttached(
        "Icon",
        typeof(object),
        typeof(TitleBar),
        new PropertyMetadata(null));

        public static object? GetIcon(DependencyObject element) =>
            element.GetValue(IconProperty);

        public static void SetIcon(DependencyObject element, object? value) =>
            element.SetValue(IconProperty, value);
        #endregion Icon
        #region Header
        public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.RegisterAttached(
        "Header",
        typeof(object),
        typeof(TitleBar),
        new PropertyMetadata(null));

        public static object? GetHeader(DependencyObject element) =>
            element.GetValue(HeaderProperty);

        public static void SetHeader(DependencyObject element, object? value) =>
            element.SetValue(HeaderProperty, value);
        #endregion Header
        #region CenterContent
        public static readonly DependencyProperty CenterContentProperty =
        DependencyProperty.RegisterAttached(
        "CenterContent",
        typeof(object),
        typeof(TitleBar),
        new PropertyMetadata(null));

        public static object? GetCenterContent(DependencyObject element) =>
            element.GetValue(CenterContentProperty);

        public static void SetCenterContent(DependencyObject element, object? value) =>
            element.SetValue(CenterContentProperty, value);
        #endregion CenterContent
        #region RightContent
        public static readonly DependencyProperty RightContentProperty =
        DependencyProperty.RegisterAttached(
        "RightContent",
        typeof(object),
        typeof(TitleBar),
        new PropertyMetadata(null));

        public static object? GetRightContent(DependencyObject element) =>
            element.GetValue(RightContentProperty);

        public static void SetRightContent(DependencyObject element, object? value) =>
            element.SetValue(RightContentProperty, value);
        #endregion RightContent
    }
}
