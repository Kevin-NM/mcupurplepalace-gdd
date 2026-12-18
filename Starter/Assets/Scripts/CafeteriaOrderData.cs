public readonly struct CafeteriaOrderData
{
    public enum Dish { Rice, Noodles, Tea }
    public readonly Dish Kind;
    public readonly bool Special;
    public CafeteriaOrderData(Dish kind, bool special = false)
    {
        Kind = kind;
        Special = special;
    }

    public const int Target = 12, Students = 10, Capacity = 4, AngerLimit = 3;
    public const float Duration = 105, Arrival = 5.5f, EmptyDelay = .5f;
    public const float Patience = 22, InitialPatience = 28, ProfessorPatience = 30, ReturnDelay = 1;
    public const float Buffer = .15f, ClearDelay = .6f, CameraDuration = .6f, Distance = 2.9f, Finale = 1.8f;
    public const float RingStart = 2.2f, RingMin = .8f, RingMax = 1.25f;
    public const int Stroke = 30, Shakes = 6, GentleMin = 3, GentleMax = 5, Tilt = 22;
    public int Beats => Special ? 3 : 2;
    public float Beat => Special ? .72f : .85f;
    public float Boil => Special ? 1.55f : 2.2f;
    public float Low => Special ? .60f : .62f;
    public float High => Special ? .84f : .86f;
    public string Name => Kind switch {
        Dish.Rice => Special ? "巨無霸飯糰" : "飯糰",
        Dish.Noodles => Special ? "大火快煮湯麵" : "湯麵",
        _ => Special ? "微冰輕搖珍奶" : "珍奶"
    };

    public static (double rice, double noodles, double tea) Weights(WeatherSnapshot s)
    {
        if (s != null && s.valid && !float.IsNaN(s.temperature))
        {
            if (s.temperature < 22 || s.weather?.Contains("雨") == true)
                return (.225, .55, .225);
            if (s.temperature >= 26) return (.225, .225, .55);
        }
        return (1d/3, 1d/3, 1d/3);
    }

    // 訂單序號從 1 開始，兩個亂數獨立取自 [0,1)。
    public static CafeteriaOrderData Draw(int number, WeatherSnapshot weather, double roll, double variant)
    {
        var w = Weights(weather);
        var dish = roll < w.rice ? Dish.Rice : roll < w.rice + w.noodles ? Dish.Noodles : Dish.Tea;
        return new CafeteriaOrderData(dish, number >= 5 && variant < .35);
    }
}

public struct CookingInput
{
    public bool down, held, up;
    public float dx;
    public int station; // 0 未選，1～3 由左至右
}
