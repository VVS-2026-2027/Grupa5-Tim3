using gosarajevovol3.Data;
using gosarajevovol3.Models;
using gosarajevovol3.ViewModels;
using gosarajevovol2.Models.Enums;
using gosarajevovol3.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gosarajevovol3.Controllers;

public class SmartPlannerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private const int LocationsPerDay = 5;
    private const int CandidateTierSize = 6; // koliko "jednako dobrih" gledamo prije izbora po blizini

    public SmartPlannerController(ApplicationDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true)
            return View("NotRegistered");

        bool isRegistered = _context.RegisteredUsers
            .Any(u => u.Email == User.Identity.Name);
        if (!isRegistered)
            return View("NotRegistered");

        ViewBag.GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"];
        var model = new SmartPlannerInputViewModel();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerirajPlan(SmartPlannerInputViewModel input)
    {
        if (User.Identity?.IsAuthenticated != true)
            return View("NotRegistered");

        bool isRegistered = await _context.RegisteredUsers
            .AnyAsync(u => u.Email == User.Identity.Name);
        if (!isRegistered)
            return View("NotRegistered");
        if (!ModelState.IsValid)
            return View("Index", input);

        if (!input.DatesAreValid)
        {
            ModelState.AddModelError("DepartureDate", "Departure date must be after the arrival date.");
            return View("Index", input);
        }
        var attractions = await _context.Attractions
                    .Include(a => a.Coordinates)
                    .ToListAsync();

        var hospitality = await _context.Hospitality
            .Include(h => h.Coordinates)
            .Where(h => h.HospitalityType == HospitalityType.Restaurant ||
                        h.HospitalityType == HospitalityType.Bars ||
                        h.HospitalityType == HospitalityType.Museums)
            .ToListAsync();

        var events = await _context.Events
            .Include(e => e.Coordinates)
            .ToListAsync();

        var result = new SmartPlannerResultViewModel
        {
            ArrivalDate = input.ArrivalDate,
            DepartureDate = input.DepartureDate,
            NumberOfDays = input.NumberOfDays,
            StartAddress = input.StartAddress,
            StartLat = input.StartLat,
            StartLng = input.StartLng
        };

        result.PlanByDay = GeneratePlan(input, attractions, hospitality, events);

        ViewBag.GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"];

        return View("Result", result);
    }

    private class Candidate
    {
        public PlannerLocationViewModel Vm { get; set; } = null!;
        public int Score { get; set; }
        public double Lat { get; set; }
        public double Lng { get; set; }
        public bool IsAttraction { get; set; }
        public bool IsBar { get; set; }
        public bool IsEvent { get; set; }
        public int SourceId { get; set; }
        public DateTime? EventStart { get; set; }
    }

    internal int GetDailyTypeLimit(string attractionType, SmartPlannerInputViewModel input)
    {
        return attractionType switch
        {
            "Nature" => input.NatureScore >= 4 ? 2 : 1,
            "Historical" => 2,
            "Religious" => 2,
            "Monument" => 2,
            _ => LocationsPerDay
        };
    }

    private Dictionary<int, List<PlannerLocationViewModel>> GeneratePlan(
        SmartPlannerInputViewModel input,
        List<Attraction> attractions,
        List<Hospitality> hospitality,
        List<Event> events)
    {
        var plan = new Dictionary<int, List<PlannerLocationViewModel>>();
        var usedAttractionIds = new HashSet<int>();
        var usedHospitalityIds = new HashSet<int>();
        var usedEventIds = new HashSet<int>();

        int GetAttractionScore(Attraction a) => a.AttractionType switch
        {
            AttractionType.Historical => input.HistoryScore,
            AttractionType.Religious => input.HistoryScore,
            AttractionType.Monument => input.CultureScore,
            AttractionType.Nature => input.NatureScore,
            AttractionType.Other => 3,
            _ => 3
        };

        int GetHospitalityScore(Hospitality h) => h.HospitalityType switch
        {
            HospitalityType.Restaurant => input.FoodScore,
            HospitalityType.Bars => input.NightlifeScore,
            HospitalityType.Museums => input.CultureScore,
            _ => 0
        };

        int GetEventScore(Event e) => e.Type switch
        {
            EventType.Concert => input.NightlifeScore,
            EventType.Theater => input.CultureScore,
            EventType.Movie => input.CultureScore,
            EventType.Festival => Math.Max(input.CultureScore, input.NightlifeScore),
            EventType.Other => 2,
            _ => 2
        };

        Candidate ToAttractionCandidate(Attraction a) => new Candidate
        {
            Score = GetAttractionScore(a),
            Lat = a.Coordinates.Latitude,
            Lng = a.Coordinates.Longitude,
            IsAttraction = true,
            IsBar = false,
            IsEvent = false,
            SourceId = a.Id,
            Vm = new PlannerLocationViewModel
            {
                Name = a.AttractionName,
                Description = a.AttractionDescription,
                ImageUrl = a.PhotoUrl,
                Category = "Attraction",
                Type = a.AttractionType.ToString(),
                Latitude = a.Coordinates.Latitude,
                Longitude = a.Coordinates.Longitude
            }
        };

        Candidate ToHospitalityCandidate(Hospitality h) => new Candidate
        {
            Score = GetHospitalityScore(h),
            Lat = h.Coordinates.Latitude,
            Lng = h.Coordinates.Longitude,
            IsAttraction = false,
            IsBar = h.HospitalityType == HospitalityType.Bars,
            IsEvent = false,
            SourceId = h.Id,
            Vm = new PlannerLocationViewModel
            {
                Name = h.HospitalityName,
                Description = h.HospitalityDescription,
                ImageUrl = h.PhotoUrl,
                Category = "Hospitality",
                Type = h.HospitalityType.ToString(),
                Latitude = h.Coordinates.Latitude,
                Longitude = h.Coordinates.Longitude
            }
        };

        Candidate ToEventCandidate(Event e) => new Candidate
        {
            Score = GetEventScore(e),
            Lat = e.Coordinates.Latitude,
            Lng = e.Coordinates.Longitude,
            IsAttraction = false,
            IsBar = e.Type == EventType.Concert,
            IsEvent = true,
            SourceId = e.Id,
            EventStart = e.StartDate,
            Vm = new PlannerLocationViewModel
            {
                Name = string.IsNullOrEmpty(e.EventNameEn)
    ? e.EventName
    : e.EventNameEn,

                Description = string.IsNullOrEmpty(e.EventDescriptionEn)
    ? e.EventDescription
    : e.EventDescriptionEn,
                ImageUrl = e.PhotoUrl,
                Category = "Event",
                Type = e.Type.ToString(),
                Latitude = e.Coordinates.Latitude,
                Longitude = e.Coordinates.Longitude
            }
        };

        for (int day = 1; day <= input.NumberOfDays; day++)
        {
            var currentDate = input.ArrivalDate.Date.AddDays(day - 1);

            int hospitalitySlots = CalculateHospitalitySlotsRefactored(input);
            int attractionSlots = LocationsPerDay - hospitalitySlots;

            var attrPool = attractions
                .Where(a => !usedAttractionIds.Contains(a.Id))
                .Select(ToAttractionCandidate)
                .OrderByDescending(c => c.Score)
                .ThenBy(_ => Guid.NewGuid())
                .ToList();

            var barPool = hospitality
                .Where(h => !usedHospitalityIds.Contains(h.Id) &&
                            h.HospitalityType == HospitalityType.Bars)
                .Select(ToHospitalityCandidate)
                .OrderByDescending(c => c.Score)
                .ThenBy(_ => Guid.NewGuid())
                .ToList();

            var hospPool = hospitality
                .Where(h => !usedHospitalityIds.Contains(h.Id) &&
                            h.HospitalityType != HospitalityType.Bars)
                .Select(ToHospitalityCandidate)
                .OrderByDescending(c => c.Score)
                .ThenBy(_ => Guid.NewGuid())
                .ToList();

            var eventPool = events
                .Where(e => !usedEventIds.Contains(e.Id) &&
                            e.StartDate.Date <= currentDate &&
                            e.EndDate.Date >= currentDate &&
                            GetEventScore(e) >= 3)
                .Select(ToEventCandidate)
                .OrderByDescending(c => c.Score)
                .ThenBy(c => c.EventStart)
                .ToList();

            var dayLocations = new List<PlannerLocationViewModel>();
            double? lastLat = null;
            double? lastLng = null;
            var typeCountToday = new Dictionary<string, int>();

            bool IsOverTypeLimit(Candidate c)
            {
                return typeCountToday.GetValueOrDefault(c.Vm.Type, 0) >=
                       GetDailyTypeLimit(c.Vm.Type, input);
            }

            Candidate? PickNext(List<Candidate> pool, bool respectTypeLimit = true)
            {
                if (pool.Count == 0)
                    return null;

                var available = respectTypeLimit
                    ? pool.Where(c => !IsOverTypeLimit(c)).ToList()
                    : pool.ToList();

                if (available.Count == 0)
                    return null;

                if (lastLat == null || lastLng == null)
                    return available[0];

                var tier = available.Take(CandidateTierSize).ToList();

                return tier
                    .OrderBy(c => Haversine(lastLat.Value, lastLng.Value, c.Lat, c.Lng))
                    .First();
            }

            void Commit(Candidate c)
            {
                dayLocations.Add(c.Vm);

                lastLat = c.Lat;
                lastLng = c.Lng;

                if (c.IsEvent)
                    usedEventIds.Add(c.SourceId);
                else if (c.IsAttraction)
                    usedAttractionIds.Add(c.SourceId);
                else
                    usedHospitalityIds.Add(c.SourceId);

                attrPool.RemoveAll(x => x.SourceId == c.SourceId && x.IsAttraction);
                hospPool.RemoveAll(x => x.SourceId == c.SourceId && !x.IsAttraction && !x.IsEvent);
                barPool.RemoveAll(x => x.SourceId == c.SourceId && !x.IsAttraction && !x.IsEvent);
                eventPool.RemoveAll(x => x.SourceId == c.SourceId && x.IsEvent);

                var t = c.Vm.Type;
                typeCountToday[t] = typeCountToday.GetValueOrDefault(t, 0) + 1;
            }

            Candidate? todaysEvent = PickNext(eventPool, respectTypeLimit: false);

            bool addBarToday = input.NightlifeScore >= 2 && barPool.Count > 0;

            if (todaysEvent != null && todaysEvent.IsBar && input.NightlifeScore < 5)
                addBarToday = false;

            int reservedEventSlot = todaysEvent != null ? 1 : 0;
            int reservedBarSlot = addBarToday ? 1 : 0;

            var anchor = PickNext(attrPool) ?? PickNext(hospPool);
            if (anchor != null)
                Commit(anchor);

            int attrFilled = anchor != null && anchor.IsAttraction ? 1 : 0;
            int hospFilled = anchor != null && !anchor.IsAttraction ? 1 : 0;

            int regularHospSlots = addBarToday ? hospitalitySlots - 1 : hospitalitySlots;
            if (regularHospSlots < 0)
                regularHospSlots = 0;

            while (dayLocations.Count < LocationsPerDay - reservedEventSlot - reservedBarSlot)
            {
                bool needAttraction = attrFilled < attractionSlots && attrPool.Count > 0;
                bool needHospitality = hospFilled < regularHospSlots && hospPool.Count > 0;

                Candidate? next = null;

                if (needAttraction && needHospitality)
                {
                    var bestA = PickNext(attrPool);
                    var bestH = PickNext(hospPool);

                    double dA = bestA != null && lastLat != null && lastLng != null
                        ? Haversine(lastLat.Value, lastLng.Value, bestA.Lat, bestA.Lng)
                        : double.MaxValue;

                    double dH = bestH != null && lastLat != null && lastLng != null
                        ? Haversine(lastLat.Value, lastLng.Value, bestH.Lat, bestH.Lng)
                        : double.MaxValue;

                    next = dA <= dH ? bestA : bestH;
                }
                else if (needAttraction)
                {
                    next = PickNext(attrPool);
                }
                else if (needHospitality)
                {
                    next = PickNext(hospPool);
                }
                else
                {
                    next = PickNext(attrPool, respectTypeLimit: false)
                        ?? PickNext(hospPool, respectTypeLimit: false);
                }

                if (next == null)
                    break;

                Commit(next);

                if (next.IsAttraction)
                    attrFilled++;
                else
                    hospFilled++;
            }

            if (addBarToday)
            {
                var bar = PickNext(barPool, respectTypeLimit: false);
                if (bar != null)
                    Commit(bar);
            }

            if (todaysEvent != null && !usedEventIds.Contains(todaysEvent.SourceId))
            {
                int hour = todaysEvent.EventStart?.Hour ?? 20;

                if (hour == 0)
                    hour = 20;

                int position;

                if (hour < 12)
                    position = 0;
                else if (hour < 17)
                    position = Math.Min(2, dayLocations.Count);
                else
                    position = Math.Min(4, dayLocations.Count);

                if (dayLocations.Count >= LocationsPerDay)
                {
                    if (position < dayLocations.Count)
                        dayLocations.RemoveAt(position);
                    else
                        dayLocations.RemoveAt(dayLocations.Count - 1);
                }

                dayLocations.Insert(position, todaysEvent.Vm);
                usedEventIds.Add(todaysEvent.SourceId);
            }
            plan[day] = dayLocations;
        }
            return plan;
    }

    internal int CalculateHospitalitySlots(SmartPlannerInputViewModel input)
    {
        ArgumentNullException.ThrowIfNull(input);

        // Pocetna prosirena verzija: validacija i odvojeni prolazi kroz ocjene.
        var scores = new List<int>
        {
            input.HistoryScore,
            input.NatureScore,
            input.CultureScore,
            input.FoodScore,
            input.NightlifeScore
        };

        for (int i = 0; i < scores.Count; i++)
        {
            if (scores[i] < 1 || scores[i] > 5)
                throw new ArgumentOutOfRangeException(nameof(input), "Ocjene moraju biti od 1 do 5.");
        }

        int totalScore = scores.Sum();
        int hospitalityScore = 0;
        for (int i = 0; i < scores.Count; i++)
        {
            if (i == 3)
                hospitalityScore += scores[i];
            else if (i == 4)
                hospitalityScore += scores[i];
        }

        int slots = (int)Math.Round((double)hospitalityScore / totalScore * LocationsPerDay);
        if (slots > 3)
            return 3;
        return Math.Max(1, slots);
    }


    // Code Tuning 1: validacija i racunanje zbirova u jednom prolazu.
    internal int CalculateHospitalitySlots1(SmartPlannerInputViewModel input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var scores = new List<int>
        {
            input.HistoryScore,
            input.NatureScore,
            input.CultureScore,
            input.FoodScore,
            input.NightlifeScore
        };

        int totalScore = 0;
        int hospitalityScore = 0;

        for (int i = 0; i < scores.Count; i++)
        {
            int score = scores[i];

            if (score < 1 || score > 5)
                throw new ArgumentOutOfRangeException(
                    nameof(input), "Ocjene moraju biti od 1 do 5.");

            totalScore += score;

            if (i == 3)
                hospitalityScore += score;
            else if (i == 4)
                hospitalityScore += score;
        }

        int slots = (int)Math.Round(
            (double)hospitalityScore / totalScore * LocationsPerDay);

        if (slots > 3)
            return 3;

        return Math.Max(1, slots);
    }

    // Code Tuning 2: niz int[] umjesto List<int>.
    internal int CalculateHospitalitySlots2(SmartPlannerInputViewModel input)
    {
        ArgumentNullException.ThrowIfNull(input);

        int[] scores =
        {
            input.HistoryScore,
            input.NatureScore,
            input.CultureScore,
            input.FoodScore,
            input.NightlifeScore
        };

        int totalScore = 0;
        int hospitalityScore = 0;

        for (int i = 0; i < scores.Length; i++)
        {
            int score = scores[i];

            if (score < 1 || score > 5)
                throw new ArgumentOutOfRangeException(
                    nameof(input), "Ocjene moraju biti od 1 do 5.");

            totalScore += score;

            if (i == 3)
                hospitalityScore += score;
            else if (i == 4)
                hospitalityScore += score;
        }

        int slots = (int)Math.Round(
            (double)hospitalityScore / totalScore * LocationsPerDay);

        if (slots > 3)
            return 3;

        return Math.Max(1, slots);
    }

    // Code Tuning 3: stackalloc i Span<int> umjesto heap niza.
    internal int CalculateHospitalitySlots3(SmartPlannerInputViewModel input)
    {
        ArgumentNullException.ThrowIfNull(input);

        Span<int> scores = stackalloc int[]
        {
            input.HistoryScore,
            input.NatureScore,
            input.CultureScore,
            input.FoodScore,
            input.NightlifeScore
        };

        int totalScore = 0;
        int hospitalityScore = 0;

        for (int i = 0; i < scores.Length; i++)
        {
            int score = scores[i];

            if (score < 1 || score > 5)
                throw new ArgumentOutOfRangeException(
                    nameof(input), "Ocjene moraju biti od 1 do 5.");

            totalScore += score;

            if (i == 3)
                hospitalityScore += score;
            else if (i == 4)
                hospitalityScore += score;
        }

        int slots = (int)Math.Round(
            (double)hospitalityScore / totalScore * LocationsPerDay);

        if (slots > 3)
            return 3;

        return Math.Max(1, slots);
    }

    // Refaktoring: izdvajanje sabiranja i validacije,
    // imenovane konstante i jednostavniji uslovi.
    internal int CalculateHospitalitySlotsRefactored(
        SmartPlannerInputViewModel input)
    {
        ArgumentNullException.ThrowIfNull(input);

        const int MinSlots = 1;
        const int MaxSlots = 3;

        ReadOnlySpan<int> scores = stackalloc int[]
        {
            input.HistoryScore,
            input.NatureScore,
            input.CultureScore,
            input.FoodScore,
            input.NightlifeScore
        };

        int totalScore = SumAndValidateScores(
            scores, nameof(input), out int hospitalityScore);

        int slots = (int)Math.Round(
            (double)hospitalityScore / totalScore * LocationsPerDay);

        return Math.Clamp(slots, MinSlots, MaxSlots);
    }

    // Extract Method: validacija i sabiranje ocjena.
    private static int SumAndValidateScores(
        ReadOnlySpan<int> scores,
        string parameterName,
        out int hospitalityScore)
    {
        const int MinScore = 1;
        const int MaxScore = 5;
        const int FirstHospitalityIndex = 3;

        int totalScore = 0;
        hospitalityScore = 0;

        for (int i = 0; i < scores.Length; i++)
        {
            int score = scores[i];

            if (score < MinScore || score > MaxScore)
                throw new ArgumentOutOfRangeException(
                    parameterName, "Ocjene moraju biti od 1 do 5.");

            totalScore += score;

            if (i >= FirstHospitalityIndex)
                hospitalityScore += score;
        }

        return totalScore;
    }

    internal static double Haversine(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000.0;

        double dLat = (lat2 - lat1) * Math.PI / 180.0;
        double dLon = (lon2 - lon1) * Math.PI / 180.0;

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(lat1 * Math.PI / 180.0) *
                   Math.Cos(lat2 * Math.PI / 180.0) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return R * c;
    }

    internal static double HaversineRuta(
        IReadOnlyList<(double Lat, double Lon)> tacke,
        double maxSegmentMetara)
    {
        if (tacke == null || tacke.Count < 2)
            return 0;

        const double R = 6371000.0;
        double ukupno = 0;

        for (int i = 1; i < tacke.Count; i++)
        {
            double lat1 = tacke[i - 1].Lat;
            double lon1 = tacke[i - 1].Lon;
            double lat2 = tacke[i].Lat;
            double lon2 = tacke[i].Lon;

            if (Math.Abs(lat1) > 90 || Math.Abs(lat2) > 90)
                continue;

            if (Math.Abs(lon1) > 180 || Math.Abs(lon2) > 180)
                continue;

            double dLat = (lat2 - lat1) * Math.PI / 180.0;
            double dLon = (lon2 - lon1) * Math.PI / 180.0;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                       + Math.Cos(lat1 * Math.PI / 180.0)
                       * Math.Cos(lat2 * Math.PI / 180.0)
                       * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            double d = R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            if (maxSegmentMetara > 0 && d > maxSegmentMetara)
                ukupno += maxSegmentMetara;
            else if (d > 0)
                ukupno += d;
        }

        return ukupno;
    }

    // VVS projekat II, tuning 1: radijani i Cos(sirine) se racunaju jednom po tacki, prije petlje segmenata.
    internal static double HaversineRuta2(
        IReadOnlyList<(double Lat, double Lon)> tacke,
        double maxSegmentMetara)
    {
        if (tacke == null || tacke.Count < 2)
            return 0;

        int n = tacke.Count;
        var latRad = new double[n];
        var lonRad = new double[n];
        var cosLat = new double[n];
        for (int i = 0; i < n; i++)
        {
            latRad[i] = tacke[i].Lat * Math.PI / 180.0;
            lonRad[i] = tacke[i].Lon * Math.PI / 180.0;
            cosLat[i] = Math.Cos(latRad[i]);
        }

        const double R = 6371000.0;
        double ukupno = 0;

        for (int i = 1; i < n; i++)
        {
            double lat1 = tacke[i - 1].Lat;
            double lon1 = tacke[i - 1].Lon;
            double lat2 = tacke[i].Lat;
            double lon2 = tacke[i].Lon;

            if (Math.Abs(lat1) > 90 || Math.Abs(lat2) > 90)
                continue;

            if (Math.Abs(lon1) > 180 || Math.Abs(lon2) > 180)
                continue;

            double dLat = latRad[i] - latRad[i - 1];
            double dLon = lonRad[i] - lonRad[i - 1];
            double sinDLat = Math.Sin(dLat / 2);
            double sinDLon = Math.Sin(dLon / 2);
            double a = sinDLat * sinDLat
                       + cosLat[i - 1] * cosLat[i] * sinDLon * sinDLon;
            double d = R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            if (maxSegmentMetara > 0 && d > maxSegmentMetara)
                ukupno += maxSegmentMetara;
            else if (d > 0)
                ukupno += d;
        }

        return ukupno;
    }

    // VVS projekat II, tuning 2: umjesto liste tupleova koriste se dva niza double[].
    // Radijani i Cos(sirine) se i dalje racunaju jednom po tacki, kao u HaversineRuta2.
    internal static double HaversineRuta3(
        double[] lat,
        double[] lon,
        double maxSegmentMetara)
    {
        if (lat == null || lon == null || lat.Length < 2 || lon.Length != lat.Length)
            return 0;

        int n = lat.Length;
        var latRad = new double[n];
        var lonRad = new double[n];
        var cosLat = new double[n];
        for (int i = 0; i < n; i++)
        {
            latRad[i] = lat[i] * Math.PI / 180.0;
            lonRad[i] = lon[i] * Math.PI / 180.0;
            cosLat[i] = Math.Cos(latRad[i]);
        }

        const double R = 6371000.0;
        double ukupno = 0;

        for (int i = 1; i < n; i++)
        {
            double lat1 = lat[i - 1];
            double lon1 = lon[i - 1];
            double lat2 = lat[i];
            double lon2 = lon[i];

            if (Math.Abs(lat1) > 90 || Math.Abs(lat2) > 90)
                continue;

            if (Math.Abs(lon1) > 180 || Math.Abs(lon2) > 180)
                continue;

            double dLat = latRad[i] - latRad[i - 1];
            double dLon = lonRad[i] - lonRad[i - 1];
            double sinDLat = Math.Sin(dLat / 2);
            double sinDLon = Math.Sin(dLon / 2);
            double a = sinDLat * sinDLat
                       + cosLat[i - 1] * cosLat[i] * sinDLon * sinDLon;
            double d = R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            if (maxSegmentMetara > 0 && d > maxSegmentMetara)
                ukupno += maxSegmentMetara;
            else if (d > 0)
                ukupno += d;
        }

        return ukupno;
    }

    // VVS projekat II, tuning 3: pomocni nizovi idu na stog preko stackalloc i Span<double>.
    // Sinus i kosinus racunaju se jednim pozivom Math.SinCos.
    // Za rute duze od 2048 tacaka nizovi ostaju na heapu, da stog ne pukne.
    internal static double HaversineRuta4(
        double[] lat,
        double[] lon,
        double maxSegmentMetara)
    {
        if (lat == null || lon == null || lat.Length < 2 || lon.Length != lat.Length)
            return 0;

        int n = lat.Length;
        const int MaxStackTacka = 2048;

        // Ternarni oblik je potreban: stackalloc ne smije ici u Span koji je deklarisan prije if-a.
        Span<double> latRad = n <= MaxStackTacka ? stackalloc double[n] : new double[n];
        Span<double> lonRad = n <= MaxStackTacka ? stackalloc double[n] : new double[n];
        Span<double> cosLat = n <= MaxStackTacka ? stackalloc double[n] : new double[n];

        for (int i = 0; i < n; i++)
        {
            latRad[i] = lat[i] * Math.PI / 180.0;
            lonRad[i] = lon[i] * Math.PI / 180.0;
            (_, cosLat[i]) = Math.SinCos(latRad[i]);
        }

        const double R = 6371000.0;
        double ukupno = 0;

        for (int i = 1; i < n; i++)
        {
            double lat1 = lat[i - 1];
            double lon1 = lon[i - 1];
            double lat2 = lat[i];
            double lon2 = lon[i];

            if (Math.Abs(lat1) > 90 || Math.Abs(lat2) > 90)
                continue;

            if (Math.Abs(lon1) > 180 || Math.Abs(lon2) > 180)
                continue;

            double dLat = latRad[i] - latRad[i - 1];
            double dLon = lonRad[i] - lonRad[i - 1];
            (double sinDLat, _) = Math.SinCos(dLat / 2);
            (double sinDLon, _) = Math.SinCos(dLon / 2);
            double a = sinDLat * sinDLat
                       + cosLat[i - 1] * cosLat[i] * sinDLon * sinDLon;
            double d = R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            if (maxSegmentMetara > 0 && d > maxSegmentMetara)
                ukupno += maxSegmentMetara;
            else if (d > 0)
                ukupno += d;
        }

        return ukupno;
    }

    private const double ZemljinPoluprecnikMetara = 6371000.0;
    private const double StepenURadijan = Math.PI / 180.0;
    private const double NajvecaSirina = 90;
    private const double NajvecaDuzina = 180;
    private const int NajviseTacakaNaStogu = 2048;

    // Refaktoring tunirane HaversineRuta4: konstante, izdvojene metode i imenovani uslovi.
    // Ponasanje ostaje isto, ukljucujuci stackalloc za rute do 2048 tacaka.
    internal static double HaversineRutaRefactored(
        double[] lat,
        double[] lon,
        double maxSegmentMetara)
    {
        if (UlazNijeIspravan(lat, lon))
            return 0;

        int brojTacaka = lat.Length;
        Span<double> latRad = brojTacaka <= NajviseTacakaNaStogu ? stackalloc double[brojTacaka] : new double[brojTacaka];
        Span<double> lonRad = brojTacaka <= NajviseTacakaNaStogu ? stackalloc double[brojTacaka] : new double[brojTacaka];
        Span<double> cosLat = brojTacaka <= NajviseTacakaNaStogu ? stackalloc double[brojTacaka] : new double[brojTacaka];
        PopuniRadijane(lat, lon, latRad, lonRad, cosLat);

        double ukupno = 0;
        for (int i = 1; i < brojTacaka; i++)
        {
            if (!SegmentJeIspravan(lat[i - 1], lon[i - 1], lat[i], lon[i]))
                continue;

            double duzinaMetara = DuzinaSegmentaMetara(
                latRad[i - 1], lonRad[i - 1], cosLat[i - 1],
                latRad[i], lonRad[i], cosLat[i]);
            ukupno = DodajSegment(ukupno, duzinaMetara, maxSegmentMetara);
        }

        return ukupno;
    }

    // Move a complex boolean expression into a well-named boolean function.
    private static bool UlazNijeIspravan(double[] lat, double[] lon)
        => lat == null || lon == null || lat.Length < 2 || lon.Length != lat.Length;

    // Extract Method: priprema radijana i kosinusa sirine.
    private static void PopuniRadijane(
        double[] lat,
        double[] lon,
        Span<double> latRad,
        Span<double> lonRad,
        Span<double> cosLat)
    {
        for (int i = 0; i < lat.Length; i++)
        {
            latRad[i] = lat[i] * StepenURadijan;
            lonRad[i] = lon[i] * StepenURadijan;
            (_, cosLat[i]) = Math.SinCos(latRad[i]);
        }
    }

    // Move a complex boolean expression into a well-named boolean function.
    private static bool SegmentJeIspravan(double lat1, double lon1, double lat2, double lon2)
    {
        if (Math.Abs(lat1) > NajvecaSirina || Math.Abs(lat2) > NajvecaSirina)
            return false;

        if (Math.Abs(lon1) > NajvecaDuzina || Math.Abs(lon2) > NajvecaDuzina)
            return false;

        return true;
    }

    // Extract Method: Haversine formula za jedan segment.
    private static double DuzinaSegmentaMetara(
        double lat1Rad,
        double lon1Rad,
        double cosLat1,
        double lat2Rad,
        double lon2Rad,
        double cosLat2)
    {
        double dLat = lat2Rad - lat1Rad;
        double dLon = lon2Rad - lon1Rad;
        (double sinDLat, _) = Math.SinCos(dLat / 2);
        (double sinDLon, _) = Math.SinCos(dLon / 2);
        double a = sinDLat * sinDLat + cosLat1 * cosLat2 * sinDLon * sinDLon;
        return ZemljinPoluprecnikMetara * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    // Extract Method: odluka koliko od segmenta ulazi u zbir.
    private static double DodajSegment(double ukupno, double duzinaMetara, double maxSegmentMetara)
    {
        if (maxSegmentMetara > 0 && duzinaMetara > maxSegmentMetara)
            return ukupno + maxSegmentMetara;

        if (duzinaMetara > 0)
            return ukupno + duzinaMetara;

        return ukupno;
    }
}
