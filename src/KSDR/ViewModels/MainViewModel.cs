using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using KSDR.Models;
using KSDR.Services;
using Microsoft.Win32;
using SixLabors.ImageSharp;

namespace KSDR.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly ImageProcessingService _processingService;
    private readonly LicenseService _licenseService;
    private readonly PresetManager _presetManager;

    public MainViewModel(
        ImageProcessingService processingService,
        LicenseService licenseService,
        PresetManager presetManager)
    {
        _processingService = processingService;
        _licenseService = licenseService;
        _presetManager = presetManager;

        Presets = _presetManager.Presets;
        SelectedPreset = _presetManager.DefaultPreset;

        ProcessCommand = new RelayCommand(_ => ProcessImage(), _ => CanProcess);
        SaveCommand = new RelayCommand(_ => SaveImages(), _ => HasResult);
        BrowseCommand = new RelayCommand(_ => BrowseFile());
        OpenSettingsCommand = new RelayCommand(_ => OpenSettings());
        ResetCommand = new RelayCommand(_ => ResetForNewImage());
    }

    public ObservableCollection<Preset> Presets { get; }
    public ICommand ProcessCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand BrowseCommand { get; }
    public ICommand OpenSettingsCommand { get; }
    public ICommand ResetCommand { get; }

    private Preset _selectedPreset = null!;
    public Preset SelectedPreset
    {
        get => _selectedPreset;
        set { _selectedPreset = value; OnPropertyChanged(); }
    }

    private string? _imagePath;
    public string? ImagePath
    {
        get => _imagePath;
        set { _imagePath = value; OnPropertyChanged(); UpdateDropZoneVisibility(); }
    }

    private bool _hasImage;
    public bool HasImage
    {
        get => _hasImage;
        set { _hasImage = value; OnPropertyChanged(); }
    }

    private string _dropZoneText = "DRAG & DROP SCANNED PAGE HERE\n(or Click to Browse)";
    public string DropZoneText
    {
        get => _dropZoneText;
        set { _dropZoneText = value; OnPropertyChanged(); }
    }

    private bool _isProcessing;
    public bool IsProcessing
    {
        get => _isProcessing;
        set { _isProcessing = value; OnPropertyChanged(); OnPropertyChanged(nameof(CanProcess)); }
    }

    public bool CanProcess => HasImage && !IsProcessing && _licenseService.CanProcess();

    private bool _hasResult;
    public bool HasResult
    {
        get => _hasResult;
        set { _hasResult = value; OnPropertyChanged(); IsDropZoneVisible = !value; }
    }

    private ProcessResult? _currentResult;
    public ProcessResult? CurrentResult
    {
        get => _currentResult;
        set { _currentResult = value; OnPropertyChanged(); }
    }

    private string _photoPreviewPath = "";
    public string PhotoPreviewPath
    {
        get => _photoPreviewPath;
        set { _photoPreviewPath = value; OnPropertyChanged(); }
    }

    private string _signPreviewPath = "";
    public string SignPreviewPath
    {
        get => _signPreviewPath;
        set { _signPreviewPath = value; OnPropertyChanged(); }
    }

    private string _statusMessage = "Ready";
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    private bool _faceDetected;
    public bool FaceDetected
    {
        get => _faceDetected;
        set { _faceDetected = value; OnPropertyChanged(); }
    }

    private bool _signDetected;
    public bool SignDetected
    {
        get => _signDetected;
        set { _signDetected = value; OnPropertyChanged(); }
    }

    private bool _isDropZoneVisible = true;
    public bool IsDropZoneVisible
    {
        get => _isDropZoneVisible;
        set { _isDropZoneVisible = value; OnPropertyChanged(); }
    }

    public string TrialInfo
    {
        get
        {
            var lic = _licenseService.CurrentLicense;
            if (lic.IsActivated) return "Licensed";
            if (lic.IsTrial)
            {
                var rem = lic.TrialImagesRemaining;
                var daysLeft = 15 - (int)(DateTime.UtcNow - (lic.TrialStartDate ?? DateTime.UtcNow)).TotalDays;
                return $"Trial: {rem} img, {Math.Max(0, daysLeft)}d";
            }
            return "Trial: 30 remaining";
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void OnImageDropped(string filePath)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext is ".jpg" or ".jpeg" or ".png" or ".bmp" or ".tiff" or ".webp")
        {
            ImagePath = filePath;
            StatusMessage = $"Loaded: {Path.GetFileName(filePath)}";
            LoggingService.Info($"Image loaded: {filePath}");
            ClearResult();
        }
        else
        {
            StatusMessage = $"Unsupported format: {ext}";
            LoggingService.Warn($"Unsupported file dropped: {filePath}");
        }
    }

    private void BrowseFile()
    {
        try
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.tiff;*.webp",
                Title = "Select Scanned Image"
            };
            if (dialog.ShowDialog() == true)
                OnImageDropped(dialog.FileName);
        }
        catch (Exception ex)
        {
            LoggingService.Exception("Browse failed", ex);
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    private void OpenSettings()
    {
        try
        {
            var window = new Views.LicensingWindow(_licenseService);
            window.ShowDialog();
            OnPropertyChanged(nameof(TrialInfo));
            OnPropertyChanged(nameof(CanProcess));
        }
        catch (Exception ex)
        {
            LoggingService.Exception("Settings window failed", ex);
        }
    }

    private void ProcessImage()
    {
        if (string.IsNullOrEmpty(ImagePath) || !File.Exists(ImagePath))
        {
            StatusMessage = "No valid image selected";
            return;
        }

        if (!_licenseService.CanProcess())
        {
            StatusMessage = "Trial expired. Activate license.";
            return;
        }

        IsProcessing = true;
        StatusMessage = "Processing...";
        LoggingService.Info("Processing started");

        Task.Run(() =>
        {
            try
            {
                var result = _processingService.Process(ImagePath, SelectedPreset);

                Application.Current.Dispatcher.Invoke(() =>
                {
                    if (!_licenseService.CurrentLicense.IsActivated)
                        _licenseService.UseTrialImage();

                    CurrentResult = result;
                    HasResult = true;
                    FaceDetected = result.FaceDetected;
                    SignDetected = result.SignatureDetected;

                    var photoTemp = Path.Combine(
                        Path.GetTempPath(), $"ksdr_photo_{Guid.NewGuid()}.jpg");
                    result.PhotoImage.SaveAsJpeg(photoTemp);
                    PhotoPreviewPath = photoTemp;

                    var signTemp = Path.Combine(
                        Path.GetTempPath(), $"ksdr_sign_{Guid.NewGuid()}.jpg");
                    result.SignImage.SaveAsJpeg(signTemp);
                    SignPreviewPath = signTemp;

                    IsProcessing = false;
                    OnPropertyChanged(nameof(TrialInfo));
                    OnPropertyChanged(nameof(CanProcess));
                    StatusMessage = "Ready to save. Photo + Signature ready.";
                    LoggingService.Info("Processing completed successfully");
                });
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    IsProcessing = false;
                    StatusMessage = $"Error: {ex.Message}";
                    LoggingService.Exception("Processing failed", ex);
                    OnPropertyChanged(nameof(CanProcess));
                });
            }
        });
    }

    private void SaveImages()
    {
        if (CurrentResult == null) return;

        try
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Select folder to save images"
            };

            if (dialog.ShowDialog() == true)
            {
                var presetName = SelectedPreset.Name
                    .Replace(" ", "")
                    .Replace("/", "_")
                    .Replace("(", "_")
                    .Replace(")", "");

                var photoPath = Path.Combine(dialog.FolderName, $"Photo_{presetName}.jpg");
                var signPath = Path.Combine(dialog.FolderName, $"Sign_{presetName}.jpg");

                CurrentResult.PhotoImage.SaveAsJpeg(photoPath);
                CurrentResult.SignImage.SaveAsJpeg(signPath);

                StatusMessage = $"Saved: {Path.GetFileName(photoPath)}, {Path.GetFileName(signPath)}";
                LoggingService.Info($"Images saved to: {dialog.FolderName}");
            }
        }
        catch (Exception ex)
        {
            LoggingService.Exception("Save failed", ex);
            StatusMessage = $"Save error: {ex.Message}";
        }
    }

    private void ClearResult()
    {
        HasResult = false;
        CurrentResult = null;
        PhotoPreviewPath = "";
        SignPreviewPath = "";
        FaceDetected = false;
        SignDetected = false;
        IsDropZoneVisible = true;
    }

    private void ResetForNewImage()
    {
        ImagePath = null;
        ClearResult();
        StatusMessage = "Ready";
    }

    private void UpdateDropZoneVisibility()
    {
        HasImage = !string.IsNullOrEmpty(ImagePath) && File.Exists(ImagePath);
        IsDropZoneVisible = !HasResult;
        DropZoneText = HasImage
            ? $"Loaded: {Path.GetFileName(ImagePath)}\nClick PROCESS to continue"
            : "DRAG & DROP SCANNED PAGE HERE\n(or Click to Browse)";
        OnPropertyChanged(nameof(CanProcess));
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
