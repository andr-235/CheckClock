using CheckClock.Models;
using CheckClock.Services;
using CheckClock.ViewModels;
using Moq;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Tests.ViewModels;

public class MainViewModelTests
{
    private readonly Mock<IWorkEntryService> _workEntryServiceMock;
    private readonly Mock<IWorkEntryValidationService> _validationServiceMock;
    private readonly Mock<IDateService> _dateServiceMock;
    private readonly Mock<IExportService> _exportServiceMock;
    private readonly Mock<IErrorHandlingService> _errorHandlingServiceMock;
    private readonly Mock<ILogger<MainViewModel>> _loggerMock;
    private readonly MainViewModel _viewModel;

    public MainViewModelTests()
    {
        _workEntryServiceMock = new Mock<IWorkEntryService>();
        _validationServiceMock = new Mock<IWorkEntryValidationService>();
        _dateServiceMock = new Mock<IDateService>();
        _exportServiceMock = new Mock<IExportService>();
        _errorHandlingServiceMock = new Mock<IErrorHandlingService>();
        _loggerMock = new Mock<ILogger<MainViewModel>>();

        _validationServiceMock.Setup(v => v.IsTimeRangeValid(It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>()))
            .Returns<TimeSpan, TimeSpan>((start, end) => end > start && (end - start) <= TimeSpan.FromHours(24));
        _validationServiceMock.Setup(v => v.IsDateValid(It.IsAny<DateTime>()))
            .Returns<DateTime>(date => date <= DateTime.Today);
        _validationServiceMock.Setup(v => v.HasTimeOverlapAsync(It.IsAny<DateTime>(), It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _workEntryServiceMock.Setup(s => s.GetEntriesByDateAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<WorkEntry>());

        _dateServiceMock.Setup(s => s.GetDatesWithEntriesAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<DateTime>());

        _viewModel = new MainViewModel(
            _workEntryServiceMock.Object,
            _validationServiceMock.Object,
            _dateServiceMock.Object,
            _errorHandlingServiceMock.Object,
            _loggerMock.Object,
            _exportServiceMock.Object);
    }

    [Fact]
    public void SelectedDate_ShouldLoadEntries_WhenChanged()
    {
        var newDate = DateTime.Today.AddDays(-1);
        var entries = new List<WorkEntry>();

        _workEntryServiceMock.Setup(r => r.GetEntriesByDateAsync(newDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries);

        _viewModel.SelectedDate = newDate;

        Assert.Equal(newDate.Date, _viewModel.SelectedDate.Date);
    }

    [Fact]
    public void CanSave_ShouldReturnFalse_WhenStartTimeIsNull()
    {
        _viewModel.StartTime = null;
        _viewModel.EndTime = TimeSpan.FromHours(17);

        var canSave = ((RelayCommand)_viewModel.SaveCommand).CanExecute(null);
        Assert.False(canSave);
    }

    [Fact]
    public void CanSave_ShouldReturnFalse_WhenEndTimeIsBeforeStartTime()
    {
        _viewModel.StartTime = TimeSpan.FromHours(17);
        _viewModel.EndTime = TimeSpan.FromHours(9);

        _validationServiceMock.Setup(v => v.IsTimeRangeValid(It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>()))
            .Returns(false);

        var canSave = ((RelayCommand)_viewModel.SaveCommand).CanExecute(null);
        Assert.False(canSave);
    }

    [Fact]
    public void CanSave_ShouldReturnTrue_WhenTimesAreValid()
    {
        _viewModel.SelectedDate = DateTime.Today;
        _viewModel.StartTime = TimeSpan.FromHours(9);
        _viewModel.EndTime = TimeSpan.FromHours(17);

        var canSave = ((RelayCommand)_viewModel.SaveCommand).CanExecute(null);
        Assert.True(canSave);
    }

    [Fact]
    public void SaveCommand_ShouldBeExecutable_WhenValid()
    {
        _viewModel.SelectedDate = DateTime.Today;
        _viewModel.StartTime = TimeSpan.FromHours(9);
        _viewModel.EndTime = TimeSpan.FromHours(17);
        _viewModel.Note = "Test";

        var canExecute = ((RelayCommand)_viewModel.SaveCommand).CanExecute(null);
        Assert.True(canExecute);
    }

    [Fact]
    public void SaveEntryAsync_ShouldCallService_WhenValid()
    {
        _viewModel.SelectedDate = DateTime.Today;
        _viewModel.StartTime = TimeSpan.FromHours(9);
        _viewModel.EndTime = TimeSpan.FromHours(17);

        var entry = new WorkEntry
        {
            Date = DateTime.Today,
            Start = TimeSpan.FromHours(9),
            End = TimeSpan.FromHours(17)
        };

        _workEntryServiceMock.Setup(s => s.SaveEntryAsync(It.IsAny<WorkEntry>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(entry);

        _viewModel.SaveCommand.Execute(null);

        System.Threading.Thread.Sleep(100);

        _workEntryServiceMock.Verify(s => s.SaveEntryAsync(It.IsAny<WorkEntry>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void EditEntry_ShouldSetProperties_WhenCalled()
    {
        var entry = new WorkEntry
        {
            Id = Guid.NewGuid(),
            Date = DateTime.Today,
            Start = TimeSpan.FromHours(9),
            End = TimeSpan.FromHours(17),
            Note = "Test note"
        };

        _viewModel.EditEntryCommand.Execute(entry);

        Assert.Equal(entry.Start, _viewModel.StartTime);
        Assert.Equal(entry.End, _viewModel.EndTime);
        Assert.Equal(entry.Note, _viewModel.Note);
        Assert.True(_viewModel.IsEditing);
    }

    [Fact]
    public void CancelEdit_ShouldClearProperties_WhenCalled()
    {
        _viewModel.StartTime = TimeSpan.FromHours(9);
        _viewModel.EndTime = TimeSpan.FromHours(17);
        _viewModel.Note = "Test";

        _viewModel.CancelEditCommand.Execute(null);

        Assert.Null(_viewModel.StartTime);
        Assert.Null(_viewModel.EndTime);
        Assert.Null(_viewModel.Note);
        Assert.False(_viewModel.IsEditing);
    }
}

