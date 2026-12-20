using UnityEngine;
using Data = CafeteriaOrderData;

[RequireComponent(typeof(CustomerQueueManager))]
public sealed class FoodPalaceManager : MonoBehaviour
{
    public CookingMicroGameRunner Cook { get; } = new();
    public CustomerQueueManager Queue { get; private set; }
    public Data? Order => Queue.Front;
    public int TutorialIndex { get; private set; }
    public bool Tutorial => TutorialIndex < 3;
    public int Served => Queue.Served;
    public int Angry { get; private set; }
    public float Remaining { get; private set; } = Data.Duration;
    public bool Lost { get; private set; }
    public bool Won { get; private set; }
    public string Message { get; private set; } = "";
    public float Flash { get; private set; }
    public event System.Action Delivered, Wrong;
    public event System.Action<string> Mistake;
    float clearing;

    void Awake() => Initialize();

    public void Initialize()
    {
        if (Queue) return;
        Queue = GetComponent<CustomerQueueManager>();
        Queue.ShowLesson(0);
        Queue.CustomerLeft += OnLeft;
        Cook.Succeeded += Deliver;
        Cook.Failed += Fail;
    }

    void OnEnable() => GameEvents.CoreDestroyed += OnCore;
    void OnDisable() => GameEvents.CoreDestroyed -= OnCore;

    void OnCore(PalaceId id)
    {
        if (id != PalaceId.Dining || Won) return;
        Won = true;
        Lost = false;
        Pause();
    }

    void OnLeft(bool front)
    {
        Angry++;
        if (front) Pause();
    }

    void Fail(string reason)
    {
        clearing = Data.ClearDelay;
        Message = reason;
        Mistake?.Invoke(reason);
    }

    void Deliver()
    {
        Delivered?.Invoke();
        if (Tutorial)
        {
            TutorialIndex++;
            if (Tutorial) Queue.ShowLesson(TutorialIndex);
            else Queue.ResetRound();
            return;
        }
        Queue.ServeFront();
        if (Served == Data.Target)
        {
            Won = true;
            GameEvents.RaiseCoreDestroyed(PalaceId.Dining);
        }
    }

    public void Pause() => Cook.Cancel();

    public void Replay()
    {
        Won = false;
        Lost = true;
        Retry();
        TutorialIndex = 0;
        Queue.ShowLesson(0);
    }

    public void Retry()
    {
        if (!Lost || Won) return;
        Pause();
        Queue.ResetRound();
        Angry = 0;
        Lost = false;
        Remaining = Data.Duration;
        Flash = clearing = 0;
        Message = "";
    }

    public void Tick(float dt, CookingInput input)
    {
        if (Won || Lost) return;
        bool lesson = Tutorial;
        Flash = Mathf.Max(0, Flash - dt);
        if (clearing > 0)
        {
            clearing = Mathf.Max(0, clearing - dt);
            if (clearing == 0) Message = "";
        }
        else if (Cook.Active) Cook.Tick(dt, input);
        else if (input.station > 0 && Order is Data order)
        {
            if (input.station == (int)order.Kind + 1) Cook.Begin(order);
            else
            {
                Flash = .45f;
                Wrong?.Invoke();
            }
        }

        // 最後一道教學不消耗正式時間。最後一份交付優先於逾時。
        if (lesson || Won) return;
        Queue.Tick(dt);
        Remaining = Mathf.Max(0, Remaining - dt);
        if (Angry >= Data.AngerLimit || Remaining <= 0)
        {
            Lost = true;
            Pause();
            Message = Angry >= Data.AngerLimit ? "三位客人等不及了" : "打烊時間到了";
        }
    }
}
