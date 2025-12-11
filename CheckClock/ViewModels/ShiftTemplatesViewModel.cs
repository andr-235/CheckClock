using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CheckClock.Commands;
using CheckClock.Models;
using CheckClock.Services;
using Microsoft.Extensions.Logging;

namespace CheckClock.ViewModels
{
    public class ShiftTemplatesViewModel : ViewModelBase
    {
        private readonly IShiftTemplateService _shiftTemplateService;
        private readonly IErrorHandlingService? _errorHandlingService;
        private readonly ILogger<ShiftTemplatesViewModel>? _logger;
        private bool _isLoading;
        private string? _errorMessage;
        private string? _successMessage;
        private ShiftTemplate? _selectedTemplate;
        private string _templateName = string.Empty;
        private TimeSpan? _templateStartTime;
        private TimeSpan? _templateEndTime;
        private string _templateCategory = "Дежурство";
        private bool _isEditingTemplate;

        public ShiftTemplatesViewModel(
            IShiftTemplateService shiftTemplateService,
            IErrorHandlingService? errorHandlingService = null,
            ILogger<ShiftTemplatesViewModel>? logger = null)
        {
            _shiftTemplateService = shiftTemplateService ?? throw new ArgumentNullException(nameof(shiftTemplateService));
            _errorHandlingService = errorHandlingService;
            _logger = logger;

            Templates = new ObservableCollection<ShiftTemplate>();
            CreateTemplateCommand = new RelayCommand(CreateNewTemplate);
            SaveTemplateCommand = new AsyncRelayCommand(SaveTemplateAsync, CanSaveTemplate);
            DeleteTemplateCommand = new AsyncRelayCommand<ShiftTemplate>(DeleteTemplateAsync);
            EditTemplateCommand = new RelayCommand<ShiftTemplate>(EditTemplate);
            CancelEditCommand = new RelayCommand(CancelEdit, () => _isEditingTemplate);

            _ = LoadTemplatesAsync();
        }

        public ObservableCollection<ShiftTemplate> Templates { get; }

        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        public string? ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        public string? SuccessMessage
        {
            get => _successMessage;
            private set
            {
                if (SetProperty(ref _successMessage, value) && !string.IsNullOrEmpty(value))
                {
                    var messageValue = value;
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(3000).ConfigureAwait(false);
                        if (_successMessage == messageValue)
                        {
                            SuccessMessage = null;
                        }
                    });
                }
            }
        }

        public ShiftTemplate? SelectedTemplate
        {
            get => _selectedTemplate;
            set => SetProperty(ref _selectedTemplate, value);
        }

        public string TemplateName
        {
            get => _templateName;
            set
            {
                if (SetProperty(ref _templateName, value))
                {
                    RaiseCanExecuteChanged(SaveTemplateCommand);
                }
            }
        }

        public TimeSpan? TemplateStartTime
        {
            get => _templateStartTime;
            set
            {
                if (SetProperty(ref _templateStartTime, value))
                {
                    RaiseCanExecuteChanged(SaveTemplateCommand);
                }
            }
        }

        public TimeSpan? TemplateEndTime
        {
            get => _templateEndTime;
            set
            {
                if (SetProperty(ref _templateEndTime, value))
                {
                    RaiseCanExecuteChanged(SaveTemplateCommand);
                }
            }
        }

        public string TemplateCategory
        {
            get => _templateCategory;
            set
            {
                if (SetProperty(ref _templateCategory, value))
                {
                    RaiseCanExecuteChanged(SaveTemplateCommand);
                }
            }
        }

        public bool IsEditingTemplate
        {
            get => _isEditingTemplate;
            private set
            {
                if (SetProperty(ref _isEditingTemplate, value))
                {
                    RaiseCanExecuteChanged(CancelEditCommand);
                }
            }
        }

        public ICommand CreateTemplateCommand { get; }
        public ICommand SaveTemplateCommand { get; }
        public ICommand DeleteTemplateCommand { get; }
        public ICommand EditTemplateCommand { get; }
        public ICommand CancelEditCommand { get; }

        private bool CanSaveTemplate()
        {
            return !string.IsNullOrWhiteSpace(TemplateName) &&
                   TemplateStartTime.HasValue &&
                   TemplateEndTime.HasValue;
        }

        private void CreateNewTemplate()
        {
            SelectedTemplate = null;
            TemplateName = string.Empty;
            TemplateStartTime = null;
            TemplateEndTime = null;
            TemplateCategory = "Дежурство";
            IsEditingTemplate = true;
            ErrorMessage = null;
            SuccessMessage = null;
        }

        private void EditTemplate(ShiftTemplate? template)
        {
            if (template == null)
                return;

            SelectedTemplate = template;
            TemplateName = template.Name;
            TemplateStartTime = template.Start;
            TemplateEndTime = template.End;
            TemplateCategory = template.Category;
            IsEditingTemplate = true;
            ErrorMessage = null;
            SuccessMessage = null;
        }

        private void CancelEdit()
        {
            SelectedTemplate = null;
            TemplateName = string.Empty;
            TemplateStartTime = null;
            TemplateEndTime = null;
            TemplateCategory = "Дежурство";
            IsEditingTemplate = false;
            ErrorMessage = null;
            SuccessMessage = null;
        }

        private async Task SaveTemplateAsync()
        {
            if (!CanSaveTemplate())
                return;

            if (_errorHandlingService != null)
            {
                await _errorHandlingService.HandleAsync(async () =>
                {
                    await SaveTemplateInternalAsync();
                }, "Сохранение шаблона");
            }
            else
            {
                await SaveTemplateInternalAsync();
            }
        }

        private async Task SaveTemplateInternalAsync()
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;
                SuccessMessage = null;

                var template = SelectedTemplate ?? new ShiftTemplate();
                template.Name = TemplateName;
                template.Start = TemplateStartTime!.Value;
                template.End = TemplateEndTime!.Value;
                template.Category = TemplateCategory;

                await _shiftTemplateService.SaveTemplateAsync(template, CancellationToken.None);

                await LoadTemplatesAsync();

                SuccessMessage = SelectedTemplate != null ? "Шаблон успешно обновлен" : "Шаблон успешно создан";
                CancelEdit();
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при сохранении шаблона");
                ErrorMessage = $"Ошибка при сохранении: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task DeleteTemplateAsync(ShiftTemplate? template)
        {
            if (template == null)
                return;

            if (_errorHandlingService != null)
            {
                await _errorHandlingService.HandleAsync(async () =>
                {
                    await DeleteTemplateInternalAsync(template);
                }, "Удаление шаблона");
            }
            else
            {
                await DeleteTemplateInternalAsync(template);
            }
        }

        private async Task DeleteTemplateInternalAsync(ShiftTemplate template)
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;
                SuccessMessage = null;

                await _shiftTemplateService.DeleteTemplateAsync(template.Id, CancellationToken.None);

                await LoadTemplatesAsync();

                SuccessMessage = "Шаблон успешно удален";
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при удалении шаблона");
                ErrorMessage = $"Ошибка при удалении: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadTemplatesAsync()
        {
            try
            {
                IsLoading = true;
                var templates = await _shiftTemplateService.GetAllTemplatesAsync(CancellationToken.None);

                Templates.Clear();
                foreach (var template in templates)
                {
                    Templates.Add(template);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при загрузке шаблонов");
                ErrorMessage = $"Ошибка при загрузке: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void RaiseCanExecuteChanged(ICommand? command)
        {
            if (command == null) return;

            switch (command)
            {
                case RelayCommand relayCommand:
                    relayCommand.RaiseCanExecuteChanged();
                    break;
                case AsyncRelayCommand asyncRelayCommand:
                    asyncRelayCommand.RaiseCanExecuteChanged();
                    break;
                case RelayCommand<ShiftTemplate> relayCommandT:
                    relayCommandT.RaiseCanExecuteChanged();
                    break;
                case AsyncRelayCommand<ShiftTemplate> asyncRelayCommandT:
                    asyncRelayCommandT.RaiseCanExecuteChanged();
                    break;
            }
        }
    }
}

