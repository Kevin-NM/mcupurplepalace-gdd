public sealed class CookingMicroGameRunner
{
    public event System.Action Succeeded;
    public event System.Action<string> Failed;
    public void Begin(CafeteriaOrderData order) { }
    public void Cancel() { }
    public void Tick(float dt, CookingInput input) { }
}
