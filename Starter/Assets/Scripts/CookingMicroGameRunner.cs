using System;
using Data = CafeteriaOrderData;

public sealed class CookingMicroGameRunner
{
    public event Action Succeeded;
    public event Action<string> Failed;
    public Data Order { get; private set; }
    public bool Active { get; private set; }
    public bool Ready { get; private set; }
    public int Count { get; private set; }
    public float Progress { get; private set; }
    const float Epsilon = .000001f;
    bool pressing;
    double elapsed;
    float stroke;
    int lastDirection;

    public void Begin(Data order)
    {
        Cancel();
        Active = true;
        Order = order;
        Progress = order.Kind == Data.Dish.Rice ? Data.RingStart : 0;
    }

    public void Cancel()
    {
        Active = Ready = pressing = false;
        Count = lastDirection = 0;
        elapsed = stroke = Progress = 0;
    }

    void Finish(string reason = null)
    {
        Active = Ready = false;
        if (reason == null) Succeeded?.Invoke();
        else Failed?.Invoke(reason);
    }

    public void Tick(float dt, CookingInput input)
    {
        if (!Active) return;
        if (!Ready)
        {
            elapsed += dt;
            // 緩衝內再次按住也要放開，避免把舊按鍵當成料理操作。
            if (elapsed + Epsilon >= Data.Buffer && !input.held)
            {
                Ready = true;
                elapsed = 0;
            }
            return;
        }
        if (Order.Kind == Data.Dish.Rice)
        {
            elapsed += dt;
            Progress = Data.RingStart - (Data.RingStart - 1) * (float)(elapsed / Order.Beat);
            if (Progress < Data.RingMin - Epsilon) Finish("太慢了，飯糰散了");
            else if (input.down)
            {
                if (Progress > Data.RingMax + Epsilon) Finish("太早捏了");
                else if (++Count == Order.Beats) Finish();
                else
                {
                    elapsed = 0;
                    Progress = Data.RingStart;
                }
            }
            return;
        }

        if (input.down)
        {
            pressing = true;
            stroke = 0;
        }
        if (!pressing) return;
        if (Order.Kind == Data.Dish.Noodles)
        {
            // dt 是前一幀至今的時間，按下當幀尚未煮麵。
            if (!input.down) elapsed += dt;
            Progress = Math.Min(1f, (float)(elapsed / Order.Boil));
            if (Progress >= 1 - Epsilon) Finish("煮糊了");
            else if (input.up)
                Finish(Progress < Order.Low - Epsilon ? "麵還沒熟" :
                    Progress > Order.High + Epsilon ? "煮糊了" : null);
            return;
        }

        if (input.up)
        {
            pressing = false;
            stroke = 0;
            if (Order.Special) Finish(Count < Data.GentleMin ? "還沒搖勻" : null);
            return;
        }
        if (!input.held || input.dx == 0) return;
        if (stroke * input.dx < 0)
        {
            int direction = Math.Sign(stroke);
            if (Math.Abs(stroke) >= Data.Stroke && direction != lastDirection)
            {
                lastDirection = direction;
                Progress = ++Count / (float)Data.Shakes;
                if (Count == Data.Shakes)
                {
                    Finish(Order.Special ? "泡沫噴爆了" : null);
                    return;
                }
            }
            stroke = 0;
        }
        stroke += input.dx;
    }
}
