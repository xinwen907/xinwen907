using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ExpediaShot
{
    public sealed class FlightSegmentInput
    {
        public string Origin { get; set; }
        public string Destination { get; set; }
        public string DepartureDate { get; set; }
    }

    public sealed class SearchOptions
    {
        public int Adults { get; set; }
        public int Children { get; set; }
        public string Cabin { get; set; }
        public string TripType { get; set; }
        public string DepartureDate { get; set; }
        public string ReturnDate { get; set; }
        public string Origin { get; set; }
        public string Destination { get; set; }
        public string ScreenshotCurrency { get; set; }
        public List<FlightSegmentInput> Segments { get; set; }

        public SearchOptions()
        {
            Adults = 1; Children = 0; Cabin = ""; TripType = "Auto";
            ScreenshotCurrency = ""; Segments = new List<FlightSegmentInput>();
        }

        public SearchOptions Snapshot()
        {
            return new SearchOptions {
                Adults = Adults, Children = Children, Cabin = (Cabin ?? "").Trim().ToUpperInvariant(),
                TripType = string.IsNullOrEmpty(TripType) ? "Auto" : TripType,
                DepartureDate = (DepartureDate ?? "").Trim(), ReturnDate = (ReturnDate ?? "").Trim(),
                Origin = (Origin ?? "").Trim().ToUpperInvariant(), Destination = (Destination ?? "").Trim().ToUpperInvariant(),
                ScreenshotCurrency = (ScreenshotCurrency ?? "").Trim().ToUpperInvariant(),
                Segments = (Segments ?? new List<FlightSegmentInput>()).Select(s => s == null ? null : new FlightSegmentInput {
                    Origin = (s.Origin ?? "").Trim().ToUpperInvariant(), Destination = (s.Destination ?? "").Trim().ToUpperInvariant(), DepartureDate = (s.DepartureDate ?? "").Trim()
                }).ToList()
            };
        }
    }
}
