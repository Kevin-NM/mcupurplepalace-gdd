using System.Collections.Generic;
using UnityEngine;
using Data = CafeteriaOrderData;

public sealed class CustomerQueueManager : MonoBehaviour
{
    sealed class Customer
    {
        public Data order;
        public int id;
        public float slide, patience, limit;
    }

    [Range(0, 1)] public float waitingPatienceRate = 1;
    public event System.Action<bool> CustomerLeft;
    readonly List<Customer> line = new(Data.Capacity);
    readonly System.Random random = new();
    Customer professor;
    float elapsed;
    int serial;
    public int Served { get; private set; }
    public int Count => line.Count;
    public Data? Front => Count == 0 ? null : line[0].order;
    public Data? Second { get; private set; }
    public Data GetOrder(int i) => line[i].order;
    public int CustomerId(int i) => line[i].id;
    public float PatienceRatio(int i) => line[i].patience / line[i].limit;
    public float Slide(int i) => line[i].slide;

    Data Draw()
    {
        var hub = WeatherRuleHub.Instance;
        return Data.Draw(++serial, hub ? hub.Latest : null, random.NextDouble(), random.NextDouble());
    }

    void AddStudent(bool seated)
    {
        float limit = seated ? Data.InitialPatience : Data.Patience;
        int id = 1;
        while (line.Exists(p => p.id == id)) id++;
        line.Add(new Customer { order = Draw(), id = id, limit = limit,
            patience = limit, slide = seated ? 0 : 1 });
    }

    public void ShowLesson(int index)
    {
        line.Clear();
        line.Add(new Customer { order = new Data((Data.Dish)index), id = index+1, limit = 1, patience = 1 });
    }

    public void ResetRound()
    {
        line.Clear();
        serial = Served = 0;
        professor = null;
        Second = null;
        elapsed = 0;
        AddStudent(true);
        AddStudent(true);
    }

    void SeatProfessor()
    {
        professor.slide = 1;
        professor.patience = professor.limit;
        line.Add(professor);
    }

    public void ServeFront()
    {
        if (Count == 0) return;
        Served++;
        if (Second.HasValue)
        {
            professor.order = Second.Value;
            Second = null;
            return;
        }

        line.RemoveAt(0);
        if (Count == 0) elapsed = 0;
        if (Served == Data.Students)
        {
            professor = new Customer { order = Draw(), id = serial, limit = Data.ProfessorPatience };
            Second = Draw();
            SeatProfessor();
        }
    }

    public void Tick(float dt)
    {
        if (Served >= Data.Target) return;
        elapsed = Mathf.Min(Data.Arrival, elapsed + dt);
        // 由後往前移除，這一幀的後排都用原位置計算耐心。
        for (int i = Count - 1; i >= 0; i--)
        {
            var person = line[i];
            const float slideTime = .35f;
            float waiting = Mathf.Max(0, dt - person.slide * slideTime);
            person.slide = Mathf.Max(0, person.slide - dt / slideTime);
            person.patience -= waiting * (i == 0 ? 1 : waitingPatienceRate);
            if (person.patience > 0) continue;
            line.RemoveAt(i);
            if (Count == 0) elapsed = 0;
            CustomerLeft?.Invoke(i == 0);
        }

        if (professor != null)
        {
            if (Count == 0 && elapsed >= Data.ReturnDelay) SeatProfessor();
            return;
        }
        if (Count < Data.Capacity && Served + Count < Data.Students &&
            elapsed >= (Count == 0 ? Data.EmptyDelay : Data.Arrival))
        {
            AddStudent(false);
            elapsed = 0;
        }
    }
}
