using System;
using System.Collections.Generic;

namespace RaceTech.Services
{
    public sealed class DashboardSnapshot
    {
        public int TotalInstruments { get; set; }
        public int ActiveDimensions { get; set; }
        public int TotalCustomers { get; set; }
        public int CalibrationsCompleted { get; set; }
        public int DueSoonInstruments { get; set; }
        public int OverdueInstruments { get; set; }
        public double? OverallPassRate { get; set; }
        public List<NamedCount> InstrumentsByDimension { get; set; } = new List<NamedCount>();
        public List<NamedCount> CalibrationsByDimension { get; set; } = new List<NamedCount>();
        public List<NamedCount> PassFailDistribution { get; set; } = new List<NamedCount>();
        public List<NamedCount> DueStatusDistribution { get; set; } = new List<NamedCount>();
        public List<DashboardActivityItem> RecentCalibrations { get; set; } = new List<DashboardActivityItem>();
    }

    public sealed class NamedCount
    {
        public string Name { get; set; }
        public int Count { get; set; }
        public string Color { get; set; }
    }

    public sealed class DashboardActivityItem
    {
        public string Kind { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public DateTime Date { get; set; }
        public string PassFail { get; set; }
        public string Url { get; set; }
        public string CreatedBy { get; set; }
    }
}
