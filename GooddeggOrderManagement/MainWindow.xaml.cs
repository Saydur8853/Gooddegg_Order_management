using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using GooddeggOrderManagement.Models;
using GooddeggOrderManagement.Services;
using Microsoft.Win32;

namespace GooddeggOrderManagement;

public partial class MainWindow : Window
{
    private readonly AuthService _authService = new();
    private readonly OfficeContactService _officeContactService = new();
    private readonly StockService _stockService = new();
    private readonly ProductService _productService = new();
    private readonly ShopifyService _shopifyService = new();

    private readonly ObservableCollection<OfficeContact> _contacts = [];
    private readonly ObservableCollection<AppUser> _users = [];
    private readonly ObservableCollection<StockItem> _stockItems = [];
    private readonly ObservableCollection<ProductItem> _productItems = [];
    private readonly ObservableCollection<ShopifyOrderItem> _shopifyOrders = [];
    private readonly List<StockItem> _allStockItems = [];
    private readonly List<ProductItem> _allProductItems = [];
    private readonly List<ShopifyOrderItem> _allShopifyOrders = [];

    private int? _selectedContactId;
    private int? _selectedUserId;
    private bool _isCrudLoaded;
    private string? _loggedInUsername;
    private string _lastRoomResultText = string.Empty;

    public MainWindow()
    {
        InitializeComponent();
        ApplyEnvDefaults();

        _authService.InitializeAuthStorage();

        Loaded += (_, _) => ShowCrudPage();
        SetStatus(string.Empty, Brushes.Transparent);
        SetCrudStatus("Dashboard ready.", Brushes.SlateGray);
        SetProfileStatus("Select a profile to edit PIN.", Brushes.SlateGray);
        SetStockStatus("Upload CSV to start stock sync.", Brushes.SlateGray);
        SetProductsStatus("Upload XLSX/CSV to sync products.", Brushes.SlateGray);
        SetShopifyOrdersStatus("Enter shop domain and access token.", Brushes.SlateGray);
    }

    private void ApplyEnvDefaults()
    {
        Dictionary<string, string> env = EnvFileService.LoadFromWorkspace();

        if (env.TryGetValue("SHOPIFY_SHOP_DOMAIN", out string? shopDomain) && !string.IsNullOrWhiteSpace(shopDomain))
        {
            ShopifyShopDomainTextBox.Text = shopDomain.Trim();
        }

        if (env.TryGetValue("SHOPIFY_API_VERSION", out string? apiVersion) && !string.IsNullOrWhiteSpace(apiVersion))
        {
            ShopifyApiVersionTextBox.Text = apiVersion.Trim();
        }

        if (env.TryGetValue("SHOPIFY_CLIENT_ID", out string? clientId) && !string.IsNullOrWhiteSpace(clientId))
        {
            ShopifyClientIdTextBox.Text = clientId.Trim();
        }

        if (env.TryGetValue("SHOPIFY_CLIENT_SECRET", out string? clientSecret) && !string.IsNullOrWhiteSpace(clientSecret))
        {
            ShopifyClientSecretPasswordBox.Password = clientSecret.Trim();
        }

        if (env.TryGetValue("SHOPIFY_ADMIN_ACCESS_TOKEN", out string? token) && !string.IsNullOrWhiteSpace(token))
        {
            ShopifyAccessTokenPasswordBox.Password = token.Trim();
        }
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        string enteredUser = UserTextBox.Text.Trim();
        string enteredPin = PinPasswordBox.Password;

        if (string.IsNullOrWhiteSpace(enteredUser) || string.IsNullOrWhiteSpace(enteredPin))
        {
            SetStatus("Enter both user and PIN.", Brushes.IndianRed);
            return;
        }

        bool isValid = _authService.ValidateCredentials(enteredUser, enteredPin);
        if (isValid)
        {
            _loggedInUsername = enteredUser;
            ShowCrudPage();
            return;
        }

        SetStatus("Invalid user or PIN.", Brushes.IndianRed);
    }

    private void ShowCrudPage()
    {
        LoginView.Visibility = Visibility.Collapsed;
        CrudView.Visibility = Visibility.Visible;
        SetStatus(string.Empty, Brushes.Transparent);

        if (!_isCrudLoaded)
        {
            _officeContactService.InitializeDatabase();
            _officeContactService.SeedVendorInfoData();
            _stockService.InitializeDatabase();
            _productService.InitializeDatabase();

            ContactsDataGrid.ItemsSource = _contacts;
            ProfilesDataGrid.ItemsSource = _users;
            StockDataGrid.ItemsSource = _stockItems;
            ProductsDataGrid.ItemsSource = _productItems;
            _isCrudLoaded = true;
        }

        RefreshContacts();
        RefreshProfiles();
        RefreshStockItems();
        RefreshProducts();

        if (string.IsNullOrWhiteSpace(_loggedInUsername))
        {
            _loggedInUsername = _users.FirstOrDefault()?.Username;
        }

        SelectLoggedInProfile();
        ShowRoomContent();
    }

    private void SaveContactButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryBuildInputModel(out OfficeContact? model, out string validationMessage))
        {
            SetCrudStatus(validationMessage, Brushes.IndianRed);
            return;
        }

        _officeContactService.Add(model!);
        RefreshContacts();
        ClearInputFields(resetSelection: true);
        SetCrudStatus("Data saved successfully.", Brushes.SeaGreen);
    }

    private void UpdateContactButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedContactId is null)
        {
            SetCrudStatus("Select a row from the grid before update.", Brushes.IndianRed);
            return;
        }

        if (!ConfirmLoginPin())
        {
            SetCrudStatus("PIN verification failed. Update cancelled.", Brushes.IndianRed);
            return;
        }

        if (!TryBuildInputModel(out OfficeContact? model, out string validationMessage))
        {
            SetCrudStatus(validationMessage, Brushes.IndianRed);
            return;
        }

        model!.Id = _selectedContactId.Value;

        bool updated = _officeContactService.Update(model);
        if (!updated)
        {
            SetCrudStatus("Selected data not found. Reload and try again.", Brushes.IndianRed);
            return;
        }

        RefreshContacts();
        ClearInputFields(resetSelection: true);
        SetCrudStatus("Data updated successfully.", Brushes.SeaGreen);
    }

    private void DeleteContactButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedContactId is null)
        {
            SetCrudStatus("Select a row from the grid before delete.", Brushes.IndianRed);
            return;
        }

        if (!ConfirmLoginPin())
        {
            SetCrudStatus("PIN verification failed. Delete cancelled.", Brushes.IndianRed);
            return;
        }

        bool deleted = _officeContactService.Delete(_selectedContactId.Value);
        if (!deleted)
        {
            SetCrudStatus("Selected data not found. Reload and try again.", Brushes.IndianRed);
            return;
        }

        RefreshContacts();
        ClearInputFields(resetSelection: true);
        SetCrudStatus("Data deleted successfully.", Brushes.SeaGreen);
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        ClearInputFields(resetSelection: true);
        SetCrudStatus("Form cleared.", Brushes.SlateGray);
    }

    private void ContactsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ContactsDataGrid.SelectedItem is not OfficeContact selected)
        {
            return;
        }

        _selectedContactId = selected.Id;
        InventoryTextBox.Text = selected.Inventory;
        FullNameTextBox.Text = selected.FullName;
        EmailTextBox.Text = selected.Email;
        OfficeAddressTextBox.Text = selected.OfficeAddress;
        OfficePhoneTextBox.Text = selected.OfficePhoneNumber;
        SetCrudStatus($"Selected ID: {selected.Id}", Brushes.DodgerBlue);
    }

    private void AddProfileButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadProfileInput(out string username, out string pin, out string message))
        {
            SetProfileStatus(message, Brushes.IndianRed);
            return;
        }

        var result = _authService.AddUser(username, pin);
        SetProfileStatus(result.Message, result.Success ? Brushes.SeaGreen : Brushes.IndianRed);

        if (!result.Success)
        {
            return;
        }

        RefreshProfiles();
        ClearProfileFields(resetSelection: true);
    }

    private void UpdateProfileButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedUserId is null)
        {
            SetProfileStatus("Select a profile before update.", Brushes.IndianRed);
            return;
        }

        if (!TryReadProfileInput(out string username, out string pin, out string message))
        {
            SetProfileStatus(message, Brushes.IndianRed);
            return;
        }

        var result = _authService.UpdateUser(_selectedUserId.Value, username, pin);
        SetProfileStatus(result.Message, result.Success ? Brushes.SeaGreen : Brushes.IndianRed);

        if (!result.Success)
        {
            return;
        }

        RefreshProfiles();
        SelectUserInGrid(_selectedUserId.Value);
    }

    private void DeleteProfileButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedUserId is null)
        {
            SetProfileStatus("Select a profile before delete.", Brushes.IndianRed);
            return;
        }

        var result = _authService.DeleteUser(_selectedUserId.Value);
        SetProfileStatus(result.Message, result.Success ? Brushes.SeaGreen : Brushes.IndianRed);

        if (!result.Success)
        {
            return;
        }

        RefreshProfiles();
        ClearProfileFields(resetSelection: true);
    }

    private void ClearProfileButton_Click(object sender, RoutedEventArgs e)
    {
        ClearProfileFields(resetSelection: true);
        SetProfileStatus("Profile form cleared.", Brushes.SlateGray);
    }

    private void ProfilesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProfilesDataGrid.SelectedItem is not AppUser selected)
        {
            return;
        }

        _selectedUserId = selected.Id;
        ProfileUsernameTextBox.Text = selected.Username;
        ProfilePinPasswordBox.Password = selected.Pin;
        SetProfileStatus($"Selected profile ID: {selected.Id}", Brushes.DodgerBlue);
    }

    private void VendorViewButton_Click(object sender, RoutedEventArgs e)
    {
        ShowVendorContent();
    }

    private void RoomViewButton_Click(object sender, RoutedEventArgs e)
    {
        ShowRoomContent();
    }

    private void ProfileViewButton_Click(object sender, RoutedEventArgs e)
    {
        ShowProfileContent();
    }

    private void StockViewButton_Click(object sender, RoutedEventArgs e)
    {
        ShowStockContent();
    }

    private void ProductsViewButton_Click(object sender, RoutedEventArgs e)
    {
        ShowProductsContent();
    }

    private void ShopifyOrdersViewButton_Click(object sender, RoutedEventArgs e)
    {
        ShowShopifyOrdersContent();
    }

    private void ShopifyApiViewButton_Click(object sender, RoutedEventArgs e)
    {
        ShowShopifyApiContent();
    }

    private void RoomSearchButton_Click(object sender, RoutedEventArgs e)
    {
        RunRoomSearch();
    }

    private async void LoadShopifyOrdersButton_Click(object sender, RoutedEventArgs e)
    {
        string shopDomain = ShopifyShopDomainTextBox.Text.Trim();
        string accessToken = ShopifyAccessTokenPasswordBox.Password.Trim();
        string apiVersion = ShopifyApiVersionTextBox.Text.Trim();
        string orderNumber = ShopifyOrderSearchTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(shopDomain))
        {
            SetShopifyOrdersStatus("Enter Shopify shop domain.", Brushes.IndianRed);
            return;
        }

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            SetShopifyOrdersStatus("Enter Shopify Admin API access token.", Brushes.IndianRed);
            return;
        }

        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            SetShopifyOrdersStatus("Enter an order number in search box (example: #1881).", Brushes.IndianRed);
            ShopifyOrderDetailsTextBox.Text = "Type order number and click Load Orders.";
            return;
        }

        try
        {
            SetShopifyOrdersLoading(true);
            SetShopifyOrdersStatus($"Searching order {orderNumber}...", Brushes.DodgerBlue);

            ShopifyOrderItem? order = await _shopifyService.GetOrderByNumberAsync(shopDomain, accessToken, apiVersion, orderNumber);
            if (order is null)
            {
                // Fallback: Shopify name filter may not return expected result in some stores/versions.
                List<ShopifyOrderItem> latestOrders = await _shopifyService.GetOrdersAsync(shopDomain, accessToken, apiVersion, limit: 250);
                order = latestOrders.FirstOrDefault(x => string.Equals(x.OrderName, orderNumber, StringComparison.OrdinalIgnoreCase))
                        ?? latestOrders.FirstOrDefault(x => x.OrderName.Contains(orderNumber, StringComparison.OrdinalIgnoreCase));
            }
            _allShopifyOrders.Clear();
            if (order is null)
            {
                ShopifyOrderDetailsTextBox.Text = $"No order found for: {orderNumber}";
                SetShopifyOrdersStatus("Order not found.", Brushes.IndianRed);
                return;
            }

            _allShopifyOrders.Add(order);
            ShopifyOrderDetailsTextBox.Text = BuildShopifyOrderDetailsText(order);
            SetShopifyOrdersStatus($"Loaded details for {order.OrderName}.", Brushes.SeaGreen);
        }
        catch (Exception ex)
        {
            SetShopifyOrdersStatus($"Failed to load orders: {ex.Message}", Brushes.IndianRed);
        }
        finally
        {
            SetShopifyOrdersLoading(false);
        }
    }

    private void ShopifyOrderSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ShopifyOrderSearchTextBox.Text))
        {
            ShopifyOrderDetailsTextBox.Text = "Type order number and click Load Orders.";
        }
    }

    private async void StartShopifyOAuthButton_Click(object sender, RoutedEventArgs e)
    {
        string shopDomain = ShopifyShopDomainTextBox.Text.Trim();
        string clientId = ShopifyClientIdTextBox.Text.Trim();
        string clientSecret = ShopifyClientSecretPasswordBox.Password.Trim();
        const string redirectUri = "http://127.0.0.1:8787/shopify/callback/";
        const string scopes = "read_orders";

        if (string.IsNullOrWhiteSpace(shopDomain))
        {
            SetShopifyOrdersStatus("Enter Shopify shop domain.", Brushes.IndianRed);
            return;
        }

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            SetShopifyOrdersStatus("Enter Client ID and Client Secret first.", Brushes.IndianRed);
            return;
        }

        string state = Guid.NewGuid().ToString("N");
        string authUrl = _shopifyService.BuildAuthorizationUrl(shopDomain, clientId, scopes, redirectUri, state);

        using var listener = new HttpListener();
        listener.Prefixes.Add(redirectUri);

        try
        {
            listener.Start();
        }
        catch (Exception ex)
        {
            SetShopifyOrdersStatus($"Cannot start OAuth callback listener: {ex.Message}", Brushes.IndianRed);
            return;
        }

        try
        {
            SetShopifyOrdersLoading(true);
            SetShopifyOrdersStatus("Opening Shopify OAuth in browser...", Brushes.DodgerBlue);

            Process.Start(new ProcessStartInfo
            {
                FileName = authUrl,
                UseShellExecute = true
            });

            Task<HttpListenerContext> callbackTask = listener.GetContextAsync();
            Task timeoutTask = Task.Delay(TimeSpan.FromMinutes(3));
            Task completed = await Task.WhenAny(callbackTask, timeoutTask);

            if (completed != callbackTask)
            {
                SetShopifyOrdersStatus("OAuth timed out. Try again.", Brushes.IndianRed);
                return;
            }

            HttpListenerContext context = callbackTask.Result;
            Dictionary<string, string> callbackParams = ParseQueryString(context.Request.Url?.Query);

            string html = "<html><body style='font-family:Segoe UI;padding:20px;'><h3>Shopify connected.</h3><p>You can close this tab and return to Gooddegg Order Management.</p></body></html>";
            byte[] bytes = Encoding.UTF8.GetBytes(html);
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.OutputStream.Close();

            if (callbackParams.TryGetValue("error", out string? oauthError) && !string.IsNullOrWhiteSpace(oauthError))
            {
                SetShopifyOrdersStatus($"OAuth failed: {oauthError}", Brushes.IndianRed);
                return;
            }

            if (!callbackParams.TryGetValue("state", out string? returnedState) || !string.Equals(returnedState, state, StringComparison.Ordinal))
            {
                SetShopifyOrdersStatus("OAuth state mismatch. Request rejected.", Brushes.IndianRed);
                return;
            }

            bool validHmac = _shopifyService.ValidateCallbackHmac(callbackParams, clientSecret);
            if (!validHmac)
            {
                SetShopifyOrdersStatus("Invalid OAuth callback signature (HMAC).", Brushes.IndianRed);
                return;
            }

            if (!callbackParams.TryGetValue("code", out string? code) || string.IsNullOrWhiteSpace(code))
            {
                SetShopifyOrdersStatus("OAuth callback missing authorization code.", Brushes.IndianRed);
                return;
            }

            string token = await _shopifyService.ExchangeCodeForAccessTokenAsync(shopDomain, clientId, clientSecret, code);
            if (string.IsNullOrWhiteSpace(token))
            {
                SetShopifyOrdersStatus("Token exchange returned empty token.", Brushes.IndianRed);
                return;
            }

            ShopifyAccessTokenPasswordBox.Password = token;
            SetShopifyOrdersStatus("OAuth success. Access token filled. Click Load Orders.", Brushes.SeaGreen);
        }
        catch (Exception ex)
        {
            SetShopifyOrdersStatus($"OAuth failed: {ex.Message}", Brushes.IndianRed);
        }
        finally
        {
            if (listener.IsListening)
            {
                listener.Stop();
            }

            SetShopifyOrdersLoading(false);
        }
    }

    private void RoomSkuSearchTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            RunRoomSearch();
            e.Handled = true;
        }
    }

    private void CopyRoomResultInfoButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastRoomResultText))
        {
            SetProductsStatus("No info to copy.", Brushes.IndianRed);
            return;
        }

        Clipboard.SetText(_lastRoomResultText);
        SetProductsStatus("Room info copied.", Brushes.SeaGreen);
    }

    private async void UploadStockCsvButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Inventory CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            CheckFileExists = true
        };

        bool? result = dialog.ShowDialog(this);
        if (result != true)
        {
            SetStockStatus("CSV selection cancelled.", Brushes.SlateGray);
            return;
        }

        try
        {
            SetStockLoading(true);
            var upsert = await Task.Run(() => _stockService.UpsertFromCsv(dialog.FileName));
            RefreshStockItems();
            SetStockStatus(
                $"Import completed. Inserted: {upsert.Inserted}, Updated: {upsert.Updated}, Skipped: {upsert.Skipped}",
                Brushes.SeaGreen);
            ShowStockContent();
        }
        catch (Exception ex)
        {
            SetStockStatus($"Import failed: {ex.Message}", Brushes.IndianRed);
        }
        finally
        {
            SetStockLoading(false);
        }
    }

    private async void UploadProductsFileButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Products XLSX/CSV",
            Filter = "Excel/CSV files (*.xlsx;*.csv)|*.xlsx;*.csv|Excel files (*.xlsx)|*.xlsx|CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            CheckFileExists = true
        };

        bool? result = dialog.ShowDialog(this);
        if (result != true)
        {
            SetProductsStatus("File selection cancelled.", Brushes.SlateGray);
            return;
        }

        try
        {
            SetProductsLoading(true);
            var upsert = await Task.Run(() => _productService.UpsertFromFile(dialog.FileName));
            RefreshProducts();
            SetProductsStatus(
                $"Import completed. Inserted: {upsert.Inserted}, Updated: {upsert.Updated}, Skipped: {upsert.Skipped}",
                Brushes.SeaGreen);
            ShowProductsContent();
        }
        catch (Exception ex)
        {
            SetProductsStatus($"Import failed: {ex.Message}", Brushes.IndianRed);
        }
        finally
        {
            SetProductsLoading(false);
        }
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        _loggedInUsername = null;
        _selectedContactId = null;
        _selectedUserId = null;

        ClearInputFields(resetSelection: true);
        ClearProfileFields(resetSelection: true);

        UserTextBox.Text = string.Empty;
        PinPasswordBox.Password = string.Empty;
        SetStatus(string.Empty, Brushes.Transparent);
        SetCrudStatus("Login to continue.", Brushes.SlateGray);
        SetProfileStatus("Select a profile to edit PIN.", Brushes.SlateGray);
        SetStockStatus("Upload CSV to start stock sync.", Brushes.SlateGray);
        SetProductsStatus("Upload XLSX/CSV to sync products.", Brushes.SlateGray);
        SetShopifyOrdersStatus("Enter shop domain and access token.", Brushes.SlateGray);

        CrudView.Visibility = Visibility.Collapsed;
        LoginView.Visibility = Visibility.Visible;
        UserTextBox.Focus();
        ShowVendorContent();
    }

    private void Input_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            LoginButton_Click(sender, new RoutedEventArgs());
        }
    }

    private void InputChanged(object sender, TextChangedEventArgs e)
    {
        SetStatus(string.Empty, Brushes.Transparent);
    }

    private void PinChanged(object sender, RoutedEventArgs e)
    {
        SetStatus(string.Empty, Brushes.Transparent);
    }

    private void CrudInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (CrudStatusTextBlock.Foreground == Brushes.IndianRed)
        {
            SetCrudStatus(string.Empty, Brushes.SlateGray);
        }
    }

    private void ProfileInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (ProfileStatusTextBlock.Foreground == Brushes.IndianRed)
        {
            SetProfileStatus(string.Empty, Brushes.SlateGray);
        }
    }

    private void ProfilePin_Changed(object sender, RoutedEventArgs e)
    {
        if (ProfileStatusTextBlock.Foreground == Brushes.IndianRed)
        {
            SetProfileStatus(string.Empty, Brushes.SlateGray);
        }
    }

    private void RefreshContacts()
    {
        List<OfficeContact> allContacts = _officeContactService.GetAll();
        _contacts.Clear();

        foreach (OfficeContact contact in allContacts)
        {
            _contacts.Add(contact);
        }
    }

    private void RefreshProfiles()
    {
        List<AppUser> allUsers = _authService.GetAllUsers();
        _users.Clear();

        foreach (AppUser user in allUsers)
        {
            _users.Add(user);
        }
    }

    private void RefreshStockItems()
    {
        List<StockItem> allItems = _stockService.GetAll();
        _allStockItems.Clear();
        _allStockItems.AddRange(allItems);

        ApplyStockFilter();
    }

    private void ApplyStockFilter()
    {
        string keyword = StockSearchTextBox?.Text.Trim() ?? string.Empty;
        IEnumerable<StockItem> filtered = _allStockItems;

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            filtered = filtered.Where(x => x.Sku.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        _stockItems.Clear();
        foreach (StockItem item in filtered)
        {
            _stockItems.Add(item);
        }
    }

    private void RefreshProducts()
    {
        List<ProductItem> allItems = _productService.GetAll();
        _allProductItems.Clear();
        _allProductItems.AddRange(allItems);

        ApplyProductsFilter();
    }

    private void ApplyProductsFilter()
    {
        string keyword = ProductsSearchTextBox?.Text.Trim() ?? string.Empty;
        IEnumerable<ProductItem> filtered = _allProductItems;

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            filtered = filtered.Where(x => x.Sku.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        _productItems.Clear();
        foreach (ProductItem item in filtered)
        {
            _productItems.Add(item);
        }

        ProductsTotalSkuTextBlock.Text = $"Total SKU: {_productItems.Count}";
    }

    private void StockSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyStockFilter();
    }

    private void ProductsSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyProductsFilter();
    }

    private void CopySkuMenuItem_Click(object sender, RoutedEventArgs e)
    {
        CopySelectedSkuToClipboard();
    }

    private void StockDataGrid_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.C && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            CopySelectedSkuToClipboard();
            e.Handled = true;
        }
    }

    private void CopySelectedSkuToClipboard()
    {
        if (StockDataGrid.CurrentCell.Item is not StockItem selected || string.IsNullOrWhiteSpace(selected.Sku))
        {
            SetStockStatus("Select a SKU cell first to copy.", Brushes.IndianRed);
            return;
        }

        Clipboard.SetText(selected.Sku);
        SetStockStatus($"Copied SKU: {selected.Sku}", Brushes.SeaGreen);
    }

    private void SelectLoggedInProfile()
    {
        if (string.IsNullOrWhiteSpace(_loggedInUsername))
        {
            return;
        }

        AppUser? user = _authService.GetUserByUsername(_loggedInUsername);
        if (user is null)
        {
            return;
        }

        SelectUserInGrid(user.Id);
    }

    private void SelectUserInGrid(int userId)
    {
        foreach (AppUser user in _users)
        {
            if (user.Id != userId)
            {
                continue;
            }

            ProfilesDataGrid.SelectedItem = user;
            ProfilesDataGrid.ScrollIntoView(user);
            _selectedUserId = user.Id;
            break;
        }
    }

    private bool TryBuildInputModel(out OfficeContact? model, out string message)
    {
        model = null;

        string inventory = InventoryTextBox.Text.Trim();
        string fullName = FullNameTextBox.Text.Trim();
        string email = EmailTextBox.Text.Trim();
        string officeAddress = OfficeAddressTextBox.Text.Trim();
        string officePhone = OfficePhoneTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(inventory) ||
            string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(officeAddress) ||
            string.IsNullOrWhiteSpace(officePhone))
        {
            message = "All fields are required.";
            return false;
        }

        if (!IsValidEmail(email))
        {
            message = "Enter a valid email address.";
            return false;
        }

        if (officePhone.Length < 7)
        {
            message = "Office phone number is too short.";
            return false;
        }

        model = new OfficeContact
        {
            Inventory = inventory,
            FullName = fullName,
            Email = email,
            OfficeAddress = officeAddress,
            OfficePhoneNumber = officePhone
        };

        message = string.Empty;
        return true;
    }

    private bool TryReadProfileInput(out string username, out string pin, out string message)
    {
        username = ProfileUsernameTextBox.Text.Trim();
        pin = ProfilePinPasswordBox.Password.Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(pin))
        {
            message = "Username and PIN are required.";
            return false;
        }

        if (pin.Length < 4)
        {
            message = "PIN must be at least 4 characters.";
            return false;
        }

        message = string.Empty;
        return true;
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            _ = new MailAddress(email);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void ClearInputFields(bool resetSelection)
    {
        InventoryTextBox.Text = string.Empty;
        FullNameTextBox.Text = string.Empty;
        EmailTextBox.Text = string.Empty;
        OfficeAddressTextBox.Text = string.Empty;
        OfficePhoneTextBox.Text = string.Empty;

        if (resetSelection)
        {
            _selectedContactId = null;
            ContactsDataGrid.SelectedItem = null;
        }
    }

    private void ClearProfileFields(bool resetSelection)
    {
        ProfileUsernameTextBox.Text = string.Empty;
        ProfilePinPasswordBox.Password = string.Empty;

        if (resetSelection)
        {
            _selectedUserId = null;
            ProfilesDataGrid.SelectedItem = null;
        }
    }

    private void SetStatus(string message, Brush brush)
    {
        StatusTextBlock.Text = message;
        StatusTextBlock.Foreground = brush;
    }

    private void SetCrudStatus(string message, Brush brush)
    {
        CrudStatusTextBlock.Text = message;
        CrudStatusTextBlock.Foreground = brush;
    }

    private void SetProfileStatus(string message, Brush brush)
    {
        ProfileStatusTextBlock.Text = message;
        ProfileStatusTextBlock.Foreground = brush;
    }

    private void SetStockStatus(string message, Brush brush)
    {
        StockStatusTextBlock.Text = message;
        StockStatusTextBlock.Foreground = brush;
    }

    private void SetStockLoading(bool isLoading)
    {
        StockLoadingOverlay.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
        UploadStockCsvButton.IsEnabled = !isLoading;
    }

    private void SetProductsStatus(string message, Brush brush)
    {
        ProductsStatusTextBlock.Text = message;
        ProductsStatusTextBlock.Foreground = brush;
    }

    private void SetProductsLoading(bool isLoading)
    {
        ProductsLoadingOverlay.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
        UploadProductsFileButton.IsEnabled = !isLoading;
    }

    private void SetShopifyOrdersStatus(string message, Brush brush)
    {
        ShopifyOrdersStatusTextBlock.Text = message;
        ShopifyOrdersStatusTextBlock.Foreground = brush;
    }

    private void SetShopifyOrdersLoading(bool isLoading)
    {
        LoadShopifyOrdersButton.IsEnabled = !isLoading;
        StartShopifyOAuthButton.IsEnabled = !isLoading;
    }

    private static Dictionary<string, string> ParseQueryString(string? query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(query))
        {
            return result;
        }

        string trimmed = query.StartsWith('?') ? query[1..] : query;
        foreach (string piece in trimmed.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int idx = piece.IndexOf('=');
            string key = idx >= 0 ? piece[..idx] : piece;
            string value = idx >= 0 ? piece[(idx + 1)..] : string.Empty;
            key = Uri.UnescapeDataString(key);
            value = Uri.UnescapeDataString(value.Replace('+', ' '));
            result[key] = value;
        }

        return result;
    }

    private static string BuildShopifyOrderDetailsText(ShopifyOrderItem order)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Order ID: {Safe(order.OrderId)}");
        sb.AppendLine($"Order Number: {Safe(order.OrderName)}");
        sb.AppendLine($"Created At: {Safe(order.CreatedAt)}");
        sb.AppendLine($"Processed At: {Safe(order.ProcessedAt)}");
        sb.AppendLine();
        sb.AppendLine("Customer Contact");
        sb.AppendLine($"- Name: {Safe(order.CustomerName)}");
        sb.AppendLine($"- Email: {Safe(order.Email)}");
        sb.AppendLine($"- Phone: {Safe(order.Phone)}");
        sb.AppendLine();
        sb.AppendLine("Payment");
        sb.AppendLine($"- Financial Status: {Safe(order.FinancialStatus)}");
        sb.AppendLine($"- Fulfillment Status: {Safe(order.FulfillmentStatus)}");
        sb.AppendLine($"- Currency: {Safe(order.Currency)}");
        sb.AppendLine($"- Total: {Safe(order.TotalPrice)}");
        sb.AppendLine($"- Subtotal: {Safe(order.SubtotalPrice)}");
        sb.AppendLine($"- Tax: {Safe(order.TotalTax)}");
        sb.AppendLine($"- Discount: {Safe(order.TotalDiscounts)}");
        sb.AppendLine();
        sb.AppendLine("Shipping");
        sb.AppendLine($"- Method: {Safe(order.ShippingMethod)}");
        sb.AppendLine($"- Address: {Safe(order.ShippingAddress)}");
        sb.AppendLine();
        sb.AppendLine("Billing");
        sb.AppendLine($"- Address: {Safe(order.BillingAddress)}");
        sb.AppendLine();
        sb.AppendLine("Other");
        sb.AppendLine($"- Tags: {Safe(order.Tags)}");
        sb.AppendLine($"- Landing Site: {Safe(order.LandingSite)}");
        sb.AppendLine($"- Referring Site: {Safe(order.ReferringSite)}");
        sb.AppendLine($"- Note: {Safe(order.Note)}");
        return sb.ToString();
    }

    private static string Safe(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "N/A" : value.Trim();
    }

    private void ShowShopifyOrderDetailsBySearch()
    {
        string keyword = ShopifyOrderSearchTextBox?.Text.Trim() ?? string.Empty;
        if (_allShopifyOrders.Count == 0)
        {
            ShopifyOrderDetailsTextBox.Text = "No orders found.";
            return;
        }

        if (string.IsNullOrWhiteSpace(keyword))
        {
            ShopifyOrderDetailsTextBox.Text = "Type order number (example: #1881) to view details.";
            return;
        }

        ShopifyOrderItem? exact = _allShopifyOrders.FirstOrDefault(x => string.Equals(x.OrderName, keyword, StringComparison.OrdinalIgnoreCase));
        ShopifyOrderItem? match = exact ?? _allShopifyOrders.FirstOrDefault(x => x.OrderName.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        ShopifyOrderDetailsTextBox.Text = match is null
            ? $"No order found for: {keyword}"
            : BuildShopifyOrderDetailsText(match);
    }

    private void ShowVendorContent()
    {
        RoomContentView.Visibility = Visibility.Collapsed;
        VendorContentView.Visibility = Visibility.Visible;
        ProfileContentView.Visibility = Visibility.Collapsed;
        StockContentView.Visibility = Visibility.Collapsed;
        ProductsContentView.Visibility = Visibility.Collapsed;
        ShopifyOrdersContentView.Visibility = Visibility.Collapsed;
        ShopifyApiContentView.Visibility = Visibility.Collapsed;
    }

    private void ShowProfileContent()
    {
        RoomContentView.Visibility = Visibility.Collapsed;
        VendorContentView.Visibility = Visibility.Collapsed;
        ProfileContentView.Visibility = Visibility.Visible;
        StockContentView.Visibility = Visibility.Collapsed;
        ProductsContentView.Visibility = Visibility.Collapsed;
        ShopifyOrdersContentView.Visibility = Visibility.Collapsed;
        ShopifyApiContentView.Visibility = Visibility.Collapsed;
    }

    private void ShowStockContent()
    {
        RoomContentView.Visibility = Visibility.Collapsed;
        VendorContentView.Visibility = Visibility.Collapsed;
        ProfileContentView.Visibility = Visibility.Collapsed;
        StockContentView.Visibility = Visibility.Visible;
        ProductsContentView.Visibility = Visibility.Collapsed;
        ShopifyOrdersContentView.Visibility = Visibility.Collapsed;
        ShopifyApiContentView.Visibility = Visibility.Collapsed;
    }

    private void ShowProductsContent()
    {
        RoomContentView.Visibility = Visibility.Collapsed;
        VendorContentView.Visibility = Visibility.Collapsed;
        ProfileContentView.Visibility = Visibility.Collapsed;
        StockContentView.Visibility = Visibility.Collapsed;
        ProductsContentView.Visibility = Visibility.Visible;
        ShopifyOrdersContentView.Visibility = Visibility.Collapsed;
        ShopifyApiContentView.Visibility = Visibility.Collapsed;
    }

    private void ShowRoomContent()
    {
        RoomContentView.Visibility = Visibility.Visible;
        VendorContentView.Visibility = Visibility.Collapsed;
        ProfileContentView.Visibility = Visibility.Collapsed;
        StockContentView.Visibility = Visibility.Collapsed;
        ProductsContentView.Visibility = Visibility.Collapsed;
        ShopifyOrdersContentView.Visibility = Visibility.Collapsed;
        ShopifyApiContentView.Visibility = Visibility.Collapsed;
    }

    private void ShowShopifyOrdersContent()
    {
        RoomContentView.Visibility = Visibility.Collapsed;
        VendorContentView.Visibility = Visibility.Collapsed;
        ProfileContentView.Visibility = Visibility.Collapsed;
        StockContentView.Visibility = Visibility.Collapsed;
        ProductsContentView.Visibility = Visibility.Collapsed;
        ShopifyOrdersContentView.Visibility = Visibility.Visible;
        ShopifyApiContentView.Visibility = Visibility.Collapsed;
    }

    private void ShowShopifyApiContent()
    {
        RoomContentView.Visibility = Visibility.Collapsed;
        VendorContentView.Visibility = Visibility.Collapsed;
        ProfileContentView.Visibility = Visibility.Collapsed;
        StockContentView.Visibility = Visibility.Collapsed;
        ProductsContentView.Visibility = Visibility.Collapsed;
        ShopifyOrdersContentView.Visibility = Visibility.Collapsed;
        ShopifyApiContentView.Visibility = Visibility.Visible;
    }

    private void RunRoomSearch()
    {
        string sku = RoomSkuSearchTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(sku))
        {
            _lastRoomResultText = "Enter SKU to search.";
            SetRoomResultDocument(null, null, sku, _lastRoomResultText);
            return;
        }

        ProductItem? product = _productService.GetBySku(sku);
        StockItem? stock = _stockService.GetBySku(sku);

        _lastRoomResultText = BuildRoomInfoText(product, stock, sku);
        SetRoomResultDocument(product, stock, sku, _lastRoomResultText);
    }

    private static string BuildRoomInfoText(ProductItem? product, StockItem? stock, string sku)
    {
        if (product is null)
        {
            return $"No product data found for SKU: {sku}";
        }

        string parts = string.IsNullOrWhiteSpace(product.PartsForGroupItems) ? "NO Parts" : product.PartsForGroupItems;
        var sb = new StringBuilder();
        sb.AppendLine($"SKU: {product.Sku}");
        sb.AppendLine($"QTY: {(stock is null ? "N/A" : stock.Quantity)}");
        sb.AppendLine($"Parts for Group Items: {parts}");
        sb.AppendLine($"Category: {product.Category}");
        sb.AppendLine($"Subcategory: {product.Subcategory}");
        sb.AppendLine($"Cost: {product.East} USD");
        sb.AppendLine($"Shipping Length (IN): {product.ShippingLengthIn}");
        sb.AppendLine($"Shipping Width (IN): {product.ShippingWidthIn}");
        sb.AppendLine($"Shipping Height (IN): {product.ShippingHeightIn}");
        sb.AppendLine($"Volume (CUFT): {product.VolumeCuft}");
        sb.AppendLine($"Weight (LB): {product.WeightLb}");
        sb.AppendLine($"Product Dimension (Inch): {product.ProductDimensionInch}");
        sb.AppendLine($"Color: {product.Color}");
        return sb.ToString();
    }

    private void SetRoomResultDocument(ProductItem? product, StockItem? stock, string sku, string fallbackText)
    {
        var document = new FlowDocument
        {
            PagePadding = new Thickness(2),
            FontSize = 16
        };

        if (product is null)
        {
            document.Blocks.Add(new Paragraph(new Run(fallbackText)));
            RoomResultRichTextBox.Document = document;
            return;
        }

        string parts = string.IsNullOrWhiteSpace(product.PartsForGroupItems) ? "NO Parts" : product.PartsForGroupItems;
        string qtyText = stock is null ? "N/A" : stock.Quantity.ToString();
        bool isZeroQty = stock is not null && stock.Quantity == 0;

        document.Blocks.Add(BuildRoomLine("SKU: ", product.Sku, true));
        document.Blocks.Add(BuildRoomLine("QTY: ", qtyText, false, isZeroQty ? Brushes.IndianRed : Brushes.Black));
        document.Blocks.Add(BuildRoomLine("Parts for Group Items: ", parts));
        document.Blocks.Add(BuildRoomLine("Category: ", product.Category));
        document.Blocks.Add(BuildRoomLine("Subcategory: ", product.Subcategory));
        document.Blocks.Add(BuildRoomLine("Cost: ", $"{product.East} USD"));
        document.Blocks.Add(BuildRoomLine("Shipping Length (IN): ", product.ShippingLengthIn));
        document.Blocks.Add(BuildRoomLine("Shipping Width (IN): ", product.ShippingWidthIn));
        document.Blocks.Add(BuildRoomLine("Shipping Height (IN): ", product.ShippingHeightIn));
        document.Blocks.Add(BuildRoomLine("Volume (CUFT): ", product.VolumeCuft));
        document.Blocks.Add(BuildRoomLine("Weight (LB): ", product.WeightLb));
        document.Blocks.Add(BuildRoomLine("Product Dimension (Inch): ", product.ProductDimensionInch));
        document.Blocks.Add(BuildRoomLine("Color: ", product.Color));

        RoomResultRichTextBox.Document = document;
    }

    private static Paragraph BuildRoomLine(string label, string value, bool boldValue = false, Brush? valueBrush = null)
    {
        var p = new Paragraph { Margin = new Thickness(0, 0, 0, 2) };
        p.Inlines.Add(new Run(label));
        var valueRun = new Run(value);

        if (boldValue)
        {
            valueRun.FontWeight = FontWeights.Bold;
        }

        if (valueBrush is not null)
        {
            valueRun.Foreground = valueBrush;
        }

        p.Inlines.Add(valueRun);
        return p;
    }

    private bool ConfirmLoginPin()
    {
        string? activeUser = GetActiveUsernameForPinVerification();
        if (string.IsNullOrWhiteSpace(activeUser))
        {
            return false;
        }

        string? pin = ShowPinPromptDialog();
        if (string.IsNullOrWhiteSpace(pin))
        {
            return false;
        }

        return _authService.ValidateCredentials(activeUser, pin);
    }

    private string? GetActiveUsernameForPinVerification()
    {
        if (!string.IsNullOrWhiteSpace(_loggedInUsername))
        {
            return _loggedInUsername;
        }

        if (ProfilesDataGrid.SelectedItem is AppUser selected)
        {
            return selected.Username;
        }

        return _users.FirstOrDefault()?.Username;
    }

    private string? ShowPinPromptDialog()
    {
        var pinBox = new PasswordBox
        {
            Width = 220,
            Margin = new Thickness(0, 8, 0, 0)
        };

        var message = new TextBlock
        {
            Text = "Enter login PIN to continue:",
            FontSize = 13
        };

        var okButton = new Button
        {
            Content = "Confirm",
            Width = 90,
            Height = 34,
            Margin = new Thickness(0, 0, 8, 0),
            IsDefault = true
        };

        var cancelButton = new Button
        {
            Content = "Cancel",
            Width = 90,
            Height = 34,
            IsCancel = true,
            Background = Brushes.Gray
        };

        var buttonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0)
        };
        buttonPanel.Children.Add(okButton);
        buttonPanel.Children.Add(cancelButton);

        var contentPanel = new StackPanel
        {
            Margin = new Thickness(18)
        };
        contentPanel.Children.Add(message);
        contentPanel.Children.Add(pinBox);
        contentPanel.Children.Add(buttonPanel);

        var dialog = new Window
        {
            Title = "PIN Verification",
            Content = contentPanel,
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStyle = WindowStyle.SingleBorderWindow,
            MinWidth = 320,
            MaxWidth = 320
        };

        okButton.Click += (_, _) => dialog.DialogResult = true;
        bool? result = dialog.ShowDialog();

        return result == true ? pinBox.Password.Trim() : null;
    }
}
