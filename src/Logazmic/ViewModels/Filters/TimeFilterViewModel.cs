using System;
using Caliburn.Micro;
using Logazmic.Core.Filters;
using Logazmic.Utils;
using Logazmic.ViewModels.Events;

namespace Logazmic.ViewModels.Filters
{
    public class TimeFilterViewModel : PropertyChangedBase
    {
        private readonly LogPaneServices _logPaneServices;
        private readonly FiltersProfile _filtersProfile;
        private string _startTime;
        private string _endTime;
        private DateTime? _availableStart;
        private DateTime? _availableEnd;
        private bool _utcTime = true;
        private bool _showErrors;
        private readonly TimeZoneInfo _localTimeZone;

        public TimeFilterViewModel(LogPaneServices logPaneServices, FiltersProfile filtersProfile, TimeZoneInfo localTimeZone = null)
        {
            _logPaneServices = logPaneServices;
            _filtersProfile = filtersProfile;
            _localTimeZone = localTimeZone ?? TimeZoneInfo.Local;
            UpdateFilters();
        }

        public DateTime? StartSuggestion => ToDisplayTime(_availableStart);
        public DateTime? EndSuggestion => ToDisplayTime(_availableEnd);
        public string StartWatermark => StartSuggestion.HasValue ? "From: " + DateTimeInput.FormatValue(StartSuggestion) : "From";
        public string EndWatermark => EndSuggestion.HasValue ? "To: " + DateTimeInput.FormatValue(EndSuggestion) : "To";

        public string StartTime
        {
            get => _startTime;
            set
            {
                _startTime = DateTimeInput.ApplyMask(value);
                HideErrors();
                Apply();
            }
        }

        public string EndTime
        {
            get => _endTime;
            set
            {
                _endTime = DateTimeInput.ApplyMask(value);
                HideErrors();
                Apply();
            }
        }

        public string Error { get; private set; }
        public bool HasError => _showErrors && !string.IsNullOrEmpty(Error);
        public DateTime? StartBoundary => DateTimeInput.TryParse(StartTime, out var value) ? value : null;
        public DateTime? EndBoundary => DateTimeInput.TryParse(EndTime, out var value) ? value : null;

        public void Validate()
        {
            Apply();
            _showErrors = true;
            NotifyOfPropertyChange(nameof(HasError));
        }

        public void UpdateFilters()
        {
            UpdateDisplayedRange();
        }

        public void SetUtcTime(bool utcTime)
        {
            if (_utcTime == utcTime)
                return;

            _utcTime = utcTime;
            UpdateDisplayedRange();
        }

        private void UpdateDisplayedRange()
        {
            _startTime = DateTimeInput.FormatValue(ToDisplayTime(_filtersProfile.StartTime));
            _endTime = DateTimeInput.FormatValue(ToDisplayTime(_filtersProfile.EndTime));
            Error = null;
            NotifyOfPropertyChange(nameof(StartTime));
            NotifyOfPropertyChange(nameof(EndTime));
            NotifyOfPropertyChange(nameof(StartBoundary));
            NotifyOfPropertyChange(nameof(EndBoundary));
            NotifyAvailableRange(true, true);
        }

        // Loaded data only updates suggestions. Only text entered by the user filters arrivals.
        public void IncludeRange(DateTime start, DateTime end)
        {
            var startChanged = !_availableStart.HasValue || start < _availableStart.Value;
            var endChanged = !_availableEnd.HasValue || end > _availableEnd.Value;
            if (!startChanged && !endChanged)
                return;

            if (startChanged)
                _availableStart = start;
            if (endChanged)
                _availableEnd = end;
            NotifyAvailableRange(startChanged, endChanged);
        }

        public void ClearAvailableRange()
        {
            var startChanged = _availableStart.HasValue;
            var endChanged = _availableEnd.HasValue;
            _availableStart = null;
            _availableEnd = null;
            NotifyAvailableRange(startChanged, endChanged);
        }

        private void NotifyAvailableRange(bool startChanged, bool endChanged)
        {
            if (startChanged)
            {
                NotifyOfPropertyChange(nameof(StartSuggestion));
                NotifyOfPropertyChange(nameof(StartWatermark));
            }
            if (endChanged)
            {
                NotifyOfPropertyChange(nameof(EndSuggestion));
                NotifyOfPropertyChange(nameof(EndWatermark));
            }
        }

        private void Apply()
        {
            if (!DateTimeInput.TryParse(StartTime, out var startTime) || !DateTimeInput.TryParse(EndTime, out var endTime))
            {
                Error = "Use " + DateTimeInput.Format + " (optional fractional seconds). Previous range remains active.";
                return;
            }

            if (startTime.HasValue && endTime.HasValue && startTime > endTime)
            {
                Error = "Start must not be after end. Previous range remains active.";
                return;
            }

            try
            {
                startTime = ToStoredTime(startTime);
                endTime = ToStoredTime(endTime);
            }
            catch (ArgumentException)
            {
                Error = "This local time does not exist due to a daylight saving time transition. Previous range remains active.";
                return;
            }

            Error = null;
            if (_filtersProfile.StartTime == startTime && _filtersProfile.EndTime == endTime)
                return;

            _filtersProfile.StartTime = startTime;
            _filtersProfile.EndTime = endTime;
            _logPaneServices.EventAggregator.PublishOnCurrentThread(RefreshEvent.Partial);
        }

        private void HideErrors()
        {
            if (!_showErrors)
                return;

            _showErrors = false;
            NotifyOfPropertyChange(nameof(HasError));
        }

        private DateTime? ToDisplayTime(DateTime? value)
        {
            if (!value.HasValue || _utcTime || value.Value.Kind == DateTimeKind.Local)
                return value;

            // The log UI treats Unspecified timestamps as UTC in ToLocalTime().
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc), _localTimeZone);
        }

        private DateTime? ToStoredTime(DateTime? value)
        {
            if (!value.HasValue)
                return null;

            var kind = _availableStart?.Kind ?? _filtersProfile.StartTime?.Kind
                ?? _filtersProfile.EndTime?.Kind ?? DateTimeKind.Unspecified;
            if (_utcTime || kind == DateTimeKind.Local)
                return DateTime.SpecifyKind(value.Value, kind);

            var utc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified), _localTimeZone);
            return DateTime.SpecifyKind(utc, kind);
        }
    }
}
