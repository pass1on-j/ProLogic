using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Data;
using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.WindowsPresentation;

namespace KursoviyProjectHirich
{
    public partial class MainWindow : Window
    {
        private static readonly Brush AuthFieldBackground = Brushes.White;
        private static readonly Brush AuthFieldForeground = (Brush)new BrushConverter().ConvertFrom("#0F172A")!;
        private static readonly Brush NormalBorderBrush = (Brush)new BrushConverter().ConvertFrom("#CBD5E1")!;
        private static readonly Brush ErrorBorderBrush = (Brush)new BrushConverter().ConvertFrom("#EF4444")!;

        private static readonly string[] AllowedEmailDomains =
        {
            "gmail.com",
            "ukr.net",
            "i.ua",
            "outlook.com",
            "hotmail.com",
            "yahoo.com",
            "icloud.com",
            "proton.me",
            "protonmail.com"
        };

        private GMapMarker? _markerA;
        private GMapMarker? _markerB;
        private PointLatLng? _pointA;
        private PointLatLng? _pointB;
        private double _currentDistanceKm = 0;
        private System.Windows.Point _rightClickStart;
        private bool _isRightDragging;
        private ICollectionView? _ordersView;
        private bool _ordersSortDescending = true;
        private bool _isLoadingOrdersFilters = false;

        public MainWindow()
        {
            InitializeComponent();
            InitOrderHourPicker();
        }
        private sealed record DriverFilterOption(int Id, string DisplayInfo);


        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string email = LoginTextBox.Text.Trim().ToLowerInvariant();
            string pass = PasswordBox.Password.Trim();

            ResetAuthFieldStyles();

            bool isValid = true;

            if (email.Length < 5)
            {
                SetFieldState(LoginTextBox, false, "Це поле введено невірно!");
                isValid = false;
            }

            if (pass.Length < 5)
            {
                SetPasswordState(PasswordBox, false, "Це поле введено невірно!");
                isValid = false;
            }

            if (!isValid)
                return;

            User? authUser;
            using (var context = new DataContext())
            {
                authUser = context.Users.FirstOrDefault(u => u.Email.ToLower() == email && u.Password == pass);
            }

            if (authUser != null)
            {
                UserSession.CurrentUserId = authUser.Id;
                CustomDialog.ShowSuccess("Все добре!", "Успіх");
                UnlockMainWindow();
            }
            else
            {
                CustomDialog.ShowError("Не авторизовано. Щось ви ввели не так!", "Помилка");
            }
        }

        private void SwitchToRegister_Click(object sender, RoutedEventArgs e)
        {
            ResetAuthFieldStyles();
            LoginPanel.Visibility = Visibility.Collapsed;
            RegisterPanel.Visibility = Visibility.Visible;
        }

        private void SwitchToLogin_Click(object sender, RoutedEventArgs e)
        {
            ResetAuthFieldStyles();
            RegConfirmPasswordBox.Clear();
            RegisterPanel.Visibility = Visibility.Collapsed;
            LoginPanel.Visibility = Visibility.Visible;
        }

        private void ResetAuthFieldStyles()
        {
            SetFieldState(LoginTextBox, true, "");
            SetPasswordState(PasswordBox, true, "");

            SetFieldState(RegNameTextBox, true, "");
            SetFieldState(RegEmailTextBox, true, "");
            SetPasswordState(RegPasswordBox, true, "");
            SetPasswordState(RegConfirmPasswordBox, true, "");
        }

        private static void SetFieldState(TextBox box, bool isValid, string tooltip)
        {
            box.Background = AuthFieldBackground;
            box.Foreground = AuthFieldForeground;
            box.BorderBrush = isValid ? NormalBorderBrush : ErrorBorderBrush;
            box.ToolTip = tooltip;
        }

        private static void SetPasswordState(PasswordBox box, bool isValid, string tooltip)
        {
            box.Background = AuthFieldBackground;
            box.Foreground = AuthFieldForeground;
            box.BorderBrush = isValid ? NormalBorderBrush : ErrorBorderBrush;
            box.ToolTip = tooltip;
        }

        private void RegisterSubmitButton_Click(object sender, RoutedEventArgs e)
        {
            ResetAuthFieldStyles();

            string name = RegNameTextBox.Text.Trim();
            string email = RegEmailTextBox.Text.Trim().ToLowerInvariant();
            string pass = RegPasswordBox.Password.Trim();
            string confirmPass = RegConfirmPasswordBox.Password.Trim();

            bool isValid = true;

            if (name.Length < 2)
            {
                SetFieldState(RegNameTextBox, false, "Мінімум 2 символи.");
                isValid = false;
            }

            if (!IsValidPopularEmail(email, out string emailError))
            {
                SetFieldState(RegEmailTextBox, false, emailError);
                isValid = false;
            }

            if (pass.Length < 5)
            {
                SetPasswordState(RegPasswordBox, false, "Мінімум 5 символів.");
                isValid = false;
            }

            if (pass != confirmPass)
            {
                SetPasswordState(RegConfirmPasswordBox, false, "Паролі не співпадають!");
                isValid = false;
            }

            if (!isValid)
            {
                CustomDialog.ShowWarning("Перевірте підсвічені поля реєстрації.", "Увага");
                return;
            }

            try
            {
                using (var context = new DataContext())
                {
                    if (context.Users.Any(u => u.Email == email))
                    {
                        SetFieldState(RegEmailTextBox, false, "Користувач з таким email вже існує!");
                        CustomDialog.ShowError("Користувач з таким email вже існує!", "Помилка");
                        return;
                    }

                    var newUser = new User
                    {
                        Name = name,
                        Email = email,
                        Password = pass
                    };

                    context.Users.Add(newUser);
                    context.SaveChanges();
                }

                CustomDialog.ShowSuccess("Акаунт успішно створено! Тепер увійдіть у систему.", "Успіх");

                RegNameTextBox.Clear();
                RegEmailTextBox.Clear();
                RegPasswordBox.Clear();
                RegConfirmPasswordBox.Clear();

                LoginTextBox.Text = email;
                PasswordBox.Clear();

                RegisterPanel.Visibility = Visibility.Collapsed;
                LoginPanel.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                CustomDialog.ShowError($"Помилка реєстрації: {ex.Message}", "Помилка");
            }
        }

        private static bool IsValidPopularEmail(string email, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            {
                errorMessage = "Введіть коректний email.";
                return false;
            }

            try
            {
                var addr = new MailAddress(email);
                if (!string.Equals(addr.Address, email, StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage = "Email містить некоректні символи.";
                    return false;
                }
            }
            catch
            {
                errorMessage = "Некоректний формат email.";
                return false;
            }

            string domain = email.Split('@')[1].ToLowerInvariant();
            if (!AllowedEmailDomains.Contains(domain))
            {
                errorMessage = "Використовуйте популярну пошту: gmail.com, ukr.net, i.ua, outlook.com, icloud.com, yahoo.com, proton.me.";
                return false;
            }

            return true;
        }

        private void NavButton_Click(object sender, RoutedEventArgs e)
        {
            if (PanelHome == null) return;

            PanelHome.Visibility = Visibility.Collapsed;
            PanelOrders.Visibility = Visibility.Collapsed;
            PanelCreateOrder.Visibility = Visibility.Collapsed;
            PanelReportBug.Visibility = Visibility.Collapsed;
            PanelSettings.Visibility = Visibility.Collapsed;

            if (sender == BtnHome)
            {
                PanelHome.Visibility = Visibility.Visible;
            }
            else if (sender == BtnOrders)
            {
                PanelOrders.Visibility = Visibility.Visible;
                LoadOrders();
            }
            else if (sender == BtnCreateOrder)
            {
                PanelCreateOrder.Visibility = Visibility.Visible;
                LoadDrivers();
                UpdateOrderPageInfo();
            }
            else if (sender == BtnReportBug)
            {
                PanelReportBug.Visibility = Visibility.Visible;
            }
            else if (sender == BtnSettings)
            {
                PanelSettings.Visibility = Visibility.Visible;
                LoadSettingsData();
            }
        }

        private void LoadSettingsData()
        {
            try
            {
                using (var context = new DataContext())
                {
                    var user = context.Users.FirstOrDefault(u => u.Id == UserSession.CurrentUserId);
                    if (user != null)
                    {
                        TxtBoxSettingsName.Text = user.Name;
                        TxtBoxSettingsEmail.Text = user.Email;
                    }
                }
            }
            catch (Exception ex)
            {
                CustomDialog.ShowError($"Помилка завантаження налаштувань: {ex.Message}", "Помилка");
            }
        }

        private void BtnSaveSettings_Click(object sender, RoutedEventArgs e)
        {
            string currentPass = PwdBoxCurrent.Password;
            string newPass = PwdBoxNew.Password;

            if (string.IsNullOrEmpty(currentPass) || string.IsNullOrEmpty(newPass))
            {
                CustomDialog.ShowWarning("Будь ласка, заповніть поля поточного та нового пароля.", "Увага");
                return;
            }

            try
            {
                using (var context = new DataContext())
                {
                    var user = context.Users.FirstOrDefault(u => u.Id == UserSession.CurrentUserId);
                    if (user != null)
                    {
                        if (user.Password == currentPass)
                        {
                            user.Password = newPass;
                            context.SaveChanges();
                            CustomDialog.ShowSuccess("Пароль успішно оновлено!", "Успіх");
                            PwdBoxCurrent.Clear();
                            PwdBoxNew.Clear();
                        }
                        else
                        {
                            CustomDialog.ShowError("Поточний пароль введено невірно!", "Помилка");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                CustomDialog.ShowError($"Помилка при збереженні пароля: {ex.Message}", "Помилка");
            }
        }

        private void BtnGoToReportFromSettings_Click(object sender, RoutedEventArgs e)
        {
            BtnReportBug.IsChecked = true;
            NavButton_Click(BtnReportBug, e);
        }

        private void BtnGoToCreateOrder_Click(object sender, RoutedEventArgs e)
        {
            BtnCreateOrder.IsChecked = true;
            NavButton_Click(BtnCreateOrder, e);
        }

        private void LoadDrivers()
        {
            try
            {
                var drivers = GetDriversFromDb();
                CmbDrivers.ItemsSource = drivers;

                if (drivers.Count > 0 && CmbDrivers.SelectedIndex == -1)
                {
                    CmbDrivers.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                CustomDialog.ShowError($"Помилка завантаження водіїв з бази: {ex.Message}", "Помилка");
            }
        }

        private void LoadOrders()
        {
            try
            {
                _isLoadingOrdersFilters = true;

                List<Order> orders = GetOrdersFromDb();
                LstOrders.ItemsSource = orders;

                int? previousDriverId = (CmbOrderDriverFilter.SelectedItem as DriverFilterOption)?.Id;
                List<DriverFilterOption> driverOptions = GetDriversFromDb()
                    .Select(d => new DriverFilterOption(d.Id, d.DisplayInfo))
                    .ToList();
                driverOptions.Insert(0, new DriverFilterOption(-1, "Усі водії"));

                CmbOrderDriverFilter.ItemsSource = driverOptions;
                if (previousDriverId.HasValue)
                {
                    var match = driverOptions.FirstOrDefault(d => d.Id == previousDriverId.Value);
                    CmbOrderDriverFilter.SelectedItem = match ?? driverOptions[0];
                }
                else
                {
                    CmbOrderDriverFilter.SelectedIndex = 0;
                }

                _ordersView = CollectionViewSource.GetDefaultView(LstOrders.ItemsSource);
                _ordersView.Filter = FilterOrders;

                ApplyOrdersSort();
            }
            catch (Exception ex)
            {
                CustomDialog.ShowError($"Помилка завантаження замовлень: {ex.Message}", "Помилка");
            }
            finally
            {
                _isLoadingOrdersFilters = false;
            }
        }

        private bool FilterOrders(object item)
        {
            if (item is not Order order)
                return false;

            string query = TxtOrderSearch?.Text?.Trim() ?? string.Empty;
            bool matchesText = string.IsNullOrEmpty(query)
                || (order.PointA?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)
                || (order.PointB?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)
                || (order.CargoType?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)
                || (order.Status?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)
                || (order.Driver?.DisplayInfo?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false);

            int selectedDriverId = (CmbOrderDriverFilter?.SelectedItem as DriverFilterOption)?.Id ?? -1;
            bool matchesDriver = selectedDriverId <= 0 || order.DriverId == selectedDriverId;

            return matchesText && matchesDriver;
        }

        private void ApplyOrdersSort()
        {
            if (_ordersView == null)
                return;

            string sortBy = (CmbOrderSortBy?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Дата";
            ListSortDirection direction = _ordersSortDescending
                ? ListSortDirection.Descending
                : ListSortDirection.Ascending;

            string propertyPath = sortBy switch
            {
                "Ціна" => nameof(Order.TotalPrice),
                "Кілометраж" => nameof(Order.DistanceKm),
                "Водій" => "Driver.DisplayInfo",
                _ => nameof(Order.DeliveryDate)
            };

            _ordersView.SortDescriptions.Clear();
            _ordersView.SortDescriptions.Add(new SortDescription(propertyPath, direction));
            _ordersView.Refresh();
        }

        private void OrderFilter_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoadingOrdersFilters || _ordersView == null)
                return;

            _ordersView.Refresh();
        }

        private void OrderSort_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoadingOrdersFilters || _ordersView == null)
                return;

            ApplyOrdersSort();
        }

        private void BtnOrderSortDirection_Click(object sender, RoutedEventArgs e)
        {
            _ordersSortDescending = !_ordersSortDescending;
            BtnOrderSortDirection.Content = _ordersSortDescending ? "↓" : "↑";
            ApplyOrdersSort();
        }

        private void BtnResetOrderFilters_Click(object sender, RoutedEventArgs e)
        {
            _isLoadingOrdersFilters = true;
            try
            {
                TxtOrderSearch.Clear();
                if (CmbOrderDriverFilter.Items.Count > 0)
                    CmbOrderDriverFilter.SelectedIndex = 0;

                CmbOrderSortBy.SelectedIndex = 0;
                _ordersSortDescending = true;
                BtnOrderSortDirection.Content = "↓";
            }
            finally
            {
                _isLoadingOrdersFilters = false;
            }

            ApplyOrdersSort();
        }

        private void UpdateOrderPageInfo()
        {
            DpOrderDate.DisplayDateStart = DateTime.Today;

            if (DpOrderDate.SelectedDate == null)
            {
                DpOrderDate.SelectedDate = DateTime.Today.AddDays(1);
            }

            LblOrderFrom.Text = TxtPointA.Text;
            LblOrderTo.Text = TxtPointB.Text;

            if (_currentDistanceKm <= 0 && _pointA.HasValue && _pointB.HasValue)
            {
                _currentDistanceKm = GetDistanceInKm(_pointA.Value, _pointB.Value);
            }

            LblDistance.Text = _currentDistanceKm > 0
                ? $"{_currentDistanceKm:F1} км"
                : "0 км";

            RecalculateOrderDetails();

        }

        private void InitOrderHourPicker()
        {
            if (CmbOrderHour.Items.Count == 0)
            {
                for (int h = 0; h < 24; h++)
                    CmbOrderHour.Items.Add(h.ToString("00"));

                CmbOrderHour.SelectedItem = "09";
            }
        }

        private void CmbDrivers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RecalculateOrderDetails();
        }

        private void RecalculateOrderDetails()
        {
            if (CmbDrivers.SelectedItem is Driver selectedDriver && _currentDistanceKm > 0)
            {
                var (totalPrice, hours, minutes) = CalculateOrderDetails(_currentDistanceKm, selectedDriver);
                LblTotalPrice.Text = $"{totalPrice:N0} грн";
                LblEstimatedTime.Text = $"{hours} год {minutes} хв";
            }
            else
            {
                LblTotalPrice.Text = "0 грн";
                LblEstimatedTime.Text = "0 год 0 хв";
            }
        }

        private void CargoParam_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtCargoWeight == null || TxtCargoVolume == null || LblWeightError == null || LblVolumeError == null || BtnConfirmOrder == null)
                return;

            var (weightExceeded, volumeExceeded) = ValidateCargoParams(TxtCargoWeight.Text, TxtCargoVolume.Text);

            LblWeightError.Visibility = weightExceeded ? Visibility.Visible : Visibility.Collapsed;
            TxtCargoWeight.BorderBrush = weightExceeded ? Brushes.Red : NormalBorderBrush;

            LblVolumeError.Visibility = volumeExceeded ? Visibility.Visible : Visibility.Collapsed;
            TxtCargoVolume.BorderBrush = volumeExceeded ? Brushes.Red : NormalBorderBrush;

            BtnConfirmOrder.IsEnabled = !weightExceeded && !volumeExceeded;
        }

        private void BtnConfirmOrder_Click(object sender, RoutedEventArgs e)
        {
            if (CmbDrivers.SelectedItem == null)
            {
                CustomDialog.ShowWarning("Будь ласка, оберіть водія!", "Увага");
                return;
            }

            double.TryParse(TxtCargoWeight.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double weight);
            double.TryParse(TxtCargoVolume.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double volume);

            var (weightExceeded, volumeExceeded) = ValidateCargoParams(TxtCargoWeight.Text, TxtCargoVolume.Text);
            if (weightExceeded || volumeExceeded)
            {
                CustomDialog.ShowError("Не вдалося створити замовлення! Параметри вантажу перевищують допустимі норми (макс. 20 тонн та 85 м³).", "Помилка створення");
                return;
            }

            try
            {
                var selectedDriver = (Driver)CmbDrivers.SelectedItem;
                var selectedCargoItem = (ComboBoxItem)CmbCargoType.SelectedItem;

                double distanceKm = Math.Round(_currentDistanceKm, 1);
                double totalPrice = Math.Round(distanceKm * selectedDriver.PricePerKm, 2);

                DateTime baseDate = DpOrderDate.SelectedDate ?? DateTime.Today.AddDays(1);
                int hour = int.TryParse(CmbOrderHour.SelectedItem?.ToString(), out int h)
                    ? Math.Clamp(h, 0, 23)
                    : 0;
                DateTime deliveryDate = new DateTime(baseDate.Year, baseDate.Month, baseDate.Day, hour, 0, 0);

                var now = DateTime.Now;
                DateTime createdAt = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);

                var newOrder = new Order
                {
                    UserId = UserSession.CurrentUserId,
                    DriverId = selectedDriver.Id,
                    PointA = TxtPointA.Text.Trim(),
                    PointB = TxtPointB.Text.Trim(),
                    CargoType = selectedCargoItem != null ? selectedCargoItem.Content.ToString()! : "Звичайний вантаж",
                    WeightTons = Math.Round(weight, 2),
                    VolumeM3 = Math.Round(volume, 2),
                    DistanceKm = distanceKm,
                    TotalPrice = totalPrice,
                    DeliveryDate = deliveryDate,
                    CreatedAt = createdAt,
                    Status = "Нове замовлення"
                };

                SaveOrderToDb(newOrder);

                CustomDialog.ShowSuccess("Замовлення успішно створено та збережено в базі даних!", "Успіх");

                BtnOrders.IsChecked = true;
                NavButton_Click(BtnOrders, e);
            }
            catch (Exception ex)
            {
                CustomDialog.ShowError($"Помилка при збереженні замовлення в БД: {ex.Message}", "Помилка");
            }
        }

        private void BtnSendBugReport_Click(object sender, RoutedEventArgs e)
        {
            string subject = TxtBugSubject.Text.Trim();
            string description = TxtBugDescription.Text.Trim();
            string category = ((ComboBoxItem)CmbBugCategory.SelectedItem)?.Content?.ToString() ?? "Загальне";
            string priority = ((ComboBoxItem)CmbBugPriority.SelectedItem)?.Content?.ToString() ?? "Звичайний";

            if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(description))
            {
                CustomDialog.ShowWarning("Будь ласка, заповніть тему та опис проблеми!", "Увага");
                return;
            }

            try
            {
                SaveBugReportToFile(category, priority, subject, description);

                CustomDialog.ShowSuccess("Дякуємо! Ваш репорт успішно надіслано адміністратору.", "Успіх");

                TxtBugSubject.Clear();
                TxtBugDescription.Clear();
            }
            catch (Exception ex)
            {
                CustomDialog.ShowError($"Помилка при збереженні репорту: {ex.Message}", "Помилка");
            }
        }

        private void MainMap_Loaded(object sender, RoutedEventArgs e)
        {
#pragma warning disable SYSLIB0014
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13;
#pragma warning restore SYSLIB0014

            GMapProvider.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) CargoApp/1.0";
            GMapProvider.Language = LanguageType.Ukrainian;

            MainMap.MapProvider = GMapProviders.GoogleMap;
            GMaps.Instance.Mode = AccessMode.ServerOnly;

            MainMap.Position = new PointLatLng(50.4501, 30.5234);
            MainMap.MinZoom = 3;
            MainMap.MaxZoom = 18;
            MainMap.Zoom = 6;

            MainMap.ShowCenter = false;
            MainMap.MouseWheelZoomType = MouseWheelZoomType.MousePositionWithoutCenter;
            MainMap.CanDragMap = true;
            MainMap.DragButton = System.Windows.Input.MouseButton.Left;

            MainMap.MouseRightButtonDown += MainMap_MouseRightButtonDown;
            MainMap.MouseMove += MainMap_MouseMove;
            MainMap.MouseRightButtonUp += MainMap_MouseRightButtonUp;
        }

        private void MainMap_MouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _rightClickStart = e.GetPosition(MainMap);
            _isRightDragging = false;
        }

        private void MainMap_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (e.RightButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                var current = e.GetPosition(MainMap);
                if (Math.Abs(current.X - _rightClickStart.X) > 5 || Math.Abs(current.Y - _rightClickStart.Y) > 5)
                {
                    _isRightDragging = true;
                }
            }
        }

        private void MainMap_MouseRightButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_isRightDragging)
                return;

            var point = e.GetPosition(MainMap);
            PointLatLng latLng = MainMap.FromLocalToLatLng((int)point.X, (int)point.Y);

            string locationName = GetAddressFromCoordinates(latLng.Lat, latLng.Lng);

            if (_pointA == null)
            {
                _pointA = latLng;
                TxtPointA.Text = locationName;
                SetMarkerA(_pointA.Value, locationName);
            }
            else if (_pointB == null)
            {
                _pointB = latLng;
                TxtPointB.Text = locationName;
                SetMarkerB(_pointB.Value, locationName);
            }
        }

        private void BtnBuildRoute_Click(object sender, RoutedEventArgs e)
        {
            BtnGoToCreateOrder.IsEnabled = false;

            string inputA = TxtPointA.Text.Trim();
            string inputB = TxtPointB.Text.Trim();

            if (string.IsNullOrEmpty(inputA) || string.IsNullOrEmpty(inputB))
            {
                CustomDialog.ShowWarning("Заповніть обидва пункти (А та Б)!", "Увага");
                return;
            }

            PointLatLng? pointA = GetPointFromInput(inputA);
            PointLatLng? pointB = GetPointFromInput(inputB);

            if (pointA == null)
            {
                CustomDialog.ShowError($"Не знайдено пункт А: {inputA}", "Помилка");
                return;
            }

            if (pointB == null)
            {
                CustomDialog.ShowError($"Не знайдено пункт Б: {inputB}", "Помилка");
                return;
            }

            _pointA = pointA;
            _pointB = pointB;

            MainMap.Markers.Clear();
            _markerA = null;
            _markerB = null;

            SetMarkerA(_pointA.Value, inputA);
            SetMarkerB(_pointB.Value, inputB);

            MapRoute route = OpenStreetMapProvider.Instance.GetRoute(_pointA.Value, _pointB.Value, false, false, (int)MainMap.Zoom);
            if (route != null && route.Points != null && route.Points.Count > 1)
            {
                _currentDistanceKm = route.Distance;

                GMapRoute groute = new GMapRoute(route.Points)
                {
                    Shape = new System.Windows.Shapes.Path
                    {
                        Stroke = Brushes.DeepSkyBlue,
                        StrokeThickness = 5
                    }
                };
                MainMap.Markers.Add(groute);
                BtnGoToCreateOrder.IsEnabled = true;
            }
            else
            {
                _currentDistanceKm = GetDistanceInKm(_pointA.Value, _pointB.Value);
                CustomDialog.ShowWarning($"Не вдалося побудувати маршрут по дорогах (точок: {route?.Points?.Count ?? 0}, дистанція: {route?.Distance ?? 0:F1}). Використано пряму відстань.", "Увага");
                BtnGoToCreateOrder.IsEnabled = true;
            }

            MainMap.Position = _pointA.Value;
            MainMap.Zoom = 7;
        }

        private void BtnClearRoute_Click(object sender, RoutedEventArgs e)
        {
            TxtPointA.Clear();
            TxtPointB.Clear();

            _pointA = null;
            _pointB = null;
            _markerA = null;
            _markerB = null;

            MainMap.Markers.Clear();
            _currentDistanceKm = 0;
            BtnGoToCreateOrder.IsEnabled = false;
        }

        private void UnlockMainWindow()
        {
            var duration = TimeSpan.FromMilliseconds(350);

            var blurAnim = new DoubleAnimation(0, duration)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            MainBlurEffect.BeginAnimation(System.Windows.Media.Effects.BlurEffect.RadiusProperty, blurAnim);

            var fadeAnim = new DoubleAnimation(0, duration)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            fadeAnim.Completed += (s, e) =>
            {
                AuthOverlay.Visibility = Visibility.Collapsed;
                MainContentGrid.IsEnabled = true;
                MainContentGrid.Effect = null;
            };
            AuthOverlay.BeginAnimation(OpacityProperty, fadeAnim);
        }

        private void SetMarkerA(PointLatLng point, string title)
        {
            const double size = 16;
            _markerA = new GMapMarker(point)
            {
                Offset = new System.Windows.Point(-size / 2, -size / 2),
                ZIndex = 100,
                Shape = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = Brushes.Green,
                    Stroke = Brushes.White,
                    StrokeThickness = 3,
                    ToolTip = "Пункт А: " + title
                }
            };
            MainMap.Markers.Add(_markerA);
        }

        private void SetMarkerB(PointLatLng point, string title)
        {
            const double size = 16;
            _markerB = new GMapMarker(point)
            {
                Offset = new System.Windows.Point(-size / 2, -size / 2),
                ZIndex = 100,
                Shape = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = Brushes.Red,
                    Stroke = Brushes.White,
                    StrokeThickness = 3,
                    ToolTip = "Пункт Б: " + title
                }
            };
            MainMap.Markers.Add(_markerB);
        }
    }
}