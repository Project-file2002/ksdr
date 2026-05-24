using System.Windows;
using KSDR.Services;

namespace KSDR.Views;

public partial class LicensingWindow : Window
{
    private readonly LicenseService _licenseService;
    public string HwId { get; }

    public LicensingWindow(LicenseService licenseService)
    {
        InitializeComponent();
        _licenseService = licenseService;
        HwId = HwIdService.GetHardwareId();
        DataContext = this;
    }

    private void ActivateBtn_Click(object sender, RoutedEventArgs e)
    {
        var key = LicenseKeyBox.Text.Trim();
        if (string.IsNullOrEmpty(key))
        {
            StatusText.Text = "Please enter a license key.";
            return;
        }

        if (_licenseService.TryActivate(key))
        {
            MessageBox.Show(this,
                "Activation successful! Restart the application to apply.",
                "KSDR Activation",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        else
        {
            StatusText.Text = "Invalid license key. Please check and try again.";
        }
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
