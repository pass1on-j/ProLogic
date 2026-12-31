using System.Windows;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;

namespace KursoviyProjectHirich
{
    public enum DialogKind
    {
        Info,
        Success,
        Warning,
        Error,
        Confirm
    }

    public partial class CustomDialog : Window
    {
        public bool Result { get; private set; }

        public CustomDialog(string message, string title, DialogKind kind)
        {
            InitializeComponent();


            if (Application.Current?.MainWindow != null && Application.Current.MainWindow != this && Application.Current.MainWindow.IsLoaded)
            {
                Owner = Application.Current.MainWindow;
            }

            TxtTitle.Text = title;
            TxtMessage.Text = message;

            ApplyKind(kind);
        }

        private void Border_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                DragMove();
            }
        }

        private void ApplyKind(DialogKind kind)
        {
            switch (kind)
            {
                case DialogKind.Success:
                    IconGlyph.Kind = PackIconKind.CheckCircleOutline;
                    IconGlyph.Foreground = Brushes.MediumSeaGreen;
                    IconBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#052E16"));
                    break;

                case DialogKind.Warning:
                    IconGlyph.Kind = PackIconKind.AlertOutline;
                    IconGlyph.Foreground = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F59E0B"));
                    IconBadge.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#451A03"));
                    break;

                case DialogKind.Error:
                    IconGlyph.Kind = PackIconKind.CloseCircleOutline;
                    IconGlyph.Foreground = Brushes.Salmon;
                    IconBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#450A0A"));
                    break;

                case DialogKind.Confirm:
                    IconGlyph.Kind = PackIconKind.HelpCircleOutline;
                    IconGlyph.Foreground = Brushes.SkyBlue;
                    IconBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#082F49"));
                    BtnSecondary.Visibility = Visibility.Visible;
                    BtnPrimary.Content = "Так";
                    break;

                default:
                    IconGlyph.Kind = PackIconKind.InformationOutline;
                    IconGlyph.Foreground = Brushes.SkyBlue;
                    IconBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#082F49"));
                    break;
            }
        }

        private void BtnPrimary_Click(object sender, RoutedEventArgs e)
        {
            Result = true;
            DialogResult = true;
        }

        private void BtnSecondary_Click(object sender, RoutedEventArgs e)
        {
            Result = false;
            DialogResult = false;
        }

        public static void ShowInfo(string message, string title = "Інформація")
            => new CustomDialog(message, title, DialogKind.Info).ShowDialog();

        public static void ShowSuccess(string message, string title = "Успіх")
            => new CustomDialog(message, title, DialogKind.Success).ShowDialog();

        public static void ShowWarning(string message, string title = "Увага")
            => new CustomDialog(message, title, DialogKind.Warning).ShowDialog();

        public static void ShowError(string message, string title = "Помилка")
            => new CustomDialog(message, title, DialogKind.Error).ShowDialog();

        public static bool Confirm(string message, string title = "Підтвердження")
            => new CustomDialog(message, title, DialogKind.Confirm).ShowDialog() == true;
    }
}