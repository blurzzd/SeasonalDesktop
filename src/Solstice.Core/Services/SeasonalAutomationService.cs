using Solstice.Core.Models;

namespace Solstice.Core.Services;

public sealed class SeasonalAutomationService
{
    public SeasonType ResolveSeason(DateTime date, SeasonalAutomationConfig config)
    {
        int m = date.Month;
        if (IsMonthInRange(m, config.WinterStartMonth, config.SpringStartMonth))
            return SeasonType.Winter;
        if (IsMonthInRange(m, config.SpringStartMonth, config.SummerStartMonth))
            return SeasonType.Spring;
        if (IsMonthInRange(m, config.SummerStartMonth, config.AutumnStartMonth))
            return SeasonType.Summer;
        return SeasonType.Autumn;
    }

    public bool IsChristmasSeason(DateTime date, SeasonalAutomationConfig config)
    {
        var start = new DateTime(date.Year, Math.Clamp(config.ChristmasStartMonth, 1, 12), Math.Clamp(config.ChristmasStartDay, 1, 28));
        var end = new DateTime(date.Year, Math.Clamp(config.ChristmasEndMonth, 1, 12), Math.Clamp(config.ChristmasEndDay, 1, DateTime.DaysInMonth(date.Year, Math.Clamp(config.ChristmasEndMonth, 1, 12))));
        if (start <= end)
            return date.Date >= start.Date && date.Date <= end.Date;
        return date.Date >= start.Date || date.Date <= end.Date;
    }

    public WeatherEffectType DefaultEffectForSeason(SeasonType season) => season switch
    {
        SeasonType.Winter => WeatherEffectType.WinterSnow,
        SeasonType.Spring => WeatherEffectType.SpringBlossoms,
        SeasonType.Autumn => WeatherEffectType.AutumnLeaves,
        SeasonType.Summer => WeatherEffectType.Fireworks,
        _ => WeatherEffectType.WinterSnow
    };

    public bool ApplyIfEnabled(AppSettings settings, DateTime now)
    {
        if (!settings.SeasonalAutomation.Enabled || settings.SeasonalAutomation.ManualOverride)
            return false;

        var season = ResolveSeason(now, settings.SeasonalAutomation);
        var christmas = IsChristmasSeason(now, settings.SeasonalAutomation);
        var effect = DefaultEffectForSeason(season);

        bool changed = settings.ActiveSeason != season ||
                       settings.ActiveEffect != effect ||
                       settings.Christmas.Enabled != christmas;

        settings.ActiveSeason = season;
        settings.ActiveEffect = effect;
        settings.Christmas.Enabled = christmas;
        return changed;
    }

    private static bool IsMonthInRange(int month, int startMonth, int endMonthExclusive)
    {
        if (startMonth < endMonthExclusive)
            return month >= startMonth && month < endMonthExclusive;
        // Wraps around year end (e.g., Dec..Feb -> start=12, end=3)
        return month >= startMonth || month < endMonthExclusive;
    }
}
